/*
    Cambio obligatorio de contrasena en el primer ingreso.

    - UNIQUE_USER.must_change_password: 1 = la contrasena la puso un administrador
      y el usuario debe cambiarla antes de usar el sistema.
    - Los usuarios que ya existian quedan en 0; los NUEVOS nacen en 1 (valor por defecto),
      asi SP_INSERT_USER no necesita cambios.
    - Se pone en 0 al cambiarla el propio usuario o al restablecerla con el enlace del correo
      (AuthDL.UpdatePasswordAsync), porque en ambos casos la eligio el.
    - SP_VALIDATE_USER, SP_GET_USER_BY_ID y SP_LIST_USERS devuelven la columna.
*/
USE LUNG_XAI;
GO

IF COL_LENGTH('dbo.UNIQUE_USER', 'must_change_password') IS NULL
BEGIN
    -- Existentes: 0
    ALTER TABLE dbo.UNIQUE_USER
        ADD must_change_password BIT NOT NULL CONSTRAINT DF_UNIQUE_USER_must_change_password DEFAULT 0;
END
GO

-- Nuevos: 1 (se cambia solo la restriccion por defecto)
IF EXISTS (SELECT 1 FROM sys.default_constraints
           WHERE name = 'DF_UNIQUE_USER_must_change_password' AND definition = '((0))')
BEGIN
    ALTER TABLE dbo.UNIQUE_USER DROP CONSTRAINT DF_UNIQUE_USER_must_change_password;
    ALTER TABLE dbo.UNIQUE_USER ADD CONSTRAINT DF_UNIQUE_USER_must_change_password DEFAULT 1 FOR must_change_password;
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
        CASE WHEN u.lockout_until > SYSDATETIME() THEN u.lockout_until END AS lockout_until,
        CAST(CASE WHEN u.lockout_until > SYSDATETIME() THEN 1 ELSE 0 END AS BIT) AS is_locked,
        r.name AS name_role
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
    ORDER BY u.cod_user;
END
GO
