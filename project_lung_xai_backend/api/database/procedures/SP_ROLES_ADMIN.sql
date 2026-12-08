/*
    Administracion de roles (crear, editar, activar / desactivar).

    - Los roles no se borran: se desactivan (se conserva el historial y la auditoria).
    - Un rol inactivo no aparece al crear o editar usuarios (SP_GET_ROLES solo devuelve activos).
    - No se puede desactivar un rol con usuarios activos.
    - Las reglas del rol Administrador (no renombrar / no desactivar) estan en 2.BusinessLayer/PermissionBL.

    Codigos de resultado:
       > 0  correcto (en SP_INSERT_ROLE es el cod_role creado)
        -3  el rol no existe
        -7  ya existe un rol con ese nombre
        -8  el rol tiene usuarios activos (no se puede desactivar)
*/
USE LUNG_XAI;
GO

/* La columna se creo con largo 1 por error: no cabia ningun usuario */
IF COL_LENGTH('dbo.ROLE_USER', 'modifying_user') < 20
    ALTER TABLE dbo.ROLE_USER ALTER COLUMN modifying_user VARCHAR(20) NULL;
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
    @user        VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.ROLE_USER WHERE LTRIM(RTRIM(name)) = LTRIM(RTRIM(@name)))
    BEGIN
        SELECT -7 AS result;
        RETURN;
    END

    INSERT INTO dbo.ROLE_USER (name, description, state, user_created, creation_date)
    VALUES (@name, @description, 'ACT', @user, GETDATE());

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS result;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_UPDATE_ROLE
    @cod_role    INT,
    @name        VARCHAR(50),
    @description VARCHAR(200),
    @user        VARCHAR(20)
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
        modifying_user = @user,
        modification_date = GETDATE()
    WHERE cod_role = @cod_role;

    SELECT @cod_role AS result;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_UPDATE_ROLE_STATE
    @cod_role INT,
    @state    CHAR(3),
    @user     VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.ROLE_USER WHERE cod_role = @cod_role)
    BEGIN
        SELECT -3 AS result;
        RETURN;
    END

    IF @state = 'INA' AND EXISTS (SELECT 1 FROM dbo.UNIQUE_USER WHERE cod_role = @cod_role AND state = 'ACT')
    BEGIN
        SELECT -8 AS result;
        RETURN;
    END

    UPDATE dbo.ROLE_USER
    SET state = @state,
        modifying_user = @user,
        modification_date = GETDATE()
    WHERE cod_role = @cod_role;

    SELECT @cod_role AS result;
END
GO
