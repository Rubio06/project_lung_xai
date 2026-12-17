/*
    Modulo de pacientes (normalizado).

    Catalogos
      - DOCUMENT_TYPE      tipos de documento y su regla de validacion (patron + ayuda).
                           Agregar un tipo nuevo = insertar una fila; no hay que tocar el codigo.
      - SMOKING_STATUS     antecedente de tabaquismo (principal factor de riesgo del cancer de pulmon).
      - UBIGEO_DEPARTMENT  departamentos  (codigo INEI de 2 digitos)
      - UBIGEO_PROVINCE    provincias     (4 digitos: departamento + provincia)
      - UBIGEO_DISTRICT    distritos      (6 digitos: el ubigeo completo)
        Los datos se cargan con database/seed/ubigeo_peru.sql.

    Tabla PATIENT
      - Identificacion: tipo y numero de documento (unicos juntos) y numero de historia clinica
        (opcional, unico si se llena).
      - Apellido paterno y materno por separado, como en el DNI (el materno es opcional:
        hay personas con un solo apellido).
      - Ubicacion: cod_district (de ahi salen provincia y departamento) + address (calle y numero).
      - treating_physician: texto, porque muchas veces es de otro servicio u hospital y no tiene
        usuario en el sistema.
      - La edad no se guarda: se calcula a partir de birth_date.
      - Los pacientes no se eliminan: se desactivan (state = INA), para no perder sus casos.

    Procedimientos:
      - SP_LIST_PATIENT_CATALOGS  tipos de documento, tabaquismo y departamentos (3 resultados).
      - SP_LIST_PROVINCES         provincias de un departamento.
      - SP_LIST_DISTRICTS         distritos de una provincia.
      - SP_LIST_PATIENTS          busqueda y paginacion en el servidor (devuelve total_rows).
                                  Solo los pacientes que el usuario puede ver (ROLE_USER.data_scope).
      - SP_GET_PATIENT            un paciente (si el usuario puede verlo).
      - SP_INSERT_PATIENT         crea un paciente.
      - SP_UPDATE_PATIENT         edita sus datos.
      - SP_UPDATE_PATIENT_STATE   activa / desactiva.

    Codigos de resultado (columna "result") de los SP de escritura:
       > 0  correcto (cod_patient)
        -1  el documento ya esta registrado
        -2  la historia clinica ya esta registrada
        -3  el tipo de documento no existe o esta inactivo
        -4  el paciente no existe
        -6  el distrito no existe
        -8  no se puede desactivar: tiene casos abiertos (sin entregar ni anular)
        -9  identidad protegida: tiene un informe entregado y el usuario no puede corregirla
       -10  identidad protegida: falta el motivo del cambio

    Lo usan: 3.DataLayer/Repositories/PatientDL.cs
    Endpoints: /system/patients/...  (roles con la pantalla "patients")
*/
USE LUNG_XAI;
GO

/* ========================================================================= ALCANCE DE CADA ROL */

-- ROLE_USER.data_scope: que pacientes y casos ve el rol
--   ALL = todos
--   OWN = solo los suyos: pacientes que registro o con algun caso solicitado por el (medico tratante)
-- ROLE_USER.clinical_role: funcion clinica del rol (para elegir patologo asignado y medico solicitante)
--   PAT = patologo (puede ser asignado a casos y firmar informes)
--   TRA = medico tratante (solicita estudios)
--   TEC = tecnologo de laboratorio
--   NULL = sin funcion clinica (administrador)
IF COL_LENGTH('dbo.ROLE_USER', 'data_scope') IS NULL
    ALTER TABLE dbo.ROLE_USER ADD data_scope VARCHAR(3) NOT NULL
        CONSTRAINT DF_ROLE_USER_data_scope DEFAULT 'ALL'
        CONSTRAINT CK_ROLE_USER_data_scope CHECK (data_scope IN ('ALL', 'OWN'));
GO
IF COL_LENGTH('dbo.ROLE_USER', 'clinical_role') IS NULL
    ALTER TABLE dbo.ROLE_USER ADD clinical_role VARCHAR(3) NULL
        CONSTRAINT CK_ROLE_USER_clinical_role CHECK (clinical_role IN ('PAT', 'TRA', 'TEC'));
