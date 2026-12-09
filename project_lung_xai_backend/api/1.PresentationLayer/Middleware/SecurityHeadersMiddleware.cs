namespace _1.PresentationLayer.Middleware
{
    /// <summary>Cabeceras de seguridad en todas las respuestas de la API.</summary>
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly bool _isDevelopment;

        public SecurityHeadersMiddleware(RequestDelegate next, IWebHostEnvironment environment)
        {
            _next = next;
            _isDevelopment = environment.IsDevelopment();
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";      // el navegador no "adivina" el tipo de contenido
            headers["X-Frame-Options"] = "DENY";                 // no se puede incrustar en iframes (clickjacking)
            headers["Referrer-Policy"] = "no-referrer";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            // Las respuestas llevan datos personales y tokens: que no queden en cache
            headers["Cache-Control"] = "no-store";
            // La API solo devuelve JSON: no carga scripts ni nada. Swagger (solo en Development) si los necesita.
            if (!_isDevelopment)
                headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
            await _next(context);
        }
    }
}
