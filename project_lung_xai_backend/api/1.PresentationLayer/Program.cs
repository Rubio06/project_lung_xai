using _1.PresentationLayer.Extensions;
using _1.PresentationLayer.Middleware;

// Carga las claves del archivo .env (busca hacia carpetas superiores hasta encontrarlo).
// NoClobber: si la variable ya existe (por ejemplo en Docker), no la sobrescribe.
// Si no hay .env (dentro del contenedor), no hace nada.
DotNetEnv.Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Capas (Extensions/LayersExtensions.cs): aqui se registra cada modulo nuevo
builder.Services
    .AddDataLayer(config)
    .AddBusinessLayer(config);

// API (Extensions/ApiExtensions.cs)
builder.Services
    .AddApiControllers()
    .AddFrontendCors()
    .AddSwaggerWithJwt();

// Seguridad (Extensions/SecurityExtensions.cs)
builder.Services
    .AddJwtAuthentication(config)
    .AddAuthorizationPolicies()
    .AddAuthRateLimiting(config);

var app = builder.Build();

app.UseMiddleware<SecurityHeadersMiddleware>();

app.UseRouting();

app.UseStaticFiles();
app.UseCors(ApiExtensions.FrontendCorsPolicy);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Paso pendiente (contrasena temporal o MFA): solo deja pasar las rutas de ese paso
app.UseMiddleware<PendingStepMiddleware>();

app.MapControllers();

app.Run();