GO

-- Valores de los roles clinicos (por nombre, como en menu_modulos_clinicos.sql)
UPDATE dbo.ROLE_USER SET clinical_role = 'PAT', data_scope = 'ALL' WHERE name IN ('Médico Patólogo', 'Jefe de Patología');
UPDATE dbo.ROLE_USER SET clinical_role = 'TEC', data_scope = 'ALL' WHERE name = 'Tecnólogo de laboratorio';
UPDATE dbo.ROLE_USER SET clinical_role = 'TRA', data_scope = 'OWN' WHERE name = 'Médico tratante';
GO

/* ========================================================================= CATALOGOS */

IF OBJECT_ID('dbo.DOCUMENT_TYPE', 'U') IS NULL
    CREATE TABLE dbo.DOCUMENT_TYPE (
        cod_document_type  VARCHAR(3)    NOT NULL CONSTRAINT PK_DOCUMENT_TYPE PRIMARY KEY,
        name               NVARCHAR(50)  NOT NULL,
        validation_pattern VARCHAR(100)  NOT NULL,  -- expresion regular del numero (sin espacios, en mayusculas)
        validation_hint    NVARCHAR(100) NOT NULL,  -- ayuda para el usuario, ej. "8 dígitos"
        sort_order         INT           NOT NULL CONSTRAINT DF_DOCUMENT_TYPE_sort DEFAULT 0,
        state              VARCHAR(3)    NOT NULL CONSTRAINT DF_DOCUMENT_TYPE_state DEFAULT 'ACT'
                                         CONSTRAINT CK_DOCUMENT_TYPE_state CHECK (state IN ('ACT', 'INA'))
    );
GO

IF OBJECT_ID('dbo.SMOKING_STATUS', 'U') IS NULL
    CREATE TABLE dbo.SMOKING_STATUS (
        cod_smoking_status VARCHAR(3)   NOT NULL CONSTRAINT PK_SMOKING_STATUS PRIMARY KEY,
        name               NVARCHAR(50) NOT NULL,
        sort_order         INT          NOT NULL CONSTRAINT DF_SMOKING_STATUS_sort DEFAULT 0
    );
GO

IF OBJECT_ID('dbo.UBIGEO_DEPARTMENT', 'U') IS NULL
    CREATE TABLE dbo.UBIGEO_DEPARTMENT (
        cod_department CHAR(2)      NOT NULL CONSTRAINT PK_UBIGEO_DEPARTMENT PRIMARY KEY,
        name           NVARCHAR(80) NOT NULL
    );
GO

IF OBJECT_ID('dbo.UBIGEO_PROVINCE', 'U') IS NULL
    CREATE TABLE dbo.UBIGEO_PROVINCE (
        cod_province   CHAR(4)      NOT NULL CONSTRAINT PK_UBIGEO_PROVINCE PRIMARY KEY,
        cod_department CHAR(2)      NOT NULL CONSTRAINT FK_UBIGEO_PROVINCE_DEPARTMENT REFERENCES dbo.UBIGEO_DEPARTMENT (cod_department),
        name           NVARCHAR(80) NOT NULL
    );
GO

IF OBJECT_ID('dbo.UBIGEO_DISTRICT', 'U') IS NULL
    CREATE TABLE dbo.UBIGEO_DISTRICT (
        cod_district CHAR(6)      NOT NULL CONSTRAINT PK_UBIGEO_DISTRICT PRIMARY KEY,
        cod_province CHAR(4)      NOT NULL CONSTRAINT FK_UBIGEO_DISTRICT_PROVINCE REFERENCES dbo.UBIGEO_PROVINCE (cod_province),
        name         NVARCHAR(80) NOT NULL
    );
GO

