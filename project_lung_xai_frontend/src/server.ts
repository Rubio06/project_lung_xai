import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse,
} from '@angular/ssr/node';
import express from 'express';
import { randomBytes } from 'node:crypto';
import { join } from 'node:path';
import { environment } from './environments/environment';

const browserDistFolder = join(import.meta.dirname, '../browser');

const app = express();
const angularApp = new AngularNodeAppEngine();

// No anunciar que el servidor es Express
app.disable('x-powered-by');

/** Origen de la API (la unica direccion externa a la que la app puede hacer peticiones) */
const apiOrigin = new URL(environment.baseUrl).origin;

/**
 * Politica de seguridad de contenido (CSP). Frena los ataques XSS: solo se ejecutan los scripts
 * del propio build y los dos scripts en linea que genera Angular (llevan el nonce de la peticion).
 * Un script inyectado por un atacante no tiene el nonce y el navegador no lo ejecuta.
 * Los estilos en linea se permiten: Angular y SweetAlert los insertan al vuelo.
 */
function contentSecurityPolicy(nonce: string): string {
  return [
    "default-src 'self'",
    `script-src 'self' 'nonce-${nonce}'`,
    "style-src 'self' 'unsafe-inline'",
    // Las fotos del carrusel del login vienen de Unsplash
    "img-src 'self' data: blob: https://images.unsplash.com",
    "font-src 'self' data:",
    `connect-src 'self' ${apiOrigin}`,
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    "frame-ancestors 'none'",
  ].join('; ');
}

/** Pone el nonce SOLO a los scripts en linea conocidos de Angular (reproduccion de eventos de la hidratacion). */
function addNonceToAngularScripts(html: string, nonce: string): string {
  return html
    .replace('<script type="text/javascript" id="ng-event-dispatch-contract">',
      `<script type="text/javascript" id="ng-event-dispatch-contract" nonce="${nonce}">`)
    .replace(/<script>(window\.__jsaction_bootstrap\()/g, `<script nonce="${nonce}">$1`);
}

/** Cabeceras de seguridad en todas las respuestas (archivos y paginas) */
app.use((_req, res, next) => {
  res.setHeader('X-Content-Type-Options', 'nosniff');
  res.setHeader('X-Frame-Options', 'DENY');
  res.setHeader('Referrer-Policy', 'strict-origin-when-cross-origin');
  res.setHeader('Permissions-Policy', 'camera=(), microphone=(), geolocation=(), payment=(), usb=()');
  res.setHeader('Cross-Origin-Opener-Policy', 'same-origin');
  next();
});

/**
 * Example Express Rest API endpoints can be defined here.
 * Uncomment and define endpoints as necessary.
 *
 * Example:
 * ```ts
 * app.get('/api/{*splat}', (req, res) => {
 *   // Handle API request
 * });
 * ```
 */

/**
 * Serve static files from /browser
 */
app.use(
  express.static(browserDistFolder, {
    maxAge: '1y',
    index: false,
    redirect: false,
  }),
);

/**
 * Handle all other requests by rendering the Angular application.
 */
app.use((req, res, next) => {
  angularApp
    .handle(req)
    .then(async (response) => {
      if (!response) return next();

      // Paginas HTML: nonce nuevo en cada peticion + CSP
      if (response.headers.get('content-type')?.includes('text/html')) {
        const nonce = randomBytes(16).toString('base64');
        const html = addNonceToAngularScripts(await response.text(), nonce);
        const headers = new Headers(response.headers);
        headers.delete('content-length');
        headers.set('Content-Security-Policy', contentSecurityPolicy(nonce));
        headers.set('Cache-Control', 'no-store'); // el nonce no debe reutilizarse desde una cache
        response = new Response(html, { status: response.status, statusText: response.statusText, headers });
      }
      return writeResponseToNodeResponse(response, res);
    })
    .catch(next);
});

/**
 * Start the server if this module is the main entry point, or it is ran via PM2.
 * The server listens on the port defined by the `PORT` environment variable, or defaults to 4000.
 */
if (isMainModule(import.meta.url) || process.env['pm_id']) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }

    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

/**
 * Request handler used by the Angular CLI (for dev-server and during build) or Firebase Cloud Functions.
 */
export const reqHandler = createNodeRequestHandler(app);
