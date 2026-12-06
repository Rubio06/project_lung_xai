/*
    Quita la ruta raiz "Sistema" (/system) del menu.

    Motivo:
      - /system es solo el prefijo de Angular (app.routes.ts) para la zona protegida.
        El menu ya lo agrega solo en sidebarmenu.component.ts: ['/system', ...segments]
      - Cada modulo (Dashboard, Prediccion, ...) pasa a ser una ruta raiz del menu.
      - route_path guarda solo SU segmento (sin "/" ni el path del padre), porque
        el frontend arma la URL completa uniendo padre + hijo.

    Resultado:
      Dashboard          -> /system/dashboard
      Prediccion         -> /system/prediction
        Nueva Prediccion -> /system/prediction/new
        Resultado        -> /system/prediction/result
      Historial          -> /system/history
      ...
*/
USE LUNG_XAI;
GO

SET XACT_ABORT ON;   -- si algo falla, se deshace todo
BEGIN TRANSACTION;

    -- 1. Quitar la ruta "Sistema" de los roles
    DELETE FROM dbo.ROLE_ROUTE WHERE cod_route = 1;

    -- 2. Los modulos que colgaban de "Sistema" pasan a ser raiz
    UPDATE dbo.ROUTE_SYSTEM SET cod_route_parent = NULL WHERE cod_route_parent = 1;

    -- 3. Eliminar la ruta "Sistema"
    DELETE FROM dbo.ROUTE_SYSTEM WHERE cod_route = 1;

    -- 4. Dejar en route_path solo el segmento de cada ruta
    UPDATE dbo.ROUTE_SYSTEM
    SET route_path = CASE cod_route
        WHEN 2  THEN 'dashboard'
        WHEN 3  THEN 'prediction'
        WHEN 4  THEN 'new'
        WHEN 5  THEN 'result'
        WHEN 6  THEN 'history'
        WHEN 7  THEN 'patients'
        WHEN 8  THEN 'reports'
        WHEN 9  THEN 'statistics'
        WHEN 10 THEN 'users'
        WHEN 11 THEN 'configuration'
        ELSE route_path
    END;

COMMIT TRANSACTION;
GO

-- Verificacion
SELECT cod_route, route_name, route_path, cod_route_parent
FROM dbo.ROUTE_SYSTEM
ORDER BY ISNULL(cod_route_parent, cod_route), cod_route;