-- Valores de los catalogos (se actualizan si cambian)
MERGE dbo.DOCUMENT_TYPE AS t
USING (VALUES
    ('DNI', N'DNI',                  '^[0-9]{8}$',        N'8 dígitos',                1),
    ('CE',  N'Carné de extranjería', '^[A-Z0-9]{9,12}$',  N'9 a 12 letras o números',  2),
    ('PAS', N'Pasaporte',            '^[A-Z0-9]{6,12}$',  N'6 a 12 letras o números',  3)
) AS s (cod, name, pattern, hint, sort_order)
ON t.cod_document_type = s.cod
WHEN MATCHED THEN UPDATE SET name = s.name, validation_pattern = s.pattern, validation_hint = s.hint, sort_order = s.sort_order
WHEN NOT MATCHED THEN INSERT (cod_document_type, name, validation_pattern, validation_hint, sort_order)
                      VALUES (s.cod, s.name, s.pattern, s.hint, s.sort_order);
GO

MERGE dbo.SMOKING_STATUS AS t
USING (VALUES
    ('NUN', N'Nunca fumó',     1),
    ('EXF', N'Exfumador',      2),
    ('ACT', N'Fumador actual', 3)
) AS s (cod, name, sort_order)
ON t.cod_smoking_status = s.cod
WHEN MATCHED THEN UPDATE SET name = s.name, sort_order = s.sort_order
WHEN NOT MATCHED THEN INSERT (cod_smoking_status, name, sort_order) VALUES (s.cod, s.name, s.sort_order);
GO

/* ========================================================================= PACIENTES */

-- Version anterior (sin normalizar: last_names, document_type y smoking_status como texto).
-- Se reemplaza solo si esta vacia; si tiene pacientes, se detiene para no perder datos.
IF COL_LENGTH('dbo.PATIENT', 'last_names') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.PATIENT)
        THROW 50010, 'PATIENT tiene la estructura anterior y ya contiene pacientes: hay que migrarlos a mano antes de continuar.', 1;
    DROP TABLE dbo.PATIENT;
END
GO

