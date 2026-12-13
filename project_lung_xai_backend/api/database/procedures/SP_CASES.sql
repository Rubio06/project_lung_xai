/*
    Modulo de casos de patologia (flujo clinico completo).

    Flujo de un caso
      REG Registrado      el tecnologo registra la muestra del paciente
      IMG Con imagenes    se cargan las imagenes histopatologicas (H&E)
      ANA Analizado       el modelo (ResNet50) clasifico las imagenes y genero el mapa Grad-CAM
      REV En revision     el patologo asignado revisa las imagenes y la sugerencia de la IA
      VAL Validado        el patologo (o el jefe) confirma el diagnostico final
      ENT Entregado       el informe firmado se entrega al medico tratante
      ANU Anulado         caso anulado (error de registro, muestra insuficiente...)
    Los cambios permitidos estan en CASE_STATUS_TRANSITION y cada cambio queda en CASE_STATUS_HISTORY.

    Catalogos
      - CASE_STATUS / CASE_STATUS_TRANSITION   estados y cambios permitidos
      - SPECIMEN_TYPE                          tipo de muestra (biopsia, pieza quirurgica...)
      - DIAGNOSIS_CLASS                        clases que predice el modelo (y que confirma el patologo)
      - MODEL_VERSION                          versiones del modelo; solo una activa

    Tablas del caso
      - PATHOLOGY_CASE        el caso: paciente, medico solicitante, patologo asignado, muestra, estado
      - CASE_STATUS_HISTORY   historial de estados (quien y cuando)
      - CASE_IMAGE            imagenes del caso. El archivo se guarda en disco; aqui la ruta y su
                              SHA-256 (comprueba que la imagen no se altero y evita duplicados)
      - AI_ANALYSIS           una prediccion del modelo sobre una imagen (+ ruta del mapa Grad-CAM)
      - AI_CLASS_PROBABILITY  probabilidad de cada clase en esa prediccion
      - CASE_REVIEW           revision del patologo: diagnostico final y si coincide con la IA
      - CASE_REPORT           informe firmado; si se corrige, se crea una version nueva

    Quien ve que: dbo.FN_VISIBLE_PATIENTS / dbo.FN_VISIBLE_CASES segun ROLE_USER.data_scope
      ALL = todo;  OWN = medico tratante: solo sus pacientes y los casos que el solicito.

    Codigos de resultado (columna "result") de los SP de escritura:
       > 0  correcto (cod_case)
        -1  el paciente no existe (o el usuario no puede verlo)
        -2  el paciente esta inactivo
        -3  el medico solicitante no es un usuario activo con rol de medico tratante
        -4  el caso no existe (o el usuario no puede verlo)
        -6  el patologo no es un usuario activo con rol de patologo
        -7  el tipo de muestra no existe
        -8  falta el medico solicitante (usuario o nombre externo)
        -9  un medico tratante solo puede solicitar casos a su nombre
       -10  el caso esta cerrado (entregado o anulado)
       -11  ese cambio de estado no esta permitido

    Ejecutar despues de SP_PATIENTS.sql.
*/
USE LUNG_XAI;
GO

/* ========================================================================= CATALOGOS */

IF OBJECT_ID('dbo.CASE_STATUS', 'U') IS NULL
    CREATE TABLE dbo.CASE_STATUS (
        cod_status VARCHAR(3)    NOT NULL CONSTRAINT PK_CASE_STATUS PRIMARY KEY,
        name       NVARCHAR(50)  NOT NULL,
        description NVARCHAR(200) NOT NULL,
        sort_order INT           NOT NULL,
        is_final   BIT           NOT NULL CONSTRAINT DF_CASE_STATUS_final DEFAULT 0  -- ya no cambia
    );
GO

IF OBJECT_ID('dbo.CASE_STATUS_TRANSITION', 'U') IS NULL
    CREATE TABLE dbo.CASE_STATUS_TRANSITION (
        from_status VARCHAR(3) NOT NULL CONSTRAINT FK_CST_FROM REFERENCES dbo.CASE_STATUS (cod_status),
        to_status   VARCHAR(3) NOT NULL CONSTRAINT FK_CST_TO REFERENCES dbo.CASE_STATUS (cod_status),
        CONSTRAINT PK_CASE_STATUS_TRANSITION PRIMARY KEY (from_status, to_status)
    );
GO

IF OBJECT_ID('dbo.SPECIMEN_TYPE', 'U') IS NULL
    CREATE TABLE dbo.SPECIMEN_TYPE (
        cod_specimen_type VARCHAR(3)   NOT NULL CONSTRAINT PK_SPECIMEN_TYPE PRIMARY KEY,
        name              NVARCHAR(80) NOT NULL,
        sort_order        INT          NOT NULL,
        state             VARCHAR(3)   NOT NULL CONSTRAINT DF_SPECIMEN_TYPE_state DEFAULT 'ACT'
                                       CONSTRAINT CK_SPECIMEN_TYPE_state CHECK (state IN ('ACT', 'INA'))
    );
