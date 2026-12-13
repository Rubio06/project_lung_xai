/*
    Verificacion en dos pasos (MFA) con app de autenticacion (TOTP, RFC 6238).

    UNIQUE_USER
      - mfa_enabled    : 1 = el login pide el codigo de 6 digitos.
      - mfa_secret     : secreto TOTP CIFRADO (AES-GCM, clave Mfa:EncryptionKey). Mientras
                         mfa_enabled = 0 es el secreto pendiente de confirmar.
      - mfa_last_step  : ultimo intervalo de 30 s aceptado: el mismo codigo no se puede usar dos veces.
    ROLE_USER.mfa_required : el rol exige MFA (Administrador siempre).
    USER_MFA_RECOVERY      : codigos de recuperacion de un solo uso (solo el hash SHA-256).
*/
USE LUNG_XAI;
GO

IF COL_LENGTH('dbo.UNIQUE_USER', 'mfa_enabled') IS NULL
    ALTER TABLE dbo.UNIQUE_USER ADD mfa_enabled BIT NOT NULL CONSTRAINT DF_UNIQUE_USER_mfa_enabled DEFAULT 0;
IF COL_LENGTH('dbo.UNIQUE_USER', 'mfa_secret') IS NULL
    ALTER TABLE dbo.UNIQUE_USER ADD mfa_secret VARCHAR(255) NULL;
IF COL_LENGTH('dbo.UNIQUE_USER', 'mfa_last_step') IS NULL
    ALTER TABLE dbo.UNIQUE_USER ADD mfa_last_step BIGINT NULL;
IF COL_LENGTH('dbo.ROLE_USER', 'mfa_required') IS NULL
BEGIN
    ALTER TABLE dbo.ROLE_USER ADD mfa_required BIT NOT NULL CONSTRAINT DF_ROLE_USER_mfa_required DEFAULT 0;
END
GO

-- Roles nuevos: MFA obligatorio por defecto (los existentes conservan su valor)
IF EXISTS (SELECT 1 FROM sys.default_constraints
           WHERE name = 'DF_ROLE_USER_mfa_required' AND definition = '((0))')
BEGIN
    ALTER TABLE dbo.ROLE_USER DROP CONSTRAINT DF_ROLE_USER_mfa_required;
    ALTER TABLE dbo.ROLE_USER ADD CONSTRAINT DF_ROLE_USER_mfa_required DEFAULT 1 FOR mfa_required;
END
GO

-- Administrador: MFA obligatorio
UPDATE dbo.ROLE_USER SET mfa_required = 1 WHERE cod_role = 1;
GO