IF OBJECT_ID('dbo.PATIENT', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PATIENT (
        cod_patient        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PATIENT PRIMARY KEY,
        cod_document_type  VARCHAR(3)    NOT NULL CONSTRAINT FK_PATIENT_DOCUMENT_TYPE REFERENCES dbo.DOCUMENT_TYPE (cod_document_type),
        document_number    VARCHAR(20)   NOT NULL,
        clinical_record    VARCHAR(30)   NULL,
        names              NVARCHAR(100) NOT NULL,
        paternal_last_name NVARCHAR(75)  NOT NULL,
        maternal_last_name NVARCHAR(75)  NULL,
        birth_date         DATE          NOT NULL,
        sex                CHAR(1)       NOT NULL CONSTRAINT CK_PATIENT_sex CHECK (sex IN ('F', 'M')),
        phone              VARCHAR(20)   NULL,
        email              VARCHAR(150)  NULL,
        cod_district       CHAR(6)       NULL CONSTRAINT FK_PATIENT_DISTRICT REFERENCES dbo.UBIGEO_DISTRICT (cod_district),
        address            NVARCHAR(250) NULL,
        cod_smoking_status VARCHAR(3)    NULL CONSTRAINT FK_PATIENT_SMOKING_STATUS REFERENCES dbo.SMOKING_STATUS (cod_smoking_status),
        treating_physician NVARCHAR(150) NULL,
        notes              NVARCHAR(500) NULL,
        state              VARCHAR(3)    NOT NULL CONSTRAINT DF_PATIENT_state DEFAULT 'ACT'
                                         CONSTRAINT CK_PATIENT_state CHECK (state IN ('ACT', 'INA')),
        user_created       VARCHAR(100)  NOT NULL,
        creation_date      DATETIME2(0)  NOT NULL CONSTRAINT DF_PATIENT_creation DEFAULT SYSDATETIME(),
        modifying_user     VARCHAR(100)  NULL,
        modification_date  DATETIME2(0)  NULL,
        CONSTRAINT UQ_PATIENT_document UNIQUE (cod_document_type, document_number)
    );

    -- Historia clinica unica solo cuando se llena
    CREATE UNIQUE INDEX UX_PATIENT_clinical_record ON dbo.PATIENT (clinical_record) WHERE clinical_record IS NOT NULL;
    CREATE INDEX IX_PATIENT_names ON dbo.PATIENT (paternal_last_name, maternal_last_name, names);
END
GO

/* ========================================================================= CONSULTA DE CATALOGOS */

CREATE OR ALTER PROCEDURE dbo.SP_LIST_PATIENT_CATALOGS
AS
BEGIN
    SET NOCOUNT ON;

    SELECT cod_document_type, name, validation_pattern, validation_hint
    FROM dbo.DOCUMENT_TYPE WHERE state = 'ACT' ORDER BY sort_order, name;

    SELECT cod_smoking_status, name FROM dbo.SMOKING_STATUS ORDER BY sort_order, name;

    SELECT cod_department, name FROM dbo.UBIGEO_DEPARTMENT ORDER BY name;
END
GO

CREATE OR ALTER PROCEDURE dbo.SP_LIST_PROVINCES
    @cod_department CHAR(2)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cod_province, name FROM dbo.UBIGEO_PROVINCE WHERE cod_department = @cod_department ORDER BY name;
END
GO

CREATE OR ALTER PROCEDURE dbo.SP_LIST_DISTRICTS
    @cod_province CHAR(4)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cod_district, name FROM dbo.UBIGEO_DISTRICT WHERE cod_province = @cod_province ORDER BY name;
END
GO

/* ========================================================================= CONSULTA DE PACIENTES */

-- Vista con los nombres de los catalogos (la usan SP_LIST_PATIENTS y SP_GET_PATIENT)
CREATE OR ALTER VIEW dbo.VW_PATIENT
AS
SELECT
    p.cod_patient,
    p.cod_document_type, dt.name AS document_type_name,
    p.document_number, p.clinical_record,
    p.names, p.paternal_last_name, p.maternal_last_name,
    p.birth_date, p.sex, p.phone, p.email,
    p.cod_district, di.name AS district_name,
    pr.cod_province, pr.name AS province_name,
    de.cod_department, de.name AS department_name,
    p.address,
    p.cod_smoking_status, ss.name AS smoking_status_name,
    p.treating_physician, p.notes, p.state,
    p.user_created, p.creation_date, p.modifying_user, p.modification_date
FROM dbo.PATIENT p
INNER JOIN dbo.DOCUMENT_TYPE dt ON dt.cod_document_type = p.cod_document_type
LEFT JOIN dbo.SMOKING_STATUS ss ON ss.cod_smoking_status = p.cod_smoking_status
LEFT JOIN dbo.UBIGEO_DISTRICT di ON di.cod_district = p.cod_district
LEFT JOIN dbo.UBIGEO_PROVINCE pr ON pr.cod_province = di.cod_province
LEFT JOIN dbo.UBIGEO_DEPARTMENT de ON de.cod_department = pr.cod_department;
GO

-- Que pacientes ve cada usuario lo decide dbo.FN_VISIBLE_PATIENTS (se crea en SP_CASES.sql,
-- porque depende de PATHOLOGY_CASE). Hay que ejecutar ese script despues de este.
CREATE OR ALTER PROCEDURE dbo.SP_LIST_PATIENTS
    @cod_user  INT,                   -- usuario que consulta (del token): define que pacientes ve
    @search    NVARCHAR(100) = NULL,  -- documento, historia clinica, nombres o apellidos
    @state     VARCHAR(3)    = NULL,  -- ACT | INA | NULL (todos)
    @page      INT           = 1,
    @page_size INT           = 20
AS
BEGIN
    SET NOCOUNT ON;

    IF @page < 1 SET @page = 1;
    IF @page_size < 1 SET @page_size = 20;
    IF @page_size > 100 SET @page_size = 100;
    SET @search = NULLIF(LTRIM(RTRIM(@search)), N'');

    SELECT v.*, COUNT(*) OVER () AS total_rows
    FROM dbo.VW_PATIENT v
    INNER JOIN dbo.FN_VISIBLE_PATIENTS(@cod_user) vis ON vis.cod_patient = v.cod_patient
    WHERE (@state IS NULL OR v.state = @state)
      AND (@search IS NULL
           OR v.document_number LIKE @search + '%'
           OR v.clinical_record LIKE @search + '%'
           -- Nombre: cada palabra escrita debe aparecer (en cualquier orden), sin distinguir tildes
           -- ni mayusculas: "maria gomez" encuentra "Pérez Gómez, María Elena"
           OR NOT EXISTS (SELECT 1 FROM STRING_SPLIT(@search, N' ') w
                          WHERE w.value <> N''
                            AND (v.names + N' ' + v.paternal_last_name + N' ' + ISNULL(v.maternal_last_name, N''))
                                COLLATE Latin1_General_CI_AI NOT LIKE N'%' + w.value + N'%'))
    ORDER BY v.paternal_last_name, v.maternal_last_name, v.names, v.cod_patient
    OFFSET (@page - 1) * @page_size ROWS
    FETCH NEXT @page_size ROWS ONLY;
END
GO

-- Si el usuario no puede ver al paciente, no devuelve nada (igual que si no existiera)
CREATE OR ALTER PROCEDURE dbo.SP_GET_PATIENT
    @cod_patient INT,
    @cod_user    INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT v.*, 1 AS total_rows
    FROM dbo.VW_PATIENT v
    INNER JOIN dbo.FN_VISIBLE_PATIENTS(@cod_user) vis ON vis.cod_patient = v.cod_patient
    WHERE v.cod_patient = @cod_patient;
END
GO

/* ========================================================================= ESCRITURA */

-- Comprueba catalogos y duplicados. Devuelve 0 si todo esta bien o el codigo de error.
CREATE OR ALTER PROCEDURE dbo.SP_VALIDATE_PATIENT
    @cod_patient        INT,          -- NULL al crear
    @cod_document_type  VARCHAR(3),
    @document_number    VARCHAR(20),
    @clinical_record    VARCHAR(30),
    @cod_district       CHAR(6),
    @result             INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @result = 0;

    IF NOT EXISTS (SELECT 1 FROM dbo.DOCUMENT_TYPE WHERE cod_document_type = @cod_document_type AND state = 'ACT')
        SET @result = -3;
    ELSE IF @cod_district IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UBIGEO_DISTRICT WHERE cod_district = @cod_district)
        SET @result = -6;
    ELSE IF EXISTS (SELECT 1 FROM dbo.PATIENT
                    WHERE cod_document_type = @cod_document_type AND document_number = @document_number
                      AND (@cod_patient IS NULL OR cod_patient <> @cod_patient))
        SET @result = -1;
    ELSE IF @clinical_record IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.PATIENT
                    WHERE clinical_record = @clinical_record AND (@cod_patient IS NULL OR cod_patient <> @cod_patient))
        SET @result = -2;
