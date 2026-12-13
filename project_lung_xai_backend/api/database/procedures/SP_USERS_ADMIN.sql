/*
    Modulo de administracion de usuarios y roles.

    Procedimientos:
      - SP_VALIDATE_USER        (modificado) ahora devuelve tambien u.state para que el login
                                 rechace a los usuarios inactivos.
      - SP_GET_ROLES            roles activos (para el desplegable).
      - SP_LIST_USERS           lista de usuarios SIN password_hash.
      - SP_INSERT_USER          crea un usuario.
      - SP_UPDATE_USER          edita datos y rol (el username no se cambia).
      - SP_UPDATE_USER_STATE    activa / desactiva (no se borran usuarios).

    Codigos de resultado (columna "result") de los SP de escritura:
       > 0  correcto (en SP_INSERT_USER es el cod_user creado)
        -1  el username ya existe
        -2  el email ya existe
        -3  el rol no existe o esta inactivo
        -4  el usuario no existe

    Lo usan: 3.DataLayer/Repositories/UserDL.cs y AuthDL.cs
    Endpoints: /system/users/...  (solo rol Administrador)
*/
USE LUNG_XAI;
GO

/* ---------------------------------------------------------------------------
   SP_VALIDATE_USER: misma consulta que antes + u.state
   (Version anterior: igual pero sin la columna state y sin SET NOCOUNT ON)
--------------------------------------------------------------------------- */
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
        r.name AS name_role
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_USER r ON u.cod_role = r.cod_role
    WHERE u.username = @username OR u.email = @username;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_GET_ROLES
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.cod_role, r.name, r.description
    FROM dbo.ROLE_USER r
    WHERE r.state = 'ACT'
    ORDER BY r.cod_role;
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
        r.name AS name_role
    FROM dbo.UNIQUE_USER u
    INNER JOIN dbo.ROLE_USER r ON r.cod_role = u.cod_role
    ORDER BY u.cod_user;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_INSERT_USER
    @username      VARCHAR(50),
    @name          VARCHAR(100),
    @first_name    VARCHAR(150),
    @email         VARCHAR(150),
    @password_hash VARCHAR(255),
    @cod_role      INT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.UNIQUE_USER WHERE username = @username)
    BEGIN SELECT -1 AS result; RETURN; END

    IF EXISTS (SELECT 1 FROM dbo.UNIQUE_USER WHERE email = @email)
    BEGIN SELECT -2 AS result; RETURN; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ROLE_USER WHERE cod_role = @cod_role AND state = 'ACT')
    BEGIN SELECT -3 AS result; RETURN; END

    INSERT INTO dbo.UNIQUE_USER (username, name, first_name, email, password_hash, state, registration_date, cod_role)
    VALUES (@username, @name, @first_name, @email, @password_hash, 'ACT', GETDATE(), @cod_role);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS result;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_UPDATE_USER
    @cod_user   INT,
    @name       VARCHAR(100),
    @first_name VARCHAR(150),
    @email      VARCHAR(150),
    @cod_role   INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.UNIQUE_USER WHERE cod_user = @cod_user)
    BEGIN SELECT -4 AS result; RETURN; END

    IF EXISTS (SELECT 1 FROM dbo.UNIQUE_USER WHERE email = @email AND cod_user <> @cod_user)
    BEGIN SELECT -2 AS result; RETURN; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ROLE_USER WHERE cod_role = @cod_role AND state = 'ACT')
    BEGIN SELECT -3 AS result; RETURN; END

    UPDATE dbo.UNIQUE_USER
    SET name       = @name,
        first_name = @first_name,
        email      = @email,
        cod_role   = @cod_role
    WHERE cod_user = @cod_user;

    SELECT @cod_user AS result;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_UPDATE_USER_STATE
    @cod_user INT,
    @state    VARCHAR(3)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.UNIQUE_USER WHERE cod_user = @cod_user)
    BEGIN SELECT -4 AS result; RETURN; END

    UPDATE dbo.UNIQUE_USER
    SET state = @state
    WHERE cod_user = @cod_user;

    SELECT @cod_user AS result;
END
GO
