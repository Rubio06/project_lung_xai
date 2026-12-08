/*
    Bloqueo por intentos fallidos y ultimo acceso.

    Columnas nuevas en UNIQUE_USER:
      - failed_attempts  intentos fallidos seguidos (vuelve a 0 al entrar bien o al bloquearse)
      - lockout_until    hasta cuando esta bloqueada la cuenta (NULL = no bloqueada)
      - last_login       ultimo inicio de sesion correcto

    Procedimientos:
      - SP_REGISTER_LOGIN_FAILURE  suma un intento; al llegar al maximo bloquea la cuenta.
      - SP_REGISTER_LOGIN_SUCCESS  limpia los intentos y guarda last_login.
      - SP_UNLOCK_USER             desbloqueo manual por un administrador.
      - SP_VALIDATE_USER, SP_GET_USER_BY_ID y SP_LIST_USERS devuelven los datos nuevos.

    Las fechas se comparan con SYSDATETIME() del propio SQL Server (una sola zona horaria).
*/
USE LUNG_XAI;
GO

IF COL_LENGTH('dbo.UNIQUE_USER', 'failed_attempts') IS NULL
    ALTER TABLE dbo.UNIQUE_USER ADD failed_attempts INT NOT NULL CONSTRAINT DF_UNIQUE_USER_failed_attempts DEFAULT 0;
GO
IF COL_LENGTH('dbo.UNIQUE_USER', 'lockout_until') IS NULL
    ALTER TABLE dbo.UNIQUE_USER ADD lockout_until DATETIME2(0) NULL;
GO
IF COL_LENGTH('dbo.UNIQUE_USER', 'last_login') IS NULL
    ALTER TABLE dbo.UNIQUE_USER ADD last_login DATETIME2(0) NULL;
GO

/* Ultimo acceso inicial: el ultimo LOGIN_OK que ya exista en la auditoria */
UPDATE u SET last_login = a.last_ok
FROM dbo.UNIQUE_USER u
CROSS APPLY (SELECT MAX(event_date) AS last_ok FROM dbo.AUDIT_LOG
             WHERE cod_user = u.cod_user AND action = 'LOGIN_OK') a
WHERE u.last_login IS NULL AND a.last_ok IS NOT NULL;
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_REGISTER_LOGIN_FAILURE
    @cod_user     INT,
    @max_attempts INT,
    @lock_minutes INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @attempts INT, @locked BIT = 0;

    -- Atomico: dos intentos simultaneos no se pisan
    UPDATE dbo.UNIQUE_USER
    SET @attempts = failed_attempts = failed_attempts + 1
    WHERE cod_user = @cod_user;

    IF @attempts >= @max_attempts
    BEGIN
        UPDATE dbo.UNIQUE_USER
        SET failed_attempts = 0,
            lockout_until = DATEADD(MINUTE, @lock_minutes, SYSDATETIME())
        WHERE cod_user = @cod_user;
        SET @locked = 1;
    END

    SELECT ISNULL(@attempts, 0) AS failed_attempts, @locked AS locked;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_REGISTER_LOGIN_SUCCESS
    @cod_user INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.UNIQUE_USER
    SET failed_attempts = 0,
        lockout_until = NULL,
        last_login = SYSDATETIME()
    WHERE cod_user = @cod_user;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_UNLOCK_USER
    @cod_user INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.UNIQUE_USER
    SET failed_attempts = 0,
        lockout_until = NULL
    WHERE cod_user = @cod_user;

    IF @@ROWCOUNT = 0
        SELECT -4 AS result;     -- UserDbResult.UsuarioNoExiste
    ELSE
        SELECT @cod_user AS result;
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
        CASE WHEN u.lockout_until > SYSDATETIME() THEN u.lockout_until END AS lockout_until,
        CAST(CASE WHEN u.lockout_until > SYSDATETIME() THEN 1 ELSE 0 END AS BIT) AS is_locked,
        r.name AS name_role
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
    ORDER BY u.cod_user;
END
GO