END
GO

CREATE OR ALTER PROCEDURE dbo.SP_INSERT_PATIENT
    @cod_document_type  VARCHAR(3),
    @document_number    VARCHAR(20),
    @clinical_record    VARCHAR(30),
    @names              NVARCHAR(100),
    @paternal_last_name NVARCHAR(75),
    @maternal_last_name NVARCHAR(75),
    @birth_date         DATE,
    @sex                CHAR(1),
    @phone              VARCHAR(20),
    @email              VARCHAR(150),
    @cod_district       CHAR(6),
    @address            NVARCHAR(250),
    @treating_physician NVARCHAR(150),
    @notes              NVARCHAR(500),
    @user               VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @result INT;
    EXEC dbo.SP_VALIDATE_PATIENT NULL, @cod_document_type, @document_number, @clinical_record,
                                 @cod_district, @result OUTPUT;
    IF @result <> 0
    BEGIN
        SELECT @result AS result;
        RETURN;
    END

    INSERT INTO dbo.PATIENT (cod_document_type, document_number, clinical_record, names, paternal_last_name,
                             maternal_last_name, birth_date, sex, phone, email, cod_district, address,
                             treating_physician, notes, user_created)
    VALUES (@cod_document_type, @document_number, @clinical_record, @names, @paternal_last_name,
            @maternal_last_name, @birth_date, @sex, @phone, @email, @cod_district, @address,
            @treating_physician, @notes, @user);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS result;
END
GO

