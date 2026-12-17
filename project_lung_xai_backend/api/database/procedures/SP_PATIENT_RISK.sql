/*
    Pacientes: permisos por accion, factores de riesgo y posibles duplicados.

    Permisos (ROLE_PERMISSION): que puede hacer un rol dentro de la pantalla de pacientes.
      PATIENT_EDIT     registrar pacientes y editar sus datos
      PATIENT_RISK     editar los factores de riesgo
      PATIENT_MANAGE   desactivar / activar, y corregir la identidad de un paciente con informes entregados
      (sin ninguno)    solo consulta
    Cada rol recibe sus permisos iniciales solo si todavia no tiene ninguno. Un rol nuevo solo consulta.

    Factores de riesgo
      - RISK_FACTOR           catalogo: que se pregunta y que detalle se pide. Agregar uno = insertar una fila.
      - PATIENT_RISK_FACTOR   respuesta de cada paciente: S = si, N = no, X = no se sabe.
                              Sin fila = nadie lo pregunto (no es lo mismo que "no").
      El tabaquismo (is_smoking = 1) comparte el dato con PATIENT.cod_smoking_status, que sigue siendo
      la unica fuente de "nunca fumo / exfumador / fumador actual"; aqui solo se agrega la cantidad y los años.
      Son contexto para el patologo: no cambian la prioridad del caso ni entran al modelo de IA.

    Procedimientos:
      - SP_LIST_PATIENT_PERMISSIONS        permisos del usuario.
      - SP_FIND_PATIENT_DUPLICATES         pacientes con los mismos apellidos y fecha de nacimiento.
      - SP_LIST_PATIENT_RISK_FACTORS       todos los factores con la respuesta del paciente.
      - SP_SAVE_PATIENT_RISK_FACTORS       reemplaza las respuestas. result: cod_patient, o -4 si no existe.

    Lo usan: 3.DataLayer/Repositories/PatientDL.cs
    Ejecutar despues de SP_PATIENTS.sql y SP_CASES.sql. Se puede volver a ejecutar.
*/
USE LUNG_XAI;
GO

/* ========================================================================= PERMISOS */

IF OBJECT_ID('dbo.ROLE_PERMISSION', 'U') IS NULL
    CREATE TABLE dbo.ROLE_PERMISSION (
        cod_role   INT         NOT NULL,
        permission VARCHAR(20) NOT NULL CONSTRAINT CK_ROLE_PERMISSION
                               CHECK (permission IN ('PATIENT_EDIT', 'PATIENT_RISK', 'PATIENT_MANAGE')),
        CONSTRAINT PK_ROLE_PERMISSION PRIMARY KEY (cod_role, permission)
    );
GO

INSERT INTO dbo.ROLE_PERMISSION (cod_role, permission)
SELECT r.cod_role, m.permission
FROM (VALUES
    (N'Administrador', 'PATIENT_EDIT'), (N'Administrador', 'PATIENT_RISK'), (N'Administrador', 'PATIENT_MANAGE'),
    (N'Jefe de Patología', 'PATIENT_EDIT'), (N'Jefe de Patología', 'PATIENT_RISK'), (N'Jefe de Patología', 'PATIENT_MANAGE'),
    (N'Tecnólogo de laboratorio', 'PATIENT_EDIT'), (N'Tecnólogo de laboratorio', 'PATIENT_RISK'),
    (N'Médico Patólogo', 'PATIENT_RISK')
    -- Medico tratante: solo consulta
) AS m (role_name, permission)
INNER JOIN dbo.ROLE_USER r ON r.name = m.role_name
WHERE NOT EXISTS (SELECT 1 FROM dbo.ROLE_PERMISSION x WHERE x.cod_role = r.cod_role);
GO

CREATE OR ALTER PROCEDURE dbo.SP_LIST_PATIENT_PERMISSIONS
    @cod_user INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.permission
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_PERMISSION p ON p.cod_role = u.cod_role
    WHERE u.cod_user = @cod_user AND u.state = 'ACT';
END
GO

/* ========================================================================= DUPLICADOS */

-- Sin distinguir tildes ni mayusculas. Solo entre los pacientes que el usuario puede ver.
CREATE OR ALTER PROCEDURE dbo.SP_FIND_PATIENT_DUPLICATES
    @paternal_last_name NVARCHAR(75),
    @maternal_last_name NVARCHAR(75),
    @birth_date         DATE,
    @cod_user           INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 5 v.*, 1 AS total_rows
    FROM dbo.VW_PATIENT v
    INNER JOIN dbo.FN_VISIBLE_PATIENTS(@cod_user) vis ON vis.cod_patient = v.cod_patient
    WHERE v.birth_date = @birth_date
      AND v.paternal_last_name COLLATE Latin1_General_CI_AI = @paternal_last_name
      AND ISNULL(v.maternal_last_name, N'') COLLATE Latin1_General_CI_AI = ISNULL(@maternal_last_name, N'')
    ORDER BY v.cod_patient;
