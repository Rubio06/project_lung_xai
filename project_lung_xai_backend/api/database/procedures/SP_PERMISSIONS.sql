/*
    Roles y permisos: que pantallas (ROUTE_SYSTEM) ve cada rol (ROLE_ROUTE).

    - SP_LIST_ROUTES          todas las pantallas del sistema.
    - SP_LIST_ROLE_ROUTES     todas las asignaciones rol -> pantalla.
    - SP_SET_ROLE_ROUTES      reemplaza las pantallas de un rol (transaccion).
                              Las reglas (pantallas solo de administrador, padres
                              de subpantallas...) se validan en 2.BusinessLayer/PermissionBL.
    - SP_ROLE_HAS_ROUTE       el backend lo usa para proteger endpoints por pantalla
                              ([RequireRoute("patients")]).
    - Nueva pantalla "Roles y permisos" (route_path = 'permissions') solo para el Administrador.

    Endpoints: /system/permissions (solo rol Administrador)
*/
USE LUNG_XAI;
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_LIST_ROUTES
AS
BEGIN
    SET NOCOUNT ON;

    SELECT rs.cod_route, rs.route_name, rs.route_path, rs.description, rs.cod_route_parent, rs.icon_name
    FROM dbo.ROUTE_SYSTEM rs
    ORDER BY ISNULL(rs.cod_route_parent, rs.cod_route), rs.cod_route;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_LIST_ROLE_ROUTES
AS
BEGIN
    SET NOCOUNT ON;

    SELECT rr.cod_role, rr.cod_route
    FROM dbo.ROLE_ROUTE rr
    ORDER BY rr.cod_role, rr.cod_route;
END
GO

/* ---------------------------------------------------------------------------
   @routes: lista de cod_route separados por coma, ej. '2,3,4,6'
   Devuelve result: @cod_role si todo bien, -3 si el rol no existe / inactivo,
   -6 si alguna pantalla no existe.
--------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_SET_ROLE_ROUTES
    @cod_role INT,
    @routes   VARCHAR(1000)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.ROLE_USER WHERE cod_role = @cod_role AND state = 'ACT')
    BEGIN
        SELECT -3 AS result;
        RETURN;
    END

    DECLARE @ids TABLE (cod_route INT PRIMARY KEY);
    INSERT INTO @ids (cod_route)
    SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(value)) AS INT)
    FROM STRING_SPLIT(ISNULL(@routes, ''), ',')
    WHERE LTRIM(RTRIM(value)) <> '';

    IF EXISTS (SELECT 1 FROM @ids i LEFT JOIN dbo.ROUTE_SYSTEM rs ON rs.cod_route = i.cod_route
               WHERE i.cod_route IS NULL OR rs.cod_route IS NULL)
    BEGIN
        SELECT -6 AS result;
        RETURN;
    END

    BEGIN TRANSACTION;
        DELETE FROM dbo.ROLE_ROUTE WHERE cod_role = @cod_role;
        INSERT INTO dbo.ROLE_ROUTE (cod_role, cod_route) SELECT @cod_role, cod_route FROM @ids;
    COMMIT TRANSACTION;

    SELECT @cod_role AS result;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_ROLE_HAS_ROUTE
    @cod_role   INT,
    @route_path VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(CASE WHEN EXISTS (
        SELECT 1
        FROM dbo.ROLE_ROUTE rr
        INNER JOIN dbo.ROUTE_SYSTEM rs ON rs.cod_route = rr.cod_route
        WHERE rr.cod_role = @cod_role AND rs.route_path = @route_path
    ) THEN 1 ELSE 0 END AS BIT) AS has_route;
END
GO

/* ---------------------------------------------------------------------------
   Pantalla "Roles y permisos" solo para el Administrador (cod_role = 1)
--------------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.ROUTE_SYSTEM WHERE route_path = 'permissions')
BEGIN
    INSERT INTO dbo.ROUTE_SYSTEM (route_name, route_path, description, cod_route_parent, icon_name)
    VALUES (N'Roles y permisos', 'permissions', N'Pantallas que puede ver cada rol', NULL, 'permissions');
END
GO

INSERT INTO dbo.ROLE_ROUTE (cod_role, cod_route)
SELECT 1, rs.cod_route
FROM dbo.ROUTE_SYSTEM rs
WHERE rs.route_path = 'permissions'
  AND NOT EXISTS (SELECT 1 FROM dbo.ROLE_ROUTE rr WHERE rr.cod_role = 1 AND rr.cod_route = rs.cod_route);
GO
