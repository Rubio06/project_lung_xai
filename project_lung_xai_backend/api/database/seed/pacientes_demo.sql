/*
    Pacientes de DEMOSTRACION para desarrollo y pruebas (datos ficticios).
    NO ejecutar en produccion.

    - 24 pacientes de 38 a 86 años (rango tipico del cancer de pulmon), de varios departamentos.
    - Mezcla de DNI, carne de extranjeria y pasaporte; con y sin historia clinica, apellido materno,
      ubigeo, telefono o correo, para probar el formulario y la busqueda.
    - 2 pacientes inactivos (para probar el filtro de estado).
    - Correos en el dominio reservado example.com (no llegan a nadie).

    Se puede volver a ejecutar: solo inserta los documentos que no existen.
    Para borrarlos: DELETE FROM dbo.PATIENT WHERE user_created = 'seed_demo';
    Ejecutar despues de SP_PATIENTS.sql y ubigeo_peru.sql.
*/
USE LUNG_XAI;
GO
SET NOCOUNT ON;

INSERT INTO dbo.PATIENT (cod_document_type, document_number, clinical_record, names, paternal_last_name, maternal_last_name,
                         birth_date, sex, phone, email, cod_district, address, cod_smoking_status, treating_physician,
                         notes, state, user_created)
SELECT v.doc_type, v.doc_number, v.hc, v.names, v.paternal, v.maternal, v.birth, v.sex, v.phone, v.email,
       v.district, v.address, v.smoking, v.physician, v.notes, v.state, 'seed_demo'