IF OBJECT_ID('dbo.USER_MFA_RECOVERY', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.USER_MFA_RECOVERY (
        cod_recovery  INT IDENTITY(1,1) CONSTRAINT PK_USER_MFA_RECOVERY PRIMARY KEY,
        cod_user      INT NOT NULL CONSTRAINT FK_USER_MFA_RECOVERY_USER REFERENCES dbo.UNIQUE_USER(cod_user) ON DELETE CASCADE,
        code_hash     CHAR(64) NOT NULL,
        used_date     DATETIME NULL,
        creation_date DATETIME NOT NULL CONSTRAINT DF_USER_MFA_RECOVERY_creation DEFAULT GETDATE()
    );
    CREATE INDEX IX_USER_MFA_RECOVERY_user ON dbo.USER_MFA_RECOVERY(cod_user, code_hash);
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_VALIDATE_USER
    @username VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.cod_user,
        u.username,
        u.name,
        u.first_name,
        u.email,
        u.cod_role,
        u.password_hash,
        u.state,
        u.session_version,
        u.last_login,
        u.must_change_password,
        u.mfa_enabled,
        u.mfa_secret,
        u.mfa_last_step,
        r.mfa_required,
        (SELECT COUNT(*) FROM dbo.USER_MFA_RECOVERY m WHERE m.cod_user = u.cod_user AND m.used_date IS NULL) AS recovery_codes_left,
        u.lockout_until,
        CAST(CASE WHEN u.lockout_until > SYSDATETIME() THEN 1 ELSE 0 END AS BIT) AS is_locked,
        CASE WHEN u.lockout_until > SYSDATETIME()
             THEN DATEDIFF(SECOND, SYSDATETIME(), u.lockout_until) ELSE 0 END AS lock_seconds_left,
        r.name AS name_role
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_USER r ON u.cod_role = r.cod_role
    WHERE u.username = @username OR u.email = @username;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_GET_USER_BY_ID
    @cod_user INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.cod_user,
        u.username,
        u.name,
        u.first_name,
        u.state,
        u.email,
        u.cod_role,
        u.password_hash,
        u.session_version,
        u.last_login,
        u.must_change_password,
        u.mfa_enabled,
        u.mfa_secret,
        u.mfa_last_step,
        r.mfa_required,
        (SELECT COUNT(*) FROM dbo.USER_MFA_RECOVERY m WHERE m.cod_user = u.cod_user AND m.used_date IS NULL) AS recovery_codes_left,
        u.lockout_until,
        CAST(CASE WHEN u.lockout_until > SYSDATETIME() THEN 1 ELSE 0 END AS BIT) AS is_locked,
        CASE WHEN u.lockout_until > SYSDATETIME()
             THEN DATEDIFF(SECOND, SYSDATETIME(), u.lockout_until) ELSE 0 END AS lock_seconds_left,
        r.name AS name_role
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
    WHERE u.cod_user = @cod_user;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_LIST_USERS
AS
BEGIN
    SET NOCOUNT ON;

    -- Nunca se devuelve password_hash
    SELECT
        u.cod_user,
        u.username,
        u.name,
        u.first_name,
        u.email,
        u.state,
        u.registration_date,
        u.cod_role,
        u.last_login,
        u.must_change_password,
        u.mfa_enabled,
        r.mfa_required,
        CASE WHEN u.lockout_until > SYSDATETIME() THEN u.lockout_until END AS lockout_until,
        CAST(CASE WHEN u.lockout_until > SYSDATETIME() THEN 1 ELSE 0 END AS BIT) AS is_locked,
        r.name AS name_role
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
    ORDER BY u.cod_user;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_LIST_ROLES_ADMIN
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.cod_role,
        r.name,
        r.description,
        r.state,
        r.mfa_required,
        (SELECT COUNT(*) FROM dbo.UNIQUE_USER u WHERE u.cod_role = r.cod_role AND u.state = 'ACT') AS active_users,
        (SELECT COUNT(*) FROM dbo.UNIQUE_USER u WHERE u.cod_role = r.cod_role) AS total_users
    FROM dbo.ROLE_USER r
    ORDER BY CASE WHEN r.state = 'ACT' THEN 0 ELSE 1 END, r.cod_role;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_INSERT_ROLE
    @name        VARCHAR(50),
    @description VARCHAR(200),
    @user        VARCHAR(20),
    @mfa_required BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.ROLE_USER WHERE LTRIM(RTRIM(name)) = LTRIM(RTRIM(@name)))
    BEGIN
        SELECT -7 AS result;
        RETURN;
    END

    INSERT INTO dbo.ROLE_USER (name, description, state, user_created, creation_date, mfa_required)
    VALUES (@name, @description, 'ACT', @user, GETDATE(), @mfa_required);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS result;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_UPDATE_ROLE
    @cod_role    INT,
    @name        VARCHAR(50),
    @description VARCHAR(200),
    @user        VARCHAR(20),
    @mfa_required BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.ROLE_USER WHERE cod_role = @cod_role)
    BEGIN
        SELECT -3 AS result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.ROLE_USER WHERE LTRIM(RTRIM(name)) = LTRIM(RTRIM(@name)) AND cod_role <> @cod_role)
    BEGIN
        SELECT -7 AS result;
        RETURN;
    END

    UPDATE dbo.ROLE_USER
    SET name = @name,
        description = @description,
        mfa_required = @mfa_required,
        modifying_user = @user,
        modification_date = GETDATE()
    WHERE cod_role = @cod_role;

    SELECT @cod_role AS result;
