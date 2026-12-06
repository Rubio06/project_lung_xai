/*
    Agrega la columna icon_name a ROUTE_SYSTEM y asigna el icono de cada modulo.

    Los nombres deben coincidir con las claves de ICONS en el frontend:
      project_lung_xai_frontend/src/app/shared/interfaces/icons.intefaces.ts

    El menu (sidebarmenu.component.html) solo dibuja iconos en el primer nivel
    (level 0), por eso los submenus (Nueva Prediccion, Resultado) quedan sin icono.

    Ejecutar DESPUES de fix_routes_sin_raiz_system.sql
*/
USE LUNG_XAI;
GO

-- 1. Agregar la columna (solo si no existe)
IF COL_LENGTH('dbo.ROUTE_SYSTEM', 'icon_name') IS NULL
    ALTER TABLE dbo.ROUTE_SYSTEM ADD icon_name VARCHAR(100) NULL;
GO

-- 2. Asignar el icono de cada modulo
UPDATE dbo.ROUTE_SYSTEM
SET icon_name = CASE cod_route
    WHEN 2  THEN 'dasboard'      -- Dashboard
    WHEN 3  THEN 'prediction'    -- Prediccion
    WHEN 6  THEN 'historic'      -- Historial
    WHEN 7  THEN 'patient'       -- Pacientes
    WHEN 8  THEN 'report'        -- Reportes
    WHEN 9  THEN 'stadistic'     -- Estadisticas
    WHEN 10 THEN 'userSideBar'   -- Usuarios
    WHEN 11 THEN 'config'        -- Configuracion
    ELSE icon_name
END;
GO

-- 3. Que el procedimiento devuelva la columna real (antes devolvia NULL)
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
        rs.icon_name
    FROM dbo.ROUTE_SYSTEM rs
    INNER JOIN dbo.ROLE_ROUTE rr ON rr.cod_route = rs.cod_route
    WHERE rr.cod_role = @cod_role
    ORDER BY rs.cod_route_parent, rs.cod_route;
END
GO

-- Verificacion
SELECT cod_route, route_name, route_path, cod_route_parent, icon_name
FROM dbo.ROUTE_SYSTEM
ORDER BY ISNULL(cod_route_parent, cod_route), cod_route;