FROM (VALUES
    ('DNI', '40218753', 'HC-000101', N'Juan Carlos',  N'Quispe',    N'Mamani',    '1958-03-14', 'M', '987 654 321', 'jquispe@example.com',  '150132', N'Av. Próceres de la Independencia 1450', 'ACT', N'Dr. Luis Salazar (Neumología)',   N'Tos persistente de 3 meses y baja de peso. Fumador de 30 paquetes-año.', 'ACT'),
    ('DNI', '10563482', 'HC-000102', N'María Elena',  N'Pérez',     N'Gómez',     '1962-07-22', 'F', '956 112 340', NULL,                    '150122', N'Calle Schell 345, dpto. 502',          'EXF', N'Dra. Carmen Ríos (Oncología)',    N'Exfumadora desde 2010. Nódulo pulmonar en lóbulo superior derecho.', 'ACT'),
    ('DNI', '06784120', 'HC-000103', N'Rosa',         N'Huamán',    N'Condori',   '1949-11-02', 'F', NULL,          NULL,                    '080101', N'Jr. Tupac Amaru 210',                   'NUN', N'Dr. Miguel Paredes (Neumología)', N'Exposición a humo de leña por más de 20 años.', 'ACT'),
    ('DNI', '29845137', NULL,        N'Pedro Pablo',  N'Flores',    N'Vargas',    '1955-01-30', 'M', '974 201 558', 'ppflores@example.com', '040101', N'Av. Ejército 820',                      'ACT', N'Dra. Carmen Ríos (Oncología)',    N'Hemoptisis ocasional. Referido para biopsia.', 'ACT'),
    ('DNI', '17432986', 'HC-000105', N'Ana Lucía',    N'Torres',    N'Ramírez',   '1971-09-18', 'F', '965 330 127', 'atorres@example.com',  '130101', N'Calle San Martín 455',                  'NUN', N'Dr. Jorge Medina (Cirugía de tórax)', NULL, 'ACT'),
    ('DNI', '08127654', 'HC-000106', N'Luis Alberto', N'Rojas',     N'Castillo',  '1944-05-09', 'M', '941 778 002', NULL,                    '150131', N'Av. Javier Prado Oeste 1120',           'EXF', N'Dr. Luis Salazar (Neumología)',   N'Trabajó 25 años en minería (exposición a sílice).', 'ACT'),
    ('DNI', '41296378', NULL,        N'Carmen Rosa',  N'Mendoza',   N'Chávez',    '1966-12-01', 'F', '987 003 211', NULL,                    '200101', N'Mz. B Lt. 12 Urb. Santa Isabel',        'NUN', NULL,                               NULL, 'ACT'),
    ('DNI', '25678143', 'HC-000108', N'José Antonio', N'Gutiérrez', N'Salazar',   '1952-08-27', 'M', '952 448 919', 'jgutierrez@example.com','150140', N'Av. Caminos del Inca 2340',            'ACT', N'Dr. Jorge Medina (Cirugía de tórax)', N'Masa hiliar izquierda en tomografía.', 'ACT'),
    ('DNI', '19346582', 'HC-000109', N'Gloria',       N'Ccahuana',  NULL,         '1957-04-15', 'F', NULL,          NULL,                    '210101', N'Jr. Lima 118',                          'NUN', N'Dra. Patricia Núñez (Medicina interna)', NULL, 'ACT'),
    ('DNI', '32789145', 'HC-000110', N'Miguel Ángel', N'Sánchez',   N'Díaz',      '1960-02-11', 'M', '963 587 114', NULL,                    '060101', N'Av. Atahualpa 640',                     'EXF', N'Dr. Miguel Paredes (Neumología)', N'Antecedente familiar: padre con cáncer de pulmón.', 'ACT'),
    ('DNI', '45871236', NULL,        N'Lucía',        N'Vásquez',   N'Paredes',   '1975-06-03', 'F', '998 321 447', 'lvasquez@example.com', '150103', N'Calle Los Pinos 77, Salamanca',         'ACT', NULL,                               NULL, 'ACT'),
    ('DNI', '07215846', 'HC-000112', N'Víctor Hugo',  N'Ramos',     N'Espinoza',  '1946-10-19', 'M', '944 120 006', NULL,                    '070101', N'Av. Sáenz Peña 910',                    'ACT', N'Dra. Carmen Ríos (Oncología)',    N'EPOC diagnosticado en 2015.', 'ACT'),
    ('DNI', '22547819', 'HC-000113', N'Elena',        N'Cárdenas',  N'Lazo',      '1959-03-28', 'F', '957 664 230', NULL,                    '120101', N'Jr. Ancash 332',                        'NUN', N'Dr. Luis Salazar (Neumología)',   NULL, 'ACT'),
    ('DNI', '16784523', 'HC-000114', N'Raúl',         N'Chávez',    N'Aguilar',   '1953-12-24', 'M', NULL,          NULL,                    '160101', N'Calle Próspero 515',                    'EXF', N'Dr. Jorge Medina (Cirugía de tórax)', N'Derrame pleural derecho.', 'ACT'),
    ('DNI', '43218967', NULL,        N'Patricia',     N'Morales',   N'Tello',     '1968-01-07', 'F', '976 540 882', 'pmorales@example.com', '150130', N'Av. San Luis 2785',                     'EXF', N'Dra. Patricia Núñez (Medicina interna)', NULL, 'ACT'),
    ('DNI', '09658741', 'HC-000116', N'Fernando',     N'Alarcón',   N'Ruiz',      '1940-07-30', 'M', '945 006 713', NULL,                    '150135', N'Jr. Los Jazmines 401, Urb. Palao',      'ACT', N'Dr. Miguel Paredes (Neumología)', N'Fumador de 45 paquetes-año. Disnea de esfuerzo.', 'ACT'),
    ('DNI', '28451396', 'HC-000117', N'Teresa',       N'Apaza',     N'Choque',    '1963-09-12', 'F', '951 238 604', NULL,                    '210101', N'Av. El Sol 1020',                       'NUN', NULL,                               NULL, 'ACT'),
    ('DNI', '18245673', 'HC-000118', N'César Augusto',N'Palacios',  N'Benites',   '1956-05-21', 'M', '968 772 150', 'cpalacios@example.com','200101', N'Calle Arequipa 640',                    'EXF', N'Dra. Carmen Ríos (Oncología)',    NULL, 'ACT'),
    ('DNI', '47123658', NULL,        N'Diana',        N'Herrera',   N'Solís',     '1988-11-26', 'F', '990 115 734', 'dherrera@example.com', '150141', N'Av. Angamos Este 1505',                 'NUN', N'Dr. Jorge Medina (Cirugía de tórax)', N'Hallazgo incidental en radiografía preoperatoria.', 'ACT'),
    ('DNI', '05874213', 'HC-000120', N'Julio César',  N'Montes',    N'Villanueva','1945-02-17', 'M', NULL,          NULL,                    '130101', N'Jr. Pizarro 1180',                      'ACT', N'Dr. Luis Salazar (Neumología)',   N'Trabajador de construcción (exposición a asbesto).', 'ACT'),
    ('CE',  '001548763',  'HC-000121', N'Andrés Eduardo', N'Rodríguez', N'Pineda',  '1964-04-08', 'M', '+58 412 5550192', 'arodriguez@example.com', '150132', N'Calle Las Gardenias 230', 'ACT', N'Dra. Patricia Núñez (Medicina interna)', N'Paciente extranjero (Venezuela).', 'ACT'),
    ('PAS', 'AB1234567',  NULL,        N'Sofía',      N'Martínez',  N'López',     '1970-08-19', 'F', '+34 600 555 019', 'smartinez@example.com', NULL,   NULL,                                      'EXF', NULL,                               N'Paciente extranjera de paso; sin domicilio en Perú.', 'ACT'),
    ('DNI', '21458736', 'HC-000123', N'Hilda',        N'Zevallos',  N'Cueva',     '1950-06-14', 'F', '943 887 260', NULL,                    '040101', N'Calle Mercaderes 312',                  'NUN', N'Dr. Miguel Paredes (Neumología)', N'Trasladada a otro hospital.', 'INA'),
    ('DNI', '11385746', 'HC-000124', N'Óscar',        N'Linares',   N'Bravo',     '1938-09-03', 'M', NULL,          NULL,                    '150101', N'Jr. Ucayali 455',                       'EXF', N'Dra. Carmen Ríos (Oncología)',    N'Registro duplicado: se usa la HC-000106.', 'INA')
) AS v (doc_type, doc_number, hc, names, paternal, maternal, birth, sex, phone, email, district, address, smoking, physician, notes, state)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PATIENT p WHERE p.cod_document_type = v.doc_type AND p.document_number = v.doc_number)
  AND NOT EXISTS (SELECT 1 FROM dbo.PATIENT p WHERE v.hc IS NOT NULL AND p.clinical_record = v.hc);

SELECT state, COUNT(*) AS pacientes FROM dbo.PATIENT GROUP BY state;
GO