CREATE OR ALTER PROCEDURE dbo.SP_UPDATE_PATIENT
    @cod_patient        INT,
    @cod_document_type  VARCHAR(3),
    @document_number    VARCHAR(20),
    @clinical_record    VARCHAR(30),
    @names              NVARCHAR(100),
    @paternal_last_name NVARCHAR(75),
    @maternal_last_name NVARCHAR(75),
    @birth_date         DATE,
    @sex                CHAR(1),
    @phone              VARCHAR(20),
    @email              VARCHAR(150),
    @cod_district       CHAR(6),
    @address            NVARCHAR(250),
    @treating_physician NVARCHAR(150),
    @notes              NVARCHAR(500),
    @user               VARCHAR(100),
    @can_fix_identity   BIT           = 0,     -- el usuario tiene el permiso PATIENT_MANAGE
    @identity_reason    NVARCHAR(300) = NULL   -- va a la auditoria
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.PATIENT WHERE cod_patient = @cod_patient)
    BEGIN
        SELECT -4 AS result;
        RETURN;
    END

    DECLARE @result INT;
    EXEC dbo.SP_VALIDATE_PATIENT @cod_patient, @cod_document_type, @document_number, @clinical_record,
                                 @cod_district, @result OUTPUT;
    IF @result <> 0
    BEGIN
        SELECT @result AS result;
        RETURN;
    END

    -- Identidad protegida: con un informe entregado, cambiar documento, nombre o nacimiento
    -- podria atribuir ese informe a otra persona
    IF EXISTS (SELECT 1 FROM dbo.PATIENT
               WHERE cod_patient = @cod_patient
                 AND (cod_document_type <> @cod_document_type OR document_number <> @document_number
                      OR names <> @names OR paternal_last_name <> @paternal_last_name
                      OR ISNULL(maternal_last_name, N'') <> ISNULL(@maternal_last_name, N'') OR birth_date <> @birth_date))
       AND EXISTS (SELECT 1 FROM dbo.PATHOLOGY_CASE WHERE cod_patient = @cod_patient AND cod_status = 'ENT')
    BEGIN
        IF @can_fix_identity = 0
        BEGIN SELECT -9 AS result; RETURN; END
        IF NULLIF(LTRIM(RTRIM(@identity_reason)), N'') IS NULL
        BEGIN SELECT -10 AS result; RETURN; END
    END

    UPDATE dbo.PATIENT
    SET cod_document_type = @cod_document_type,
        document_number = @document_number,
        clinical_record = @clinical_record,
        names = @names,
        paternal_last_name = @paternal_last_name,
        maternal_last_name = @maternal_last_name,
        birth_date = @birth_date,
        sex = @sex,
        phone = @phone,
        email = @email,
        cod_district = @cod_district,
        address = @address,
        treating_physician = @treating_physician,
        notes = @notes,
        modifying_user = @user,
        modification_date = SYSDATETIME()
    WHERE cod_patient = @cod_patient;

    SELECT @cod_patient AS result;
END
GO

CREATE OR ALTER PROCEDURE dbo.SP_UPDATE_PATIENT_STATE
    @cod_patient INT,
    @state       VARCHAR(3),
    @user        VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.PATIENT WHERE cod_patient = @cod_patient)
    BEGIN
        SELECT -4 AS result;
        RETURN;
    END

    -- No se desactiva con casos abiertos. Cuentan los de todos los medicos, no solo los que ve el usuario.
    -- (PATHOLOGY_CASE se crea en SP_CASES.sql, que se ejecuta despues de este script)
    UPDATE p
    SET state = @state, modifying_user = @user, modification_date = SYSDATETIME()
    FROM dbo.PATIENT p
    WHERE p.cod_patient = @cod_patient
      AND (@state <> 'INA'
           OR NOT EXISTS (SELECT 1 FROM dbo.PATHOLOGY_CASE c
                          INNER JOIN dbo.CASE_STATUS s ON s.cod_status = c.cod_status
                          WHERE c.cod_patient = p.cod_patient AND s.is_final = 0));

    IF @@ROWCOUNT = 0
        SELECT -8 AS result;
    ELSE
        SELECT @cod_patient AS result;
END
GO
