/*
    Menu organizado alrededor del CASO (paciente + muestra + imagenes + analisis + diagnostico).

    Antes                          Ahora
    -----------------------------  ------------------------------------------
    2  Dashboard      dashboard    2  Inicio               dashboard
    3  Prediccion     prediction   3  Bandeja de trabajo   worklist
    4  Nueva Pred.    new (hijo)   4  Casos                cases
    5  Resultado      result       (se elimina: es parte del caso)
    6  Historial      history      (se elimina: es un filtro de Casos)
    7  Pacientes      patients     7  Pacientes            patients
    8  Reportes       reports      8  Informes             reports
    9  Estadisticas   statistics   9  Estadisticas         statistics
    11 Configuracion  configuration 11 Mi cuenta           account

    El orden y los grupos del menu los define el frontend:
    project_lung_xai_frontend/src/app/module/home/interfaces/menu-groups.ts

    Se puede volver a ejecutar sin romper nada.
    Ejecutar despues de los scripts de database/procedures (ver README).
*/
USE LUNG_XAI;
GO

SET XACT_ABORT ON;
BEGIN TRAN;

UPDATE dbo.ROUTE_SYSTEM SET route_name = N'Inicio', route_path = 'dashboard', cod_route_parent = NULL, icon_name = 'dasboard',
       description = N'Resumen del día según el rol: casos pendientes y avisos.'
WHERE cod_route = 2;

UPDATE dbo.ROUTE_SYSTEM SET route_name = N'Bandeja de trabajo', route_path = 'worklist', cod_route_parent = NULL, icon_name = 'worklist',
       description = N'Casos que le tocan al usuario: cargar imágenes, revisar o dar segunda opinión.'
WHERE cod_route = 3;

UPDATE dbo.ROUTE_SYSTEM SET route_name = N'Casos', route_path = 'cases', cod_route_parent = NULL, icon_name = 'cases',
       description = N'Muestras, imágenes, análisis con IA y diagnóstico del patólogo.'
WHERE cod_route = 4;

UPDATE dbo.ROUTE_SYSTEM SET route_name = N'Pacientes', route_path = 'patients', cod_route_parent = NULL, icon_name = 'patient',
       description = N'Registro y ficha de los pacientes.'
WHERE cod_route = 7;

UPDATE dbo.ROUTE_SYSTEM SET route_name = N'Informes', route_path = 'reports', cod_route_parent = NULL, icon_name = 'report',
       description = N'Informes anatomopatológicos firmados.'
WHERE cod_route = 8;

UPDATE dbo.ROUTE_SYSTEM SET route_name = N'Estadísticas', route_path = 'statistics', cod_route_parent = NULL, icon_name = 'stadistic',
       description = N'Indicadores del servicio y del modelo de IA.'
WHERE cod_route = 9;

UPDATE dbo.ROUTE_SYSTEM SET route_name = N'Mi cuenta', route_path = 'account', cod_route_parent = NULL, icon_name = 'config',
       description = N'Datos personales, contraseña y verificación en dos pasos.'
WHERE cod_route = 11;

-- Resultado e Historial pasan a ser parte de Casos
DELETE FROM dbo.ROLE_ROUTE WHERE cod_route IN (5, 6);
DELETE FROM dbo.ROUTE_SYSTEM WHERE cod_route IN (5, 6);

COMMIT;
GO

/* Pantallas por rol (se busca el rol por su nombre: los codigos de los roles nuevos pueden variar) */
SET XACT_ABORT ON;
BEGIN TRAN;

DECLARE @map TABLE (role_name NVARCHAR(50), route_path VARCHAR(50));
INSERT @map VALUES
    -- Administrador: todo
    (N'Administrador', 'dashboard'), (N'Administrador', 'worklist'), (N'Administrador', 'cases'),
    (N'Administrador', 'patients'), (N'Administrador', 'reports'), (N'Administrador', 'statistics'),
    (N'Administrador', 'users'), (N'Administrador', 'permissions'), (N'Administrador', 'audit'),
    (N'Administrador', 'account'),
    -- Tecnologo: registra pacientes y carga imagenes
    (N'Tecnólogo de laboratorio', 'dashboard'), (N'Tecnólogo de laboratorio', 'worklist'),
    (N'Tecnólogo de laboratorio', 'cases'), (N'Tecnólogo de laboratorio', 'patients'),
    (N'Tecnólogo de laboratorio', 'account'),
    -- Patologo: analiza, valida y firma
    (N'Médico Patólogo', 'dashboard'), (N'Médico Patólogo', 'worklist'), (N'Médico Patólogo', 'cases'),
    (N'Médico Patólogo', 'patients'), (N'Médico Patólogo', 'reports'), (N'Médico Patólogo', 'account'),
    -- Jefe de Patologia: lo del patologo + estadisticas
    (N'Jefe de Patología', 'dashboard'), (N'Jefe de Patología', 'worklist'), (N'Jefe de Patología', 'cases'),
    (N'Jefe de Patología', 'patients'), (N'Jefe de Patología', 'reports'), (N'Jefe de Patología', 'statistics'),
    (N'Jefe de Patología', 'account'),
    -- Medico tratante: consulta
    (N'Médico tratante', 'dashboard'), (N'Médico tratante', 'cases'), (N'Médico tratante', 'patients'),
    (N'Médico tratante', 'reports'), (N'Médico tratante', 'account');

DELETE rr
FROM dbo.ROLE_ROUTE rr
JOIN dbo.ROLE_USER r ON r.cod_role = rr.cod_role
WHERE r.name IN (SELECT DISTINCT role_name FROM @map);

INSERT dbo.ROLE_ROUTE (cod_role, cod_route)
SELECT r.cod_role, rs.cod_route
FROM @map m
JOIN dbo.ROLE_USER r ON r.name = m.role_name
JOIN dbo.ROUTE_SYSTEM rs ON rs.route_path = m.route_path;

COMMIT;
GO

-- Verificacion
SELECT r.name AS rol,
       STRING_AGG(rs.route_path, ', ') WITHIN GROUP (ORDER BY rs.cod_route) AS pantallas
FROM dbo.ROLE_USER r
LEFT JOIN dbo.ROLE_ROUTE rr ON rr.cod_role = r.cod_role
LEFT JOIN dbo.ROUTE_SYSTEM rs ON rs.cod_route = rr.cod_route
GROUP BY r.cod_role, r.name
ORDER BY r.cod_role;
