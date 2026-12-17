# Backend Lung XAI — Cómo levantarlo

API en **ASP.NET Core 8** organizada en capas:

| Proyecto | Rol |
|---|---|
| `1.PresentationLayer` | API (controladores, `Program.cs`, configuración) — proyecto de arranque |
| `2.BusinessLayer` | Lógica de negocio |
| `3.DataLayer` | Acceso a datos (SQL Server) |
| `4.Common` | Utilidades compartidas (wrappers, excepciones, constantes) |

### Dónde va cada cosa

| Carpeta | Contenido |
|---|---|
| `1.PresentationLayer/Controllers`, `DTOs` | Endpoints y objetos de entrada/salida |
| `1.PresentationLayer/Extensions` | Registro de servicios: capas (`LayersExtensions`), API/CORS/Swagger (`ApiExtensions`), JWT/autorización/límites (`SecurityExtensions`) |
| `1.PresentationLayer/Middleware` | Cabeceras de seguridad y bloqueo por paso pendiente (contraseña temporal / MFA) |
| `1.PresentationLayer/Security`, `Filters` | Políticas de autorización y traducción de excepciones a `ApiResponse` (filtro global) |
| `2.BusinessLayer/Interface`, `Services` | Lógica de negocio (`IXBL` / `XBL`) |
| `2.BusinessLayer/Security` | JWT, TOTP (MFA), política de contraseñas, cifrado del secreto MFA |
| `3.DataLayer/Entities`, `Interface`, `Repositories` | Acceso a datos (`IXDL` / `XDL`, heredan de `BaseDL`) |
| `3.DataLayer/Database`, `Procedures` | Fábrica de conexiones y nombres de los stored procedures |
| `database/procedures` | Scripts SQL de los stored procedures |

### Agregar un módulo nuevo (ejemplo: `Patient`)

1. `database/procedures/SP_PATIENT.sql` y sus nombres en `3.DataLayer/Procedures/StoredProcedures.cs`.
2. `3.DataLayer`: `Entities/PatientEntities.cs`, `Interface/IPatientDL.cs`, `Repositories/PatientDL.cs` (`: BaseDL, IPatientDL`).
3. `2.BusinessLayer`: `Interface/IPatientBL.cs`, `Services/PatientBL.cs`.
4. `1.PresentationLayer`: `DTOs/PatientDto.cs`, `Controllers/PatientController.cs` (con `[RequireRoute("...")]` si es una pantalla con permisos).
5. Registrar `IPatientDL` e `IPatientBL` en `1.PresentationLayer/Extensions/LayersExtensions.cs`.
6. Si se audita, sus acciones en `4.Common/Constants/AuditActions.cs`.

La API escucha en el puerto **8080** y acepta peticiones (CORS) solo desde `http://localhost:4200` (frontend).

---

## 1. Requisitos

- **Docker Desktop** (opción recomendada), o bien el **SDK de .NET 8** para ejecutarla sin Docker.
- Una instancia de **SQL Server** accesible, con la base de datos `LUNG_XAI`.
- Una cuenta de Gmail con **contraseña de aplicación** (para el envío de correos).

## 2. Preparar la base de datos

En la carpeta `database/` están los scripts SQL. Ejecútalos sobre la base `LUNG_XAI` **en este orden**
(los últimos amplían procedimientos de los primeros, como `SP_VALIDATE_USER`):