END
GO

/* ========================================================================= FACTORES DE RIESGO */

IF OBJECT_ID('dbo.RISK_FACTOR', 'U') IS NULL
    CREATE TABLE dbo.RISK_FACTOR (
        cod_factor     VARCHAR(3)    NOT NULL CONSTRAINT PK_RISK_FACTOR PRIMARY KEY,
        name           NVARCHAR(80)  NOT NULL,
        hint           NVARCHAR(150) NOT NULL,
        -- Detalle que se pide si la respuesta es "si"
        detail_label   NVARCHAR(50)  NULL,   -- NULL = no se pide
        ask_occupation BIT           NOT NULL,
        ask_years      BIT           NOT NULL,
        ask_event_year BIT           NOT NULL,
        is_smoking     BIT           NOT NULL,
        sort_order     INT           NOT NULL,
        state          VARCHAR(3)    NOT NULL CONSTRAINT DF_RISK_FACTOR_state DEFAULT 'ACT'
                                     CONSTRAINT CK_RISK_FACTOR_state CHECK (state IN ('ACT', 'INA'))
    );
GO

MERGE dbo.RISK_FACTOR AS t
USING (VALUES
    ('TAB', N'Tabaquismo',                              N'Fuma o fumó alguna vez',              NULL,                 0, 1, 0, 1, 1),
    ('HTA', N'Humo de tabaco ajeno',                    N'Convivió o trabajó con fumadores',    N'Dónde',             0, 1, 0, 0, 2),
    ('LEN', N'Humo de leña o carbón',                   N'Para cocinar o calentarse',           N'Tipo de ambiente',  0, 1, 0, 0, 3),
    ('LAB', N'Exposición en el trabajo',                N'Asbesto, sílice u otras sustancias',  N'Sustancia',         1, 1, 0, 0, 4),
    ('AIR', N'Radón o contaminación del aire',          N'Muchas veces no se conoce',           N'Detalle',           0, 1, 0, 0, 5),
    ('FAM', N'Familiares con cáncer de pulmón',         N'Padres, hermanos o hijos',            N'Parentesco',        0, 0, 0, 0, 6),
    ('PUL', N'Enfermedad pulmonar previa',              N'EPOC, tuberculosis o fibrosis',       N'Cuál',              0, 0, 0, 0, 7),
    ('ONC', N'Cáncer previo o radioterapia en el tórax', N'De cualquier tipo',                  N'Detalle',           0, 0, 1, 0, 8)
) AS s (cod, name, hint, detail_label, occ, yrs, evt, smk, sort_order)
ON t.cod_factor = s.cod
WHEN MATCHED THEN UPDATE SET name = s.name, hint = s.hint, detail_label = s.detail_label, ask_occupation = s.occ,
                             ask_years = s.yrs, ask_event_year = s.evt, is_smoking = s.smk, sort_order = s.sort_order
WHEN NOT MATCHED THEN INSERT (cod_factor, name, hint, detail_label, ask_occupation, ask_years, ask_event_year, is_smoking, sort_order)
                      VALUES (s.cod, s.name, s.hint, s.detail_label, s.occ, s.yrs, s.evt, s.smk, s.sort_order);
GO

IF OBJECT_ID('dbo.PATIENT_RISK_FACTOR', 'U') IS NULL
    CREATE TABLE dbo.PATIENT_RISK_FACTOR (
        cod_patient        INT           NOT NULL CONSTRAINT FK_PRF_PATIENT REFERENCES dbo.PATIENT (cod_patient),
        cod_factor         VARCHAR(3)    NOT NULL CONSTRAINT FK_PRF_FACTOR REFERENCES dbo.RISK_FACTOR (cod_factor),
        answer             CHAR(1)       NOT NULL CONSTRAINT CK_PRF_answer CHECK (answer IN ('S', 'N', 'X')),
        detail             NVARCHAR(150) NULL,
        occupation         NVARCHAR(100) NULL,
        years              INT           NULL CONSTRAINT CK_PRF_years CHECK (years BETWEEN 0 AND 120),
        event_year         INT           NULL,
        cigarettes_per_day INT           NULL CONSTRAINT CK_PRF_cigarettes CHECK (cigarettes_per_day BETWEEN 1 AND 200),
        modifying_user     VARCHAR(100)  NOT NULL,
        modification_date  DATETIME2(0)  NOT NULL CONSTRAINT DF_PRF_date DEFAULT SYSDATETIME(),
        CONSTRAINT PK_PATIENT_RISK_FACTOR PRIMARY KEY (cod_patient, cod_factor),
        -- El detalle solo tiene sentido si la respuesta es "si"
        CONSTRAINT CK_PRF_detail CHECK (answer = 'S' OR (detail IS NULL AND occupation IS NULL AND years IS NULL
                                                         AND event_year IS NULL AND cigarettes_per_day IS NULL))
    );
