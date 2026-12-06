/*
    SP_GET_ROUTES
    Devuelve las rutas del menu asignadas a un rol.
    Lo usa: 3.DataLayer/Repositories/HomeDL.cs -> GetAllWhereAsync(cod_role)
    Endpoint: GET /system/home/get-routes
*/
USE LUNG_XAI;
GO

CREATE OR ALTER PROCEDURE dbo.SP_GET_ROUTES
    @cod_role INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        rs.cod_route,
        rs.route_name,
        rs.route_path,
        rs.description,
        rs.cod_route_parent,
        rs.icon_name   -- columna creada en database/seed/add_icon_name_routes.sql
    FROM dbo.ROUTE_SYSTEM rs
    INNER JOIN dbo.ROLE_ROUTE rr ON rr.cod_route = rs.cod_route
    WHERE rr.cod_role = @cod_role
    ORDER BY rs.cod_route_parent, rs.cod_route;
END
GO
