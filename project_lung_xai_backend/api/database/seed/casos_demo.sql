/*
    Casos de DEMOSTRACION (datos ficticios). NO ejecutar en produccion.

    Vincula pacientes de pacientes_demo.sql con dos medicos tratantes de prueba, para ver que cada
    uno solo ve a sus pacientes (ROLE_USER.data_scope = OWN):
      - lsalazar (Dr. Luis Salazar, Neumología): Quispe, Rojas, Cárdenas, Montes
      - crios    (Dra. Carmen Ríos, Oncología):  Pérez, Flores, Ramos, Palacios
      - Quispe tiene ademas un caso de la Dra. Ríos: lo ven los dos.
    Los usuarios lsalazar y crios se crean desde "Usuarios" (o con el script que se uso en desarrollo);
    si no existen, este script no hace nada.

    Todos los casos quedan en estado "Registrado". Se registran con SP_INSERT_CASE como el usuario admin.
    Se puede volver a ejecutar: no duplica (un caso por paciente y medico).
    Para borrarlos:
        DELETE h FROM dbo.CASE_STATUS_HISTORY h JOIN dbo.PATHOLOGY_CASE c ON c.cod_case = h.cod_case WHERE c.user_created = 'seed_demo';
        DELETE FROM dbo.PATHOLOGY_CASE WHERE user_created = 'seed_demo';

    Ejecutar despues de SP_CASES.sql y pacientes_demo.sql.
*/
USE LUNG_XAI;
GO
SET NOCOUNT ON;

DECLARE @admin INT = (SELECT cod_user FROM dbo.UNIQUE_USER WHERE username = 'admin');

DECLARE @demo TABLE (id INT IDENTITY, doc VARCHAR(20), physician VARCHAR(50), specimen VARCHAR(3), site NVARCHAR(100),
                     collected DATE, indication NVARCHAR(500), priority VARCHAR(3));
INSERT @demo (doc, physician, specimen, site, collected, indication, priority) VALUES
    ('40218753', 'lsalazar', 'BTB', N'Lóbulo superior derecho', '2026-12-09', N'Masa de 3,2 cm en LSD con adenopatías mediastinales. Fumador activo.', 'URG'),
    ('08127654', 'lsalazar', 'BPT', N'Lóbulo inferior izquierdo', '2026-12-08', N'Nódulo espiculado de 2 cm. Exposición laboral a sílice.', 'NOR'),
    ('22547819', 'lsalazar', 'EBU', N'Ganglio subcarinal (estación 7)', '2026-12-10', N'Adenopatía subcarinal en estudio.', 'NOR'),
    ('05874213', 'lsalazar', 'BPL', N'Pleura parietal derecha', '2026-12-11', N'Derrame pleural recidivante. Exposición a asbesto.', 'URG'),
    ('10563482', 'crios',    'BTB', N'Lóbulo superior derecho', '2026-12-07', N'Nódulo en LSD en crecimiento respecto a TC previa.', 'NOR'),
    ('29845137', 'crios',    'BPT', N'Lóbulo medio', '2026-12-10', N'Hemoptisis y lesión cavitada.', 'URG'),
    ('07215846', 'crios',    'PQX', N'Lobectomía superior izquierda', '2026-12-05', N'Pieza de lobectomía por lesión sospechosa. EPOC.', 'NOR'),
    ('18245673', 'crios',    'BTB', N'Bronquio principal izquierdo', '2026-12-11', N'Lesión endobronquial vista en broncoscopía.', 'NOR'),
    ('40218753', 'crios',    'EBU', N'Ganglio paratraqueal derecho (4R)', '2026-12-11', N'Estadificación ganglionar para evaluar tratamiento oncológico.', 'NOR');

DECLARE @i INT = 1, @n INT = (SELECT COUNT(*) FROM @demo), @created INT = 0;
DECLARE @r TABLE (result INT);
DECLARE @code INT;
DECLARE @patient INT, @physician INT, @specimen VARCHAR(3), @site NVARCHAR(100), @collected DATE,
        @indication NVARCHAR(500), @priority VARCHAR(3);

WHILE @i <= @n
BEGIN
    SELECT @patient = p.cod_patient, @physician = u.cod_user, @specimen = d.specimen, @site = d.site,
           @collected = d.collected, @indication = d.indication, @priority = d.priority
    FROM @demo d
    LEFT JOIN dbo.PATIENT p ON p.cod_document_type = 'DNI' AND p.document_number = d.doc
    LEFT JOIN dbo.UNIQUE_USER u ON u.username = d.physician
    WHERE d.id = @i;

    IF @patient IS NOT NULL AND @physician IS NOT NULL AND @admin IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.PATHOLOGY_CASE WHERE cod_patient = @patient AND cod_requesting_user = @physician)
    BEGIN
        DELETE @r;
        INSERT @r EXEC dbo.SP_INSERT_CASE @patient, @physician, NULL, NULL, @specimen, @site, @collected,
                                          @indication, @priority, @admin, 'seed_demo';
        SET @code = (SELECT result FROM @r);
        IF @code > 0 SET @created += 1;
        ELSE PRINT CONCAT('No se creo el caso ', @i, ': codigo ', @code);
    END

    SELECT @patient = NULL, @physician = NULL, @i += 1;
END

SELECT @created AS casos_creados;
SELECT u.username AS medico, COUNT(DISTINCT vp.cod_patient) AS pacientes_que_ve, COUNT(DISTINCT vc.cod_case) AS casos_que_ve
FROM dbo.UNIQUE_USER u
OUTER APPLY dbo.FN_VISIBLE_PATIENTS(u.cod_user) vp
OUTER APPLY dbo.FN_VISIBLE_CASES(u.cod_user) vc
WHERE u.username IN ('lsalazar', 'crios')
GROUP BY u.username;
GO
