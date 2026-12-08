# Backend Lung XAI — Cómo levantarlo

API en **ASP.NET Core 8** organizada en capas:

| Proyecto | Rol |
|---|---|
| `1.PresentationLayer` | API (controladores, `Program.cs`, configuración) — proyecto de arranque |
| `2.BusinessLayer` | Lógica de negocio |
| `3.DataLayer` | Acceso a datos (SQL Server) |
| `4.Common` | Utilidades compartidas (wrappers, excepciones, constantes) |

La API escucha en el puerto **8080** y acepta peticiones (CORS) solo desde `http://localhost:4200` (frontend).

---

## 1. Requisitos

- **Docker Desktop** (opción recomendada), o bien el **SDK de .NET 8** para ejecutarla sin Docker.
- Una instancia de **SQL Server** accesible, con la base de datos `LUNG_XAI`.
- Una cuenta de Gmail con **contraseña de aplicación** (para el envío de correos).

## 2. Preparar la base de datos

En la carpeta `database/` están los scripts SQL. Ejecútalos sobre la base `LUNG_XAI`:

1. `database/procedures/SP_GET_ROUTES.sql`
2. `database/seed/add_icon_name_routes.sql`
3. `database/seed/fix_routes_sin_raiz_system.sql`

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
```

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
- Swagger: <http://localhost:8080/swagger> (disponible porque el compose usa `ASPNETCORE_ENVIRONMENT=Development`)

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
`policy.WithOrigins(...)` en `1.PresentationLayer/Program.cs` y `FrontendUrl` en `appsettings.json`.

## 7. Problemas frecuentes

| Síntoma | Causa / solución |
|---|---|
| `docker compose` falla en el paso `dotnet publish` | Error de compilación de C#. Lee el mensaje `error CSxxxx` en la salida. Docker compila desde una copia limpia (sin `bin/` ni `obj/`), así que puede fallar aunque en Visual Studio parezca compilar. Prueba con `dotnet build` en limpio. |
| `env file .env not found` | Falta el archivo `.env`; créalo a partir de `.env.example` (paso 3). |
| La API arranca pero no conecta a la base de datos | Revisa la cadena de conexión; en Docker usa `host.docker.internal` en lugar de `localhost`. |
| `port is already allocated` en el 8080 | Otro proceso usa el puerto. Detenlo o cambia el mapeo en `docker-compose.yml` (por ejemplo `"8081:8080"`) y la `baseUrl` del frontend. |
| El frontend muestra errores de CORS | El frontend debe servirse en `http://localhost:4200`. |
| Falla el login o la generación del token | `JWT__KEY` está vacío o tiene menos de 32 caracteres. |