END
GO

/* --------------------------------------------------------------------------- */
-- Guarda el secreto pendiente (solo si el MFA aun no esta activo). Devuelve filas afectadas.
CREATE OR ALTER PROCEDURE dbo.SP_MFA_SET_SECRET
    @cod_user INT,
    @secret   VARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.UNIQUE_USER SET mfa_secret = @secret, mfa_last_step = NULL
    WHERE cod_user = @cod_user AND mfa_enabled = 0;
    SELECT @@ROWCOUNT AS result;
END
GO

/* --------------------------------------------------------------------------- */
-- Activa el MFA, guarda los codigos de recuperacion (hashes separados por coma)
-- y cierra las demas sesiones. -1 si no habia secreto pendiente o ya estaba activo.
CREATE OR ALTER PROCEDURE dbo.SP_MFA_ENABLE
    @cod_user INT,
    @step     BIGINT,
    @codes    VARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    UPDATE dbo.UNIQUE_USER
    SET mfa_enabled = 1, mfa_last_step = @step, session_version = session_version + 1
    WHERE cod_user = @cod_user AND mfa_enabled = 0 AND mfa_secret IS NOT NULL;

    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT -1 AS result;
        RETURN;
    END

    DELETE FROM dbo.USER_MFA_RECOVERY WHERE cod_user = @cod_user;
    INSERT INTO dbo.USER_MFA_RECOVERY (cod_user, code_hash)
    SELECT @cod_user, LTRIM(RTRIM(value)) FROM STRING_SPLIT(@codes, ',') WHERE LTRIM(RTRIM(value)) <> '';

    COMMIT TRANSACTION;
    SELECT 1 AS result;
END
GO

/* --------------------------------------------------------------------------- */
-- Acepta un intervalo TOTP solo si es posterior al ultimo usado (evita reutilizar un codigo).
CREATE OR ALTER PROCEDURE dbo.SP_MFA_ACCEPT_STEP
    @cod_user INT,
    @step     BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.UNIQUE_USER SET mfa_last_step = @step
    WHERE cod_user = @cod_user AND mfa_enabled = 1 AND (mfa_last_step IS NULL OR mfa_last_step < @step);
    SELECT @@ROWCOUNT AS result;
END
GO

/* --------------------------------------------------------------------------- */
-- Gasta un codigo de recuperacion. Devuelve used (0/1) y remaining.
CREATE OR ALTER PROCEDURE dbo.SP_MFA_USE_RECOVERY
    @cod_user  INT,
    @code_hash CHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE TOP (1) dbo.USER_MFA_RECOVERY SET used_date = GETDATE()
    WHERE cod_user = @cod_user AND code_hash = @code_hash AND used_date IS NULL;
    DECLARE @used INT = @@ROWCOUNT;

    SELECT @used AS used,
           (SELECT COUNT(*) FROM dbo.USER_MFA_RECOVERY WHERE cod_user = @cod_user AND used_date IS NULL) AS remaining;
END
GO

/* --------------------------------------------------------------------------- */
-- El administrador restablece el MFA (perdio el celular): lo desactiva, borra los codigos
-- y cierra sus sesiones. Si su rol lo exige, debera configurarlo de nuevo al entrar. -4 si no existe.
CREATE OR ALTER PROCEDURE dbo.SP_MFA_RESET
    @cod_user INT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.UNIQUE_USER WHERE cod_user = @cod_user)
    BEGIN
        SELECT -4 AS result;
        RETURN;
    END

    UPDATE dbo.UNIQUE_USER
    SET mfa_enabled = 0, mfa_secret = NULL, mfa_last_step = NULL, session_version = session_version + 1
    WHERE cod_user = @cod_user;
    DELETE FROM dbo.USER_MFA_RECOVERY WHERE cod_user = @cod_user;
    SELECT 1 AS result;
END
GO