1. `database/procedures/SP_GET_ROUTES.sql`
2. `database/seed/add_icon_name_routes.sql`
3. `database/seed/fix_routes_sin_raiz_system.sql`
4. `database/procedures/SP_USERS_ADMIN.sql` — administración de usuarios
5. `database/procedures/SP_AUDIT.sql` — auditoría (tabla de solo inserción)
6. `database/procedures/SP_SESSIONS.sql` — cierre de sesiones
7. `database/procedures/SP_LOCKOUT.sql` — bloqueo por intentos fallidos y último acceso
8. `database/procedures/SP_PERMISSIONS.sql` — permisos por rol
9. `database/procedures/SP_ROLES_ADMIN.sql` — crear y editar roles
10. `database/procedures/SP_FIRST_LOGIN.sql` — cambio obligatorio de contraseña
11. `database/procedures/SP_MFA.sql` — verificación en dos pasos
12. `database/procedures/SP_PATIENTS.sql` — pacientes y sus catálogos (tipo de documento, tabaquismo, ubigeo)
13. `database/seed/ubigeo_peru.sql` — departamentos, provincias y distritos del INEI (1892 distritos)
14. `database/procedures/SP_CASES.sql` — casos de patología, imágenes, análisis de IA, revisión e informe (después de SP_PATIENTS.sql)
15. `database/procedures/SP_PATIENT_RISK.sql` — permisos por acción en pacientes, factores de riesgo y posibles duplicados
16. `database/seed/menu_modulos_clinicos.sql` — menú por módulos clínicos y pantallas de cada rol
17. *(Opcional, solo desarrollo)* `database/seed/pacientes_demo.sql` — 24 pacientes ficticios de prueba
18. *(Opcional, solo desarrollo)* `database/seed/casos_demo.sql` — 9 casos que vinculan pacientes de prueba con los médicos tratantes `lsalazar` y `crios` (si existen)

> Varios scripts vuelven a crear `SP_VALIDATE_USER`: si ejecutas uno suelto, ejecuta también todos los
> que van después, para que quede la versión completa (la de `SP_MFA.sql`).

Todos se pueden volver a ejecutar sin romper nada (comprueban si las columnas o tablas ya existen).

## 3. Configurar las variables de entorno

Los secretos **no** están en `appsettings.json`: se leen de un archivo `.env` que no se sube a Git.

```bash
cp .env.example .env
```

Completa los valores en `.env`:

```env
CONNECTIONSTRINGS__SQLSTRING=Server=<host>;Database=LUNG_XAI;User Id=<usuario>;Password=<password>;TrustServerCertificate=True;
JWT__KEY=<clave-larga-de-al-menos-32-caracteres>
SMTPSETTINGS__PASSWORD="<contrasena-de-aplicacion-de-gmail>"
MFA__ENCRYPTIONKEY=<clave-base64-de-32-bytes>
```

`MFA__ENCRYPTIONKEY` cifra los secretos de la verificación en dos pasos. Genérala una sola vez con
`python -c "import os,base64;print(base64.b64encode(os.urandom(32)).decode())"`
y **guárdala en un lugar seguro**: si se pierde o cambia, todos los usuarios tendrán que volver a vincular su celular.
Sin ella la API no arranca.

> **Importante (Docker):** dentro del contenedor, `localhost` apunta al propio contenedor, no a tu PC.
> Si SQL Server está instalado en tu máquina, usa `Server=host.docker.internal,1433;...`
> y verifica que SQL Server acepte conexiones TCP/IP con autenticación SQL (usuario y contraseña).

El doble guion bajo (`__`) equivale a `:` en la configuración de .NET; por ejemplo, `JWT__KEY` sobrescribe `Jwt:Key`.

## 4. Levantar con Docker (recomendado)

Desde esta carpeta (`project_lung_xai_backend/api`):

```bash
# Construir la imagen y levantar el contenedor en segundo plano
docker compose up -d --build
```

Comandos útiles:

```bash
docker compose ps                  # ver el estado del contenedor
docker compose logs -f lungxai-api # ver los logs en vivo
docker compose down                # detener y eliminar el contenedor
docker compose build               # solo construir la imagen
```

Cuando esté arriba:

- API: <http://localhost:8080>
- Swagger: desactivado. El compose usa `ASPNETCORE_ENVIRONMENT=Production` (sin Swagger ni errores detallados).
  Para usarlo en tu PC, levanta la API sin Docker (sección 5), que arranca en `Development`.

## 5. Levantar sin Docker (desarrollo local)