GO

IF OBJECT_ID('dbo.DIAGNOSIS_CLASS', 'U') IS NULL
    CREATE TABLE dbo.DIAGNOSIS_CLASS (
        cod_class          VARCHAR(3)   NOT NULL CONSTRAINT PK_DIAGNOSIS_CLASS PRIMARY KEY,
        model_label        VARCHAR(50)  NOT NULL CONSTRAINT UQ_DIAGNOSIS_CLASS_label UNIQUE,  -- nombre que usa el modelo
        model_output_index INT          NOT NULL CONSTRAINT UQ_DIAGNOSIS_CLASS_index UNIQUE,  -- posicion en la salida de la red
        name               NVARCHAR(80) NOT NULL,
        is_malignant       BIT          NOT NULL,
        sort_order         INT          NOT NULL
    );
GO

IF OBJECT_ID('dbo.MODEL_VERSION', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MODEL_VERSION (
        cod_model      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MODEL_VERSION PRIMARY KEY,
        name           NVARCHAR(100) NOT NULL,
        version        VARCHAR(20)   NOT NULL,
        architecture   VARCHAR(50)   NOT NULL,
        input_size     INT           NOT NULL,          -- lado de la imagen de entrada en pixeles
        weights_file   NVARCHAR(400) NOT NULL,          -- archivo de pesos (.pth)
        weights_sha256 CHAR(64)      NOT NULL,          -- para comprobar que se usa exactamente ese archivo
        training_dataset NVARCHAR(200) NULL,
        test_accuracy  DECIMAL(5,4)  NULL,
        test_macro_f1  DECIMAL(5,4)  NULL,
        trained_date   DATE          NULL,
        is_active      BIT           NOT NULL CONSTRAINT DF_MODEL_VERSION_active DEFAULT 0,
        notes          NVARCHAR(500) NULL,
        user_created   VARCHAR(100)  NOT NULL,
        creation_date  DATETIME2(0)  NOT NULL CONSTRAINT DF_MODEL_VERSION_creation DEFAULT SYSDATETIME(),
        CONSTRAINT UQ_MODEL_VERSION UNIQUE (name, version)
    );
    -- Solo un modelo activo a la vez
    CREATE UNIQUE INDEX UX_MODEL_VERSION_active ON dbo.MODEL_VERSION (is_active) WHERE is_active = 1;
END
GO

-- Valores de los catalogos (se actualizan si cambian)
MERGE dbo.CASE_STATUS AS t
USING (VALUES
    ('REG', N'Registrado',     N'Muestra registrada, falta cargar imágenes.',              1, 0),
    ('IMG', N'Con imágenes',   N'Imágenes cargadas, falta el análisis de la IA.',          2, 0),
    ('ANA', N'Analizado',      N'La IA clasificó las imágenes; falta la revisión.',        3, 0),
    ('REV', N'En revisión',    N'El patólogo está revisando el caso.',                     4, 0),
    ('VAL', N'Validado',       N'Diagnóstico confirmado por el patólogo.',                 5, 0),
    ('ENT', N'Entregado',      N'Informe firmado y entregado al médico tratante.',         6, 1),
    ('ANU', N'Anulado',        N'Caso anulado.',                                           7, 1)
) AS s (cod, name, description, sort_order, is_final)
ON t.cod_status = s.cod
WHEN MATCHED THEN UPDATE SET name = s.name, description = s.description, sort_order = s.sort_order, is_final = s.is_final
WHEN NOT MATCHED THEN INSERT (cod_status, name, description, sort_order, is_final)
                      VALUES (s.cod, s.name, s.description, s.sort_order, s.is_final);
GO

MERGE dbo.CASE_STATUS_TRANSITION AS t
USING (VALUES
    ('REG', 'IMG'), ('REG', 'ANU'),
    ('IMG', 'ANA'), ('IMG', 'ANU'),
    ('ANA', 'REV'), ('ANA', 'IMG'), ('ANA', 'ANU'),   -- ANA -> IMG: agregar mas imagenes
    ('REV', 'VAL'), ('REV', 'IMG'), ('REV', 'ANU'),   -- REV -> IMG: el patologo pide mas cortes
    ('VAL', 'ENT'), ('VAL', 'REV')                    -- VAL -> REV: reabrir antes de entregar
) AS s (from_status, to_status)
ON t.from_status = s.from_status AND t.to_status = s.to_status
WHEN NOT MATCHED BY TARGET THEN INSERT (from_status, to_status) VALUES (s.from_status, s.to_status)
WHEN NOT MATCHED BY SOURCE THEN DELETE;
GO

MERGE dbo.SPECIMEN_TYPE AS t
USING (VALUES
    ('BTB', N'Biopsia transbronquial (broncoscopía)',       1),
    ('BPT', N'Biopsia percutánea guiada por tomografía',    2),
    ('EBU', N'Punción por EBUS',                            3),
    ('PQX', N'Pieza quirúrgica (lobectomía / segmentectomía)', 4),
    ('BPL', N'Biopsia pleural',                             5),
    ('OTR', N'Otra',                                        9)
) AS s (cod, name, sort_order)
ON t.cod_specimen_type = s.cod
WHEN MATCHED THEN UPDATE SET name = s.name, sort_order = s.sort_order
WHEN NOT MATCHED THEN INSERT (cod_specimen_type, name, sort_order) VALUES (s.cod, s.name, s.sort_order);
GO

-- Mismo orden que CLASS_NAMES en proyecto_lung_resnet50/src/constants/config.py
MERGE dbo.DIAGNOSIS_CLASS AS t
USING (VALUES
    ('ADC', 'adenocarcinoma',          0, N'Adenocarcinoma',               1, 1),
    ('BEN', 'benign',                  1, N'Tejido pulmonar benigno',      0, 3),
    ('SCC', 'squamous_cell_carcinoma', 2, N'Carcinoma de células escamosas', 1, 2)
) AS s (cod, label, idx, name, is_malignant, sort_order)
ON t.cod_class = s.cod
WHEN MATCHED THEN UPDATE SET model_label = s.label, model_output_index = s.idx, name = s.name,
                             is_malignant = s.is_malignant, sort_order = s.sort_order
WHEN NOT MATCHED THEN INSERT (cod_class, model_label, model_output_index, name, is_malignant, sort_order)
                      VALUES (s.cod, s.label, s.idx, s.name, s.is_malignant, s.sort_order);
GO

-- Modelo entrenado en proyecto_lung_resnet50 (output/resnet50_lung_best.pth)
IF NOT EXISTS (SELECT 1 FROM dbo.MODEL_VERSION WHERE name = N'ResNet50 pulmón' AND version = '1.0')
    INSERT INTO dbo.MODEL_VERSION (name, version, architecture, input_size, weights_file, weights_sha256,
                                   training_dataset, test_accuracy, test_macro_f1, trained_date, is_active, notes, user_created)
    VALUES (N'ResNet50 pulmón', '1.0', 'ResNet50', 224, N'resnet50_lung_best.pth',
            '6479f4b82f2415a5ce6c4f869be00d61e4e5fe78f76d0ed9e4a4178b3a669e26',
            N'Histopatología pulmonar H&E, 3 clases (750 imágenes de prueba por clase)', 1.0000, 1.0000, '2026-08-07', 1,
            N'Fine-tuning progresivo desde ImageNet. Métricas de output/metrics/classification_report.json.', 'sistema');
GO

/* ========================================================================= CASO */

IF OBJECT_ID('dbo.SEQ_CASE_NUMBER', 'SO') IS NULL
    CREATE SEQUENCE dbo.SEQ_CASE_NUMBER AS INT START WITH 1 INCREMENT BY 1;
GO

IF OBJECT_ID('dbo.PATHOLOGY_CASE', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PATHOLOGY_CASE (
        cod_case                 INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PATHOLOGY_CASE PRIMARY KEY,
        case_number              VARCHAR(20)   NOT NULL CONSTRAINT UQ_PATHOLOGY_CASE_number UNIQUE,  -- LX-2026-000001
        cod_patient              INT           NOT NULL CONSTRAINT FK_CASE_PATIENT REFERENCES dbo.PATIENT (cod_patient),
        -- Medico que solicita el estudio: usuario del sistema o, si es de fuera, su nombre
        cod_requesting_user      INT           NULL CONSTRAINT FK_CASE_REQUESTING_USER REFERENCES dbo.UNIQUE_USER (cod_user),
        requesting_physician_ext NVARCHAR(150) NULL,
        cod_assigned_pathologist INT           NULL CONSTRAINT FK_CASE_PATHOLOGIST REFERENCES dbo.UNIQUE_USER (cod_user),
        cod_specimen_type        VARCHAR(3)    NOT NULL CONSTRAINT FK_CASE_SPECIMEN_TYPE REFERENCES dbo.SPECIMEN_TYPE (cod_specimen_type),
        specimen_site            NVARCHAR(100) NULL,  -- ej. "Lóbulo superior derecho"
        collection_date          DATE          NULL,  -- toma de la muestra
        received_date            DATETIME2(0)  NOT NULL CONSTRAINT DF_CASE_received DEFAULT SYSDATETIME(),
        clinical_indication      NVARCHAR(500) NULL,  -- motivo / datos clinicos del pedido
        priority                 VARCHAR(3)    NOT NULL CONSTRAINT DF_CASE_priority DEFAULT 'NOR'
                                               CONSTRAINT CK_CASE_priority CHECK (priority IN ('NOR', 'URG')),
        cod_status               VARCHAR(3)    NOT NULL CONSTRAINT DF_CASE_status DEFAULT 'REG'
                                               CONSTRAINT FK_CASE_STATUS REFERENCES dbo.CASE_STATUS (cod_status),
        user_created             VARCHAR(100)  NOT NULL,
        creation_date            DATETIME2(0)  NOT NULL CONSTRAINT DF_CASE_creation DEFAULT SYSDATETIME(),
        modifying_user           VARCHAR(100)  NULL,
        modification_date        DATETIME2(0)  NULL,
        CONSTRAINT CK_CASE_requester CHECK (cod_requesting_user IS NOT NULL OR requesting_physician_ext IS NOT NULL)
    );
    CREATE INDEX IX_CASE_patient     ON dbo.PATHOLOGY_CASE (cod_patient);
    CREATE INDEX IX_CASE_requesting  ON dbo.PATHOLOGY_CASE (cod_requesting_user) WHERE cod_requesting_user IS NOT NULL;
    CREATE INDEX IX_CASE_pathologist ON dbo.PATHOLOGY_CASE (cod_assigned_pathologist, cod_status);
    CREATE INDEX IX_CASE_status      ON dbo.PATHOLOGY_CASE (cod_status, received_date);
END
GO

IF OBJECT_ID('dbo.CASE_STATUS_HISTORY', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CASE_STATUS_HISTORY (
        cod_history  BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CASE_STATUS_HISTORY PRIMARY KEY,
        cod_case     INT           NOT NULL CONSTRAINT FK_CSH_CASE REFERENCES dbo.PATHOLOGY_CASE (cod_case),
        from_status  VARCHAR(3)    NULL CONSTRAINT FK_CSH_FROM REFERENCES dbo.CASE_STATUS (cod_status),  -- NULL al crear
        to_status    VARCHAR(3)    NOT NULL CONSTRAINT FK_CSH_TO REFERENCES dbo.CASE_STATUS (cod_status),
        comment      NVARCHAR(500) NULL,
        user_created VARCHAR(100)  NOT NULL,
        change_date  DATETIME2(0)  NOT NULL CONSTRAINT DF_CSH_date DEFAULT SYSDATETIME()
    );
    CREATE INDEX IX_CSH_case ON dbo.CASE_STATUS_HISTORY (cod_case, change_date);
END
GO

/* ========================================================================= IMAGENES E IA */

IF OBJECT_ID('dbo.CASE_IMAGE', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CASE_IMAGE (
        cod_image     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CASE_IMAGE PRIMARY KEY,
        cod_case      INT           NOT NULL CONSTRAINT FK_IMAGE_CASE REFERENCES dbo.PATHOLOGY_CASE (cod_case),
        file_path     NVARCHAR(400) NOT NULL,   -- ruta relativa dentro del almacenamiento de imagenes
        original_name NVARCHAR(255) NOT NULL,
        content_type  VARCHAR(50)   NOT NULL CONSTRAINT CK_IMAGE_type CHECK (content_type IN ('image/jpeg', 'image/png', 'image/tiff')),
        size_bytes    BIGINT        NOT NULL CONSTRAINT CK_IMAGE_size CHECK (size_bytes > 0),
        sha256        CHAR(64)      NOT NULL,
        width_px      INT           NULL,
        height_px     INT           NULL,
        stain         VARCHAR(20)   NOT NULL CONSTRAINT DF_IMAGE_stain DEFAULT 'H&E',
        magnification VARCHAR(10)   NULL,        -- ej. 40x
        state         VARCHAR(3)    NOT NULL CONSTRAINT DF_IMAGE_state DEFAULT 'ACT'
                                    CONSTRAINT CK_IMAGE_state CHECK (state IN ('ACT', 'INA')),  -- INA = descartada
        user_created  VARCHAR(100)  NOT NULL,
        creation_date DATETIME2(0)  NOT NULL CONSTRAINT DF_IMAGE_creation DEFAULT SYSDATETIME(),
        CONSTRAINT UQ_IMAGE_case_hash UNIQUE (cod_case, sha256)  -- la misma imagen no se sube dos veces al caso
    );
END
GO

IF OBJECT_ID('dbo.AI_ANALYSIS', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.AI_ANALYSIS (
        cod_analysis        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AI_ANALYSIS PRIMARY KEY,
        cod_image           INT           NOT NULL CONSTRAINT FK_ANALYSIS_IMAGE REFERENCES dbo.CASE_IMAGE (cod_image),
        cod_model           INT           NOT NULL CONSTRAINT FK_ANALYSIS_MODEL REFERENCES dbo.MODEL_VERSION (cod_model),
        result_status       VARCHAR(3)    NOT NULL CONSTRAINT CK_ANALYSIS_status CHECK (result_status IN ('OK', 'ERR')),
        cod_predicted_class VARCHAR(3)    NULL CONSTRAINT FK_ANALYSIS_CLASS REFERENCES dbo.DIAGNOSIS_CLASS (cod_class),
        confidence          DECIMAL(5,4)  NULL CONSTRAINT CK_ANALYSIS_conf CHECK (confidence BETWEEN 0 AND 1),
        heatmap_path        NVARCHAR(400) NULL,   -- mapa Grad-CAM (explicacion visual de la prediccion)
        processing_ms       INT           NULL,
        error_message       NVARCHAR(500) NULL,
        user_created        VARCHAR(100)  NOT NULL,
        creation_date       DATETIME2(0)  NOT NULL CONSTRAINT DF_ANALYSIS_creation DEFAULT SYSDATETIME(),
        -- Si salio bien tiene clase y confianza; si fallo, el mensaje de error
        CONSTRAINT CK_ANALYSIS_result CHECK (
            (result_status = 'OK'  AND cod_predicted_class IS NOT NULL AND confidence IS NOT NULL) OR
            (result_status = 'ERR' AND error_message IS NOT NULL))
    );
    CREATE INDEX IX_ANALYSIS_image ON dbo.AI_ANALYSIS (cod_image, creation_date);
END
GO

IF OBJECT_ID('dbo.AI_CLASS_PROBABILITY', 'U') IS NULL
    CREATE TABLE dbo.AI_CLASS_PROBABILITY (
        cod_analysis INT          NOT NULL CONSTRAINT FK_PROB_ANALYSIS REFERENCES dbo.AI_ANALYSIS (cod_analysis),
        cod_class    VARCHAR(3)   NOT NULL CONSTRAINT FK_PROB_CLASS REFERENCES dbo.DIAGNOSIS_CLASS (cod_class),
        probability  DECIMAL(5,4) NOT NULL CONSTRAINT CK_PROB_value CHECK (probability BETWEEN 0 AND 1),
        CONSTRAINT PK_AI_CLASS_PROBABILITY PRIMARY KEY (cod_analysis, cod_class)
    );
GO

/* ========================================================================= REVISION E INFORME */

IF OBJECT_ID('dbo.CASE_REVIEW', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CASE_REVIEW (
        cod_review          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CASE_REVIEW PRIMARY KEY,
        cod_case            INT            NOT NULL CONSTRAINT FK_REVIEW_CASE REFERENCES dbo.PATHOLOGY_CASE (cod_case),
        cod_pathologist     INT            NOT NULL CONSTRAINT FK_REVIEW_PATHOLOGIST REFERENCES dbo.UNIQUE_USER (cod_user),
        cod_final_class     VARCHAR(3)     NOT NULL CONSTRAINT FK_REVIEW_CLASS REFERENCES dbo.DIAGNOSIS_CLASS (cod_class),
        agrees_with_ai      BIT            NULL,  -- NULL si el caso no tenia analisis de IA
        microscopic_findings NVARCHAR(MAX) NULL,  -- descripcion microscopica
        comment             NVARCHAR(1000) NULL,
        creation_date       DATETIME2(0)   NOT NULL CONSTRAINT DF_REVIEW_creation DEFAULT SYSDATETIME()
    );
    CREATE INDEX IX_REVIEW_case ON dbo.CASE_REVIEW (cod_case, creation_date);
END
GO

IF OBJECT_ID('dbo.CASE_REPORT', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CASE_REPORT (
        cod_report      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CASE_REPORT PRIMARY KEY,
        cod_case        INT           NOT NULL CONSTRAINT FK_REPORT_CASE REFERENCES dbo.PATHOLOGY_CASE (cod_case),
        version         INT           NOT NULL CONSTRAINT DF_REPORT_version DEFAULT 1,
        cod_review      INT           NOT NULL CONSTRAINT FK_REPORT_REVIEW REFERENCES dbo.CASE_REVIEW (cod_review),
        diagnosis_text  NVARCHAR(MAX) NOT NULL,
        cod_signed_by   INT           NOT NULL CONSTRAINT FK_REPORT_SIGNED_BY REFERENCES dbo.UNIQUE_USER (cod_user),
        signed_date     DATETIME2(0)  NOT NULL CONSTRAINT DF_REPORT_signed DEFAULT SYSDATETIME(),
        pdf_path        NVARCHAR(400) NULL,
        pdf_sha256      CHAR(64)      NULL,
        delivered_date  DATETIME2(0)  NULL,
        state           VARCHAR(3)    NOT NULL CONSTRAINT DF_REPORT_state DEFAULT 'VIG'
                                      CONSTRAINT CK_REPORT_state CHECK (state IN ('VIG', 'REE')),  -- vigente / reemplazado
        amendment_reason NVARCHAR(500) NULL,  -- por que se corrigio (version > 1)
        CONSTRAINT UQ_REPORT_case_version UNIQUE (cod_case, version),
        CONSTRAINT CK_REPORT_amendment CHECK (version = 1 OR amendment_reason IS NOT NULL)
    );
    -- Solo un informe vigente por caso
    CREATE UNIQUE INDEX UX_REPORT_current ON dbo.CASE_REPORT (cod_case) WHERE state = 'VIG';
END
GO

/* ========================================================================= VISIBILIDAD */

-- Pacientes que puede ver un usuario (lo usan SP_LIST_PATIENTS y SP_GET_PATIENT).
-- Usuario inexistente o inactivo = no ve nada.
CREATE OR ALTER FUNCTION dbo.FN_VISIBLE_PATIENTS (@cod_user INT)
RETURNS TABLE
AS
RETURN
    SELECT p.cod_patient
    FROM dbo.PATIENT p
    CROSS JOIN (SELECT u.username, r.data_scope
                FROM dbo.UNIQUE_USER u
                INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
                WHERE u.cod_user = @cod_user AND u.state = 'ACT') AS me
    WHERE me.data_scope = 'ALL'
       OR p.user_created = me.username                       -- lo registro el
       OR EXISTS (SELECT 1 FROM dbo.PATHOLOGY_CASE c        -- o tiene un caso solicitado por el
                  WHERE c.cod_patient = p.cod_patient AND c.cod_requesting_user = @cod_user);
GO

-- Casos que puede ver un usuario
CREATE OR ALTER FUNCTION dbo.FN_VISIBLE_CASES (@cod_user INT)
RETURNS TABLE
AS
RETURN
    SELECT c.cod_case
    FROM dbo.PATHOLOGY_CASE c
    CROSS JOIN (SELECT r.data_scope
                FROM dbo.UNIQUE_USER u
                INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
                WHERE u.cod_user = @cod_user AND u.state = 'ACT') AS me
    WHERE me.data_scope = 'ALL' OR c.cod_requesting_user = @cod_user;
GO

-- Usuarios activos con una funcion clinica (PAT / TRA)
CREATE OR ALTER FUNCTION dbo.FN_CLINICAL_USERS (@clinical_role VARCHAR(3))
RETURNS TABLE
AS
RETURN
    SELECT u.cod_user, u.username, u.name, u.first_name
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
    WHERE u.state = 'ACT' AND r.state = 'ACT' AND r.clinical_role = @clinical_role;
GO

/* ========================================================================= CONSULTAS */

CREATE OR ALTER VIEW dbo.VW_CASE
AS
SELECT
    c.cod_case, c.case_number,
    c.cod_patient, p.cod_document_type, p.document_number, p.clinical_record,
    p.names AS patient_names, p.paternal_last_name, p.maternal_last_name, p.birth_date, p.sex,
    c.cod_requesting_user, LTRIM(RTRIM(ISNULL(ru.name, '') + ' ' + ISNULL(ru.first_name, ''))) AS requesting_user_name,
    c.requesting_physician_ext,
    c.cod_assigned_pathologist, LTRIM(RTRIM(ISNULL(pu.name, '') + ' ' + ISNULL(pu.first_name, ''))) AS pathologist_name,
    c.cod_specimen_type, st.name AS specimen_type_name, c.specimen_site, c.collection_date, c.received_date,
    c.clinical_indication, c.priority,
    c.cod_status, cs.name AS status_name, cs.is_final,
    rv.cod_final_class, dc.name AS final_class_name,  -- diagnostico de la ultima revision
    (SELECT COUNT(*) FROM dbo.CASE_IMAGE i WHERE i.cod_case = c.cod_case AND i.state = 'ACT') AS image_count,
    c.user_created, c.creation_date, c.modifying_user, c.modification_date
FROM dbo.PATHOLOGY_CASE c
INNER JOIN dbo.PATIENT p ON p.cod_patient = c.cod_patient
INNER JOIN dbo.SPECIMEN_TYPE st ON st.cod_specimen_type = c.cod_specimen_type
INNER JOIN dbo.CASE_STATUS cs ON cs.cod_status = c.cod_status
LEFT JOIN dbo.UNIQUE_USER ru ON ru.cod_user = c.cod_requesting_user
LEFT JOIN dbo.UNIQUE_USER pu ON pu.cod_user = c.cod_assigned_pathologist
OUTER APPLY (SELECT TOP 1 r.cod_final_class FROM dbo.CASE_REVIEW r
             WHERE r.cod_case = c.cod_case ORDER BY r.creation_date DESC, r.cod_review DESC) rv
LEFT JOIN dbo.DIAGNOSIS_CLASS dc ON dc.cod_class = rv.cod_final_class;
GO

-- Catalogos del formulario de casos (5 resultados)
CREATE OR ALTER PROCEDURE dbo.SP_LIST_CASE_CATALOGS
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cod_status, name, description, is_final FROM dbo.CASE_STATUS ORDER BY sort_order;
    SELECT cod_specimen_type, name FROM dbo.SPECIMEN_TYPE WHERE state = 'ACT' ORDER BY sort_order;
    SELECT cod_class, model_label, name, is_malignant FROM dbo.DIAGNOSIS_CLASS ORDER BY sort_order;
    SELECT cod_user, username, name, first_name FROM dbo.FN_CLINICAL_USERS('PAT') ORDER BY name, first_name;
    SELECT cod_user, username, name, first_name FROM dbo.FN_CLINICAL_USERS('TRA') ORDER BY name, first_name;
END
GO

CREATE OR ALTER PROCEDURE dbo.SP_LIST_CASES
    @cod_user       INT,                   -- usuario que consulta (del token)
    @search         NVARCHAR(100) = NULL,  -- numero de caso, documento, historia clinica o nombre del paciente
    @cod_status     VARCHAR(3)    = NULL,
    @assigned_to_me BIT           = 0,     -- bandeja del patologo: solo los casos asignados a el
    @cod_patient    INT           = NULL,  -- casos de un paciente
    @page           INT           = 1,
    @page_size      INT           = 20
AS
BEGIN
    SET NOCOUNT ON;

    IF @page < 1 SET @page = 1;
    IF @page_size < 1 SET @page_size = 20;
    IF @page_size > 100 SET @page_size = 100;
    SET @search = NULLIF(LTRIM(RTRIM(@search)), N'');

    SELECT v.*, COUNT(*) OVER () AS total_rows
    FROM dbo.VW_CASE v
    INNER JOIN dbo.FN_VISIBLE_CASES(@cod_user) vis ON vis.cod_case = v.cod_case
    WHERE (@cod_status IS NULL OR v.cod_status = @cod_status)
      AND (@assigned_to_me = 0 OR v.cod_assigned_pathologist = @cod_user)
      AND (@cod_patient IS NULL OR v.cod_patient = @cod_patient)
      AND (@search IS NULL
           OR v.case_number LIKE N'%' + @search + N'%'
           OR v.document_number LIKE @search + '%'
           OR v.clinical_record LIKE @search + '%'
           OR NOT EXISTS (SELECT 1 FROM STRING_SPLIT(@search, N' ') w
                          WHERE w.value <> N''
                            AND (v.patient_names + N' ' + v.paternal_last_name + N' ' + ISNULL(v.maternal_last_name, N''))
                                COLLATE Latin1_General_CI_AI NOT LIKE N'%' + w.value + N'%'))
    -- Urgentes primero, luego los mas antiguos (los que llevan mas tiempo esperando)
    ORDER BY v.is_final, CASE v.priority WHEN 'URG' THEN 0 ELSE 1 END, v.received_date, v.cod_case
    OFFSET (@page - 1) * @page_size ROWS
    FETCH NEXT @page_size ROWS ONLY;
END
GO

-- Caso + historial de estados (2 resultados). Si el usuario no puede verlo, no devuelve filas.
CREATE OR ALTER PROCEDURE dbo.SP_GET_CASE
    @cod_case INT,
    @cod_user INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT v.*, 1 AS total_rows
    FROM dbo.VW_CASE v
    INNER JOIN dbo.FN_VISIBLE_CASES(@cod_user) vis ON vis.cod_case = v.cod_case
    WHERE v.cod_case = @cod_case;

    SELECT h.cod_history, h.from_status, h.to_status, s.name AS to_status_name, h.comment, h.user_created, h.change_date
    FROM dbo.CASE_STATUS_HISTORY h
    INNER JOIN dbo.CASE_STATUS s ON s.cod_status = h.to_status
    INNER JOIN dbo.FN_VISIBLE_CASES(@cod_user) vis ON vis.cod_case = h.cod_case
    WHERE h.cod_case = @cod_case
    ORDER BY h.change_date, h.cod_history;
END
GO

/* ========================================================================= ESCRITURA */

CREATE OR ALTER PROCEDURE dbo.SP_INSERT_CASE
    @cod_patient              INT,
    @cod_requesting_user      INT,
    @requesting_physician_ext NVARCHAR(150),
    @cod_assigned_pathologist INT,
    @cod_specimen_type        VARCHAR(3),
    @specimen_site            NVARCHAR(100),
    @collection_date          DATE,
    @clinical_indication      NVARCHAR(500),
    @priority                 VARCHAR(3),
    @cod_user                 INT,           -- quien registra (del token)
    @user                     VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @scope VARCHAR(3) = (SELECT r.data_scope FROM dbo.UNIQUE_USER u
                                 INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
                                 WHERE u.cod_user = @cod_user AND u.state = 'ACT');

    -- Un medico tratante solo registra casos a su nombre
    IF @scope = 'OWN' AND ISNULL(@cod_requesting_user, -1) <> @cod_user
    BEGIN SELECT -9 AS result; RETURN; END

    IF NOT EXISTS (SELECT 1 FROM dbo.FN_VISIBLE_PATIENTS(@cod_user) WHERE cod_patient = @cod_patient)
    BEGIN SELECT -1 AS result; RETURN; END

    IF EXISTS (SELECT 1 FROM dbo.PATIENT WHERE cod_patient = @cod_patient AND state <> 'ACT')
    BEGIN SELECT -2 AS result; RETURN; END

    IF @cod_requesting_user IS NULL AND NULLIF(LTRIM(RTRIM(@requesting_physician_ext)), N'') IS NULL
    BEGIN SELECT -8 AS result; RETURN; END

    IF @cod_requesting_user IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.FN_CLINICAL_USERS('TRA') WHERE cod_user = @cod_requesting_user)
    BEGIN SELECT -3 AS result; RETURN; END

    IF @cod_assigned_pathologist IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.FN_CLINICAL_USERS('PAT') WHERE cod_user = @cod_assigned_pathologist)
    BEGIN SELECT -6 AS result; RETURN; END

    IF NOT EXISTS (SELECT 1 FROM dbo.SPECIMEN_TYPE WHERE cod_specimen_type = @cod_specimen_type AND state = 'ACT')
    BEGIN SELECT -7 AS result; RETURN; END

    DECLARE @number VARCHAR(20) =
        'LX-' + CAST(YEAR(SYSDATETIME()) AS VARCHAR(4)) + '-' +
        RIGHT('000000' + CAST(NEXT VALUE FOR dbo.SEQ_CASE_NUMBER AS VARCHAR(10)), 6);
    DECLARE @cod_case INT;

    BEGIN TRAN;
        INSERT INTO dbo.PATHOLOGY_CASE (case_number, cod_patient, cod_requesting_user, requesting_physician_ext,
                                        cod_assigned_pathologist, cod_specimen_type, specimen_site, collection_date,
                                        clinical_indication, priority, user_created)
        VALUES (@number, @cod_patient, @cod_requesting_user, NULLIF(LTRIM(RTRIM(@requesting_physician_ext)), N''),
                @cod_assigned_pathologist, @cod_specimen_type, @specimen_site, @collection_date,
                @clinical_indication, ISNULL(@priority, 'NOR'), @user);
        SET @cod_case = SCOPE_IDENTITY();

        INSERT INTO dbo.CASE_STATUS_HISTORY (cod_case, from_status, to_status, comment, user_created)
        VALUES (@cod_case, NULL, 'REG', N'Caso registrado', @user);
    COMMIT;

    SELECT @cod_case AS result;
END
GO

CREATE OR ALTER PROCEDURE dbo.SP_ASSIGN_CASE_PATHOLOGIST
    @cod_case        INT,
    @cod_pathologist INT,
    @cod_user        INT,
    @user            VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.FN_VISIBLE_CASES(@cod_user) WHERE cod_case = @cod_case)
    BEGIN SELECT -4 AS result; RETURN; END

    IF EXISTS (SELECT 1 FROM dbo.PATHOLOGY_CASE c INNER JOIN dbo.CASE_STATUS s ON s.cod_status = c.cod_status
               WHERE c.cod_case = @cod_case AND s.is_final = 1)
    BEGIN SELECT -10 AS result; RETURN; END

    IF NOT EXISTS (SELECT 1 FROM dbo.FN_CLINICAL_USERS('PAT') WHERE cod_user = @cod_pathologist)
    BEGIN SELECT -6 AS result; RETURN; END

    UPDATE dbo.PATHOLOGY_CASE
    SET cod_assigned_pathologist = @cod_pathologist, modifying_user = @user, modification_date = SYSDATETIME()
    WHERE cod_case = @cod_case;

    SELECT @cod_case AS result;
END
GO

-- Cambia el estado si la transicion esta permitida y lo registra en el historial
CREATE OR ALTER PROCEDURE dbo.SP_CHANGE_CASE_STATUS
    @cod_case  INT,
    @to_status VARCHAR(3),
    @comment   NVARCHAR(500),
    @cod_user  INT,
    @user      VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;
        DECLARE @from_status VARCHAR(3), @is_final BIT;

        -- UPDLOCK: dos cambios simultaneos del mismo caso se hacen uno detras de otro
        SELECT @from_status = c.cod_status, @is_final = s.is_final
        FROM dbo.PATHOLOGY_CASE c WITH (UPDLOCK, ROWLOCK)
        INNER JOIN dbo.CASE_STATUS s ON s.cod_status = c.cod_status
        INNER JOIN dbo.FN_VISIBLE_CASES(@cod_user) vis ON vis.cod_case = c.cod_case
        WHERE c.cod_case = @cod_case;

        IF @from_status IS NULL
        BEGIN COMMIT; SELECT -4 AS result; RETURN; END  -- nada escrito: solo libera el bloqueo

        IF @is_final = 1
        BEGIN COMMIT; SELECT -10 AS result; RETURN; END  -- nada escrito: solo libera el bloqueo

        IF NOT EXISTS (SELECT 1 FROM dbo.CASE_STATUS_TRANSITION WHERE from_status = @from_status AND to_status = @to_status)
        BEGIN COMMIT; SELECT -11 AS result; RETURN; END  -- nada escrito: solo libera el bloqueo

        UPDATE dbo.PATHOLOGY_CASE
        SET cod_status = @to_status, modifying_user = @user, modification_date = SYSDATETIME()
        WHERE cod_case = @cod_case;

        INSERT INTO dbo.CASE_STATUS_HISTORY (cod_case, from_status, to_status, comment, user_created)
        VALUES (@cod_case, @from_status, @to_status, NULLIF(LTRIM(RTRIM(@comment)), N''), @user);
    COMMIT;

    SELECT @cod_case AS result;
END
GO
