/*
    Cierre de sesiones (revocacion de tokens JWT).

    - UNIQUE_USER.session_version: contador que viaja en el token (claim "sv").
      En cada peticion el backend compara el del token con el de la base de datos
      (Program.cs -> OnTokenValidated). Si no coinciden, el token deja de valer.
    - SP_REVOKE_USER_SESSIONS: incrementa el contador -> se cierran TODAS las sesiones
      abiertas de ese usuario (en cualquier navegador o equipo).
    - Tambien se incrementa al restablecer la contrasena (AuthDL.UpdatePasswordAsync).
    - SP_VALIDATE_USER y SP_GET_USER_BY_ID devuelven ahora session_version.
*/
USE LUNG_XAI;
GO

IF COL_LENGTH('dbo.UNIQUE_USER', 'session_version') IS NULL
BEGIN
    ALTER TABLE dbo.UNIQUE_USER
        ADD session_version INT NOT NULL CONSTRAINT DF_UNIQUE_USER_session_version DEFAULT 0;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_REVOKE_USER_SESSIONS
    @cod_user INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.UNIQUE_USER
    SET session_version = session_version + 1
    WHERE cod_user = @cod_user;

    -- -4: el usuario no existe (UserDbResult.UsuarioNoExiste)
    IF @@ROWCOUNT = 0
        SELECT -4 AS result;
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
        r.name AS name_role
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
    WHERE u.cod_user = @cod_user;
END
GO
