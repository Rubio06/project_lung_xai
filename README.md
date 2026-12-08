# Project Lung XAI

Aplicación para el apoyo al diagnóstico de cáncer de pulmón.

| Parte | Tecnología | Carpeta | Puerto |
|---|---|---|---|
| Backend (API) | .NET 8 | `project_lung_xai_backend/api` | `8080` |
| Frontend | Angular 21 (SSR) | `project_lung_xai_frontend` | `4200` |
| Base de datos | SQL Server (externo, no va en Docker) | `project_lung_xai_backend/api/database` | `1433` |

Backend y frontend se ejecutan en **dos contenedores Docker separados**.

---

## 1. Requisitos

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (incluye Docker Compose).
- Un **SQL Server** accesible desde la máquina, con la base de datos `LUNG_XAI`.

No hace falta instalar .NET, Node.js ni Angular: Docker trae sus propias versiones.

---

## 2. Base de datos

La base de datos **no** está dentro de Docker. Debe existir un SQL Server con la base `LUNG_XAI`.

Los scripts están en `project_lung_xai_backend/api/database/`:

- `procedures/`: procedimientos almacenados (por ejemplo `SP_GET_ROUTES.sql`).
- `seed/`: datos iniciales y correcciones.

> El contenedor del backend se conecta al SQL Server por red, así que el servidor debe aceptar
> conexiones TCP (puerto 1433) y en la cadena de conexión se usa su IP, **no** `localhost`.

---

## 3. Configurar las claves del backend (`.env`)

Las claves **no** están en el repositorio. Hay que crear el archivo `.env` a partir de la plantilla:

```bash
cd project_lung_xai_backend/api
cp .env.example .env        # en PowerShell: Copy-Item .env.example .env
```

Luego edita `.env` con los valores reales:

| Variable | Descripción |
|---|---|
| `CONNECTIONSTRINGS__SQLSTRING` | Cadena de conexión a SQL Server (`Server=<ip>;Database=LUNG_XAI;User Id=...;Password=...;TrustServerCertificate=True;`) |
| `JWT__KEY` | Clave para firmar los tokens JWT (mínimo 32 caracteres) |
| `SMTPSETTINGS__PASSWORD` | Contraseña de aplicación de Gmail para el envío de correos |

> ⚠️ Nunca subas el archivo `.env` a git (ya está en `.gitignore`).

El frontend **no** necesita `.env`: no maneja claves secretas.

---

## 4. Levantar el proyecto

Levanta **primero el backend** y después el frontend.

### Backend

```bash
cd project_lung_xai_backend/api
docker compose up -d --build
```

### Frontend

```bash
cd project_lung_xai_frontend
docker compose up -d --build
```

### Abrir la aplicación

- Frontend: <http://localhost:4200>
- API: <http://localhost:8080>

---

## 5. Comandos útiles

Ejecutar dentro de la carpeta de cada parte (`project_lung_xai_backend/api` o `project_lung_xai_frontend`):

| Acción | Comando |
|---|---|
| Levantar (recompilando) | `docker compose up -d --build` |
| Detener y eliminar el contenedor | `docker compose down` |
| Ver logs | `docker compose logs -f` |
| Ver contenedores en ejecución | `docker ps` |

Después de cambiar código hay que volver a ejecutar `docker compose up -d --build` para que el cambio
se vea en el contenedor.

---

## 6. Desarrollo local (sin Docker)

Para programar día a día es más cómodo sin Docker (recarga automática):

```bash
# Frontend (requiere Node.js 22 y npm)
cd project_lung_xai_frontend
npm ci
npm start                 # http://localhost:4200

# Backend: abrir project_lung_xai_backend/api/project_lung_xai_backend.sln en Visual Studio
# (lee el mismo archivo .env)
```

---

## 7. Solución de problemas

| Problema | Causa probable / solución |
|---|---|
| `Bind for 0.0.0.0:8080 failed` o `:4200 failed` | El puerto está ocupado (por ejemplo, `ng serve` o Visual Studio en marcha). Detén ese proceso. |
| `The container name "/lungxai-backend" is already in use` | Queda un contenedor anterior: `docker rm -f lungxai-backend` (o `lungxai-frontend`). |
| El login muestra *"No se pudo conectar con el servidor backend"* | El backend no está levantado. Revisa `docker ps` y `docker compose logs -f` del backend. |
| Error de CORS en el navegador | El backend solo acepta peticiones desde `http://localhost:4200` (`Program.cs`). |
| El backend no conecta con la base de datos | Revisa la IP, el usuario y la contraseña en `.env`, y que SQL Server acepte conexiones remotas por el puerto 1433. |

---

## 8. Despliegue en un servidor

Si se despliega fuera de `localhost`, hay que ajustar:

1. `baseUrl` en `project_lung_xai_frontend/src/environments/environment.ts` (URL pública de la API).
2. El origen permitido en el CORS del backend (`1.PresentationLayer/Program.cs`).
3. `FrontendUrl` en `1.PresentationLayer/appsettings.json` (se usa en los enlaces de los correos).
4. `NG_ALLOWED_HOSTS` en `project_lung_xai_frontend/docker-compose.yml`: agrega el dominio del servidor
   (por ejemplo `localhost,midominio.com`). Angular rechaza los hosts que no estén en la lista.