GO

CREATE OR ALTER PROCEDURE dbo.SP_LIST_PATIENT_RISK_FACTORS
    @cod_patient INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT f.cod_factor, f.name, f.hint, f.detail_label, f.ask_occupation, f.ask_years, f.ask_event_year, f.is_smoking,
           -- Tabaquismo: manda PATIENT.cod_smoking_status (puede venir de antes de esta tabla)
           CASE WHEN f.is_smoking = 1 AND p.cod_smoking_status = 'NUN' THEN 'N'
                WHEN f.is_smoking = 1 AND p.cod_smoking_status IS NOT NULL THEN 'S'
                ELSE r.answer END AS answer,
           CASE WHEN f.is_smoking = 1 AND p.cod_smoking_status <> 'NUN' THEN p.cod_smoking_status END AS smoking_status,
           r.detail, r.occupation, r.years, r.event_year, r.cigarettes_per_day
    FROM dbo.PATIENT p
    CROSS JOIN dbo.RISK_FACTOR f
    LEFT JOIN dbo.PATIENT_RISK_FACTOR r ON r.cod_patient = p.cod_patient AND r.cod_factor = f.cod_factor
    WHERE p.cod_patient = @cod_patient AND f.state = 'ACT'
    ORDER BY f.sort_order;
END
GO

-- @items: JSON con una entrada por factor (answer null = sin responder). Los valida 2.BusinessLayer/PatientBL.
CREATE OR ALTER PROCEDURE dbo.SP_SAVE_PATIENT_RISK_FACTORS
    @cod_patient INT,
    @items       NVARCHAR(MAX),
    @user        VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @t TABLE (cod_factor VARCHAR(3) PRIMARY KEY, answer CHAR(1), smoking_status VARCHAR(3), detail NVARCHAR(150),
                      occupation NVARCHAR(100), years INT, event_year INT, cigarettes_per_day INT);
    INSERT INTO @t
    SELECT cod_factor, answer, smoking_status, detail, occupation, years, event_year, cigarettes_per_day
    FROM OPENJSON(@items) WITH (cod_factor VARCHAR(3), answer CHAR(1), smoking_status VARCHAR(3), detail NVARCHAR(150),
                                occupation NVARCHAR(100), years INT, event_year INT, cigarettes_per_day INT);

    BEGIN TRAN;
        -- Bloquea al paciente: dos guardados simultaneos se hacen uno detras de otro
        UPDATE dbo.PATIENT SET modifying_user = @user, modification_date = SYSDATETIME() WHERE cod_patient = @cod_patient;
        IF @@ROWCOUNT = 0
        BEGIN ROLLBACK; SELECT -4 AS result; RETURN; END

        DELETE r FROM dbo.PATIENT_RISK_FACTOR r INNER JOIN @t t ON t.cod_factor = r.cod_factor
        WHERE r.cod_patient = @cod_patient;

        INSERT INTO dbo.PATIENT_RISK_FACTOR (cod_patient, cod_factor, answer, detail, occupation, years, event_year,
                                             cigarettes_per_day, modifying_user)
        SELECT @cod_patient, cod_factor, answer, detail, occupation, years, event_year, cigarettes_per_day, @user
        FROM @t WHERE answer IS NOT NULL;

        UPDATE p
        SET cod_smoking_status = CASE t.answer WHEN 'N' THEN 'NUN' WHEN 'S' THEN t.smoking_status END
        FROM dbo.PATIENT p
        INNER JOIN @t t ON 1 = 1
        INNER JOIN dbo.RISK_FACTOR f ON f.cod_factor = t.cod_factor AND f.is_smoking = 1
        WHERE p.cod_patient = @cod_patient;
    COMMIT;

    SELECT @cod_patient AS result;
END
GO