Con el SDK de .NET 8 instalado, define las mismas variables del `.env` en tu entorno
(o en `1.PresentationLayer/appsettings.Development.json`, que no se copia a la imagen Docker) y ejecuta:

```bash
dotnet restore
dotnet run --project 1.PresentationLayer/1.PresentationLayer.csproj
```

La consola indicará la URL y el puerto en el que quedó escuchando.

## 6. Conectar con el frontend

El frontend (`project_lung_xai_frontend`) apunta a `http://localhost:8080/` y se sirve en `http://localhost:4200`,
que es el único origen permitido por CORS. Si cambias alguno de esos puertos, actualiza también
`policy.WithOrigins(...)` en `1.PresentationLayer/Extensions/ApiExtensions.cs` y `FrontendUrl` en `appsettings.json`.

## 7. Antes de llevarlo a un servidor real

La aplicación ya protege las cuentas (MFA, bloqueo por intentos, cierre de sesiones, auditoría,
cabeceras de seguridad y CSP). Lo siguiente depende de **dónde** se instale y hay que hacerlo al desplegar:

| # | Qué | Por qué |
|---|-----|---------|
| 1 | **HTTPS obligatorio** (por ejemplo, Nginx o Caddy delante de la API y del frontend, con certificado). Después, cambia `baseUrl` del frontend, `FrontendUrl` y el origen de CORS a `https://...` | Sin HTTPS, contraseñas, códigos MFA y tokens viajan sin cifrar por la red |
| 2 | **Usuario de SQL con permisos mínimos** para la API: solo `EXECUTE` en los procedimientos y `SELECT/INSERT/UPDATE` en sus tablas, sin `db_owner` | Si alguien compromete la API, no se lleva toda la base |
| 3 | Detrás de un proxy, activar `UseForwardedHeaders` con la IP del proxy como confiable | Si no, el límite de intentos por IP ve a todos con la IP del proxy y actúa como límite global |
| 4 | **Respaldos** automáticos de la base `LUNG_XAI` y una copia segura del `.env` (sobre todo `MFA__ENCRYPTIONKEY` y `JWT__KEY`) | Recuperarse de una falla o de un ataque de ransomware |
| 5 | Tener **al menos dos administradores** con MFA | Un administrador no puede restablecer su propio MFA desde la aplicación |
| 6 | Copiar las fotos del carrusel del login (hoy vienen de `images.unsplash.com`) a la carpeta `public` del frontend y quitar ese dominio de la CSP en `src/server.ts` | Así la aplicación no depende de un sitio externo ni le comparte la IP de los usuarios |

**Emergencia — un administrador perdió el celular y sus códigos de recuperación:**
otro administrador lo restablece desde *Usuarios → Verificación en dos pasos*. Si no hay otro, en la base de datos:
`EXEC dbo.SP_MFA_RESET @cod_user = <id>;` (desactiva su MFA y cierra sus sesiones).

## 8. Problemas frecuentes

| Síntoma | Causa / solución |
|---|---|
| `docker compose` falla en el paso `dotnet publish` | Error de compilación de C#. Lee el mensaje `error CSxxxx` en la salida. Docker compila desde una copia limpia (sin `bin/` ni `obj/`), así que puede fallar aunque en Visual Studio parezca compilar. Prueba con `dotnet build` en limpio. |
| `env file .env not found` | Falta el archivo `.env`; créalo a partir de `.env.example` (paso 3). |
| La API arranca pero no conecta a la base de datos | Revisa la cadena de conexión; en Docker usa `host.docker.internal` en lugar de `localhost`. |
| `port is already allocated` en el 8080 | Otro proceso usa el puerto. Detenlo o cambia el mapeo en `docker-compose.yml` (por ejemplo `"8081:8080"`) y la `baseUrl` del frontend. |
| El frontend muestra errores de CORS | El frontend debe servirse en `http://localhost:4200`. |
| Falla el login o la generación del token | `JWT__KEY` está vacío o tiene menos de 32 caracteres. |
