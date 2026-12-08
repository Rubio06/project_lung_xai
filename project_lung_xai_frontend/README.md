# Project Lung XAI · Frontend

Interfaz web del sistema de apoyo al diagnóstico de cáncer de pulmón.

- **Angular 21** con renderizado en servidor (SSR / Prerender).
- Se comunica con el backend .NET (`project_lung_xai_backend`), que por defecto está en `http://localhost:8080/`.

> Para levantar el proyecto completo (backend + frontend + base de datos) consulta el
> [README principal](../README.md).

---

## Requisitos

| Forma de ejecutar | Necesitas |
|---|---|
| Con Docker | Solo [Docker Desktop](https://www.docker.com/products/docker-desktop/) |
| Sin Docker (desarrollo) | Node.js 22 y npm |

En ambos casos el **backend debe estar en ejecución** en `http://localhost:8080/`.

---

## Ejecutar con Docker

```bash
docker compose up -d --build
```

Abre <http://localhost:4200>.

| Acción | Comando |
|---|---|
| Levantar (recompilando) | `docker compose up -d --build` |
| Detener y eliminar el contenedor | `docker compose down` |
| Ver logs | `docker compose logs -f` |

**Cómo funciona:**

- El `Dockerfile` tiene dos etapas: la primera instala dependencias (`npm ci`) y compila la app;
  la segunda es una imagen ligera con Node 22 que solo ejecuta el servidor ya compilado.
- Dentro del contenedor la app escucha en el puerto `4000`, publicado en tu PC como `4200`
  (el CORS del backend solo permite `http://localhost:4200`).
- La imagen incluye su propia versión de Node y Angular, por lo que funciona igual en cualquier
  máquina con Docker, sin importar qué versión de Angular o Node tenga instalada.

Después de cambiar código hay que volver a ejecutar `docker compose up -d --build`.

---

## Ejecutar sin Docker (desarrollo)

Instala las dependencias (usa las versiones exactas de `package-lock.json`):

```bash
npm ci
```

Inicia el servidor de desarrollo:

```bash
npm start
```

Abre <http://localhost:4200>. La aplicación se recarga automáticamente al guardar cambios.

---

## Scripts disponibles

| Comando | Descripción |
|---|---|
| `npm start` | Servidor de desarrollo en `http://localhost:4200` |
| `npm run build` | Compila para producción en la carpeta `dist/` |
| `npm run watch` | Compila en modo desarrollo y recompila al guardar |
| `npm test` | Ejecuta las pruebas unitarias (Vitest) |
| `npm run serve:ssr:project_lung_xai_frontend` | Ejecuta el servidor SSR ya compilado (`npm run build` antes) |

Para generar nuevos elementos con Angular CLI:

```bash
npx ng generate component nombre-del-componente
npx ng generate --help      # lista de todo lo que se puede generar
```

---

## Configuración (URL del backend)

La URL de la API se define en los archivos de entorno:

| Archivo | Se usa en |
|---|---|
| `src/environments/environment.development.ts` | `npm start` (desarrollo) |
| `src/environments/environment.ts` | `npm run build` y Docker (producción) |

```ts
export const environment = {
    produccion: true,
    baseUrl: 'http://localhost:8080/'
};
```

En el código se importa con el alias `@environments/environment`.

> El frontend **no** usa archivo `.env`: todo lo que contiene es visible desde el navegador,
> así que aquí nunca deben ir claves secretas. Las claves están solo en el backend.

---

## Estructura del proyecto

```text
src/
├── app/
│   ├── core/          # guards, interceptores (token JWT) y servicios globales
│   ├── module/        # módulos funcionales
│   │   ├── auth/          # login, recuperar y restablecer contraseña
│   │   ├── home/          # layout principal (barra de navegación, menú)
│   │   ├── dasboard/      # panel principal
│   │   ├── patient/       # pacientes
│   │   ├── prediction/    # predicción
│   │   ├── historic/      # historial
│   │   ├── report/        # reportes
│   │   ├── stadistic/     # estadísticas
│   │   ├── user/          # usuarios
│   │   └── config/        # configuración
│   └── shared/        # componentes, interfaces y utilidades compartidas
├── environments/      # URL del backend por entorno
├── server.ts          # servidor Express para SSR
└── main.ts            # punto de entrada del navegador
```

---

## Solución de problemas

| Problema | Solución |
|---|---|
| *"No se pudo conectar con el servidor backend"* | El backend no está levantado en `http://localhost:8080/`. |
| Error de CORS en el navegador | Abre la app en `http://localhost:4200` (no en otro puerto ni con la IP). |
| `Bind for 0.0.0.0:4200 failed` | El puerto 4200 está ocupado (por ejemplo, `npm start` en marcha). Detenlo o haz `docker compose down`. |
| Los cambios no aparecen en Docker | Vuelve a ejecutar `docker compose up -d --build`. |
