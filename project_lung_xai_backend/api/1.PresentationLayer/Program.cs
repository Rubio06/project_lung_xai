using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Service;
using _2.BusinessLayer.Services;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;
using _1.PresentationLayer.Security;
using _4.Common.Constants;
using _4.Common.Wappers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;


// Carga las claves del archivo .env (busca hacia carpetas superiores hasta encontrarlo).
// NoClobber: si la variable ya existe (por ejemplo en Docker), no la sobrescribe.
// Si no hay .env (dentro del contenedor), no hace nada.
DotNetEnv.Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Contrasena temporal: marca que pone OnTokenValidated y rutas que se permiten hasta cambiarla
const string MustChangePasswordKey = "must_change_password";
var PathsAllowedWithTemporaryPassword = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "/system/auth/check-status",
    "/system/auth/change-password",
    "/system/auth/logout",
};

// Add services to the container.
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Los errores de validacion de los DTOs ([Required], [StringLength]...) se devuelven
        // con el mismo formato ApiResponse que el resto de la API.
        options.InvalidModelStateResponseFactory = context =>
        {
            var firstError = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Datos invalidos." : e.ErrorMessage)
                .FirstOrDefault() ?? "Datos invalidos.";

            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new ApiResponse<object>(3, firstError));
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Conexion a base de datos
var sqlString = builder.Configuration.GetConnectionString("sqlString");
builder.Services.AddScoped<IAuthDL>(u => new AuthDL(sqlString!));
builder.Services.AddScoped<IAuthBL, AuthBL>();

builder.Services.AddScoped<IHomeDL>(u => new HomeDL(sqlString!));
builder.Services.AddScoped<IHomeBL, HomeBL>();

// Auditoria: el contexto (usuario, IP) sale del HttpContext de la peticion
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditContext, HttpAuditContext>();
builder.Services.AddScoped<IAuditDL>(u => new AuditDL(sqlString!));
builder.Services.AddScoped<IAuditService, AuditService>();

builder.Services.AddScoped<IUserDL>(u => new UserDL(sqlString!));

// Roles y permisos
builder.Services.AddScoped<IPermissionDL>(u => new PermissionDL(sqlString!));
builder.Services.AddScoped<IPermissionBL, PermissionBL>();
builder.Services.AddScoped<IUserBL, UserBL>();

builder.Services.AddScoped<JwtBL>();
builder.Services.AddScoped<IEmailService, EmailService>();

// Configuracion JWT
var jwtKey = builder.Configuration["Jwt:Key"]!;
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        RoleClaimType = System.Security.Claims.ClaimTypes.Role
    };

    // Cada peticion con token se comprueba contra la base de datos. El token deja de valer si:
    //  - el usuario ya no existe o fue desactivado,
    //  - un administrador cerro sus sesiones (o cambio la contrasena): session_version distinto,
    //  - le cambiaron el rol (el token lleva el rol antiguo).
    // Asi un token robado se puede invalidar al momento, sin esperar a que caduque.
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal!;
            var services = context.HttpContext.RequestServices;

            string? reason = null;
            if (!int.TryParse(principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var codUser) ||
                !int.TryParse(principal.FindFirst(SessionClaims.Version)?.Value, out var tokenVersion))
            {
                reason = "Token sin datos de sesión";
            }
            else
            {
                var user = await services.GetRequiredService<IAuthBL>().GetByIdAsync(codUser);
                if (user == null) reason = "El usuario ya no existe";
                else if (user.state != UserStates.Activo) reason = "Usuario inactivo";
                else if (user.session_version != tokenVersion) reason = "Sesión cerrada por un administrador o por cambio de contraseña";
                else if (principal.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value != user.cod_role.ToString())
                    reason = "El rol del usuario cambió";
                else if (user.must_change_password)
                    context.HttpContext.Items[MustChangePasswordKey] = true; // ver middleware mas abajo
            }

            if (reason != null)
            {
                await services.GetRequiredService<IAuditService>().LogAsync(
                    AuditCategories.Acceso, AuditActions.AccesoDenegado, false,
                    detail: $"Sesión rechazada: {reason} · {context.Request.Method} {context.Request.Path}",
                    actorId: codUser > 0 ? codUser : null,
                    actorUsername: principal.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value);
                context.Fail(reason);
            }
        }
    };
});

// Definir la politica de CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "1.PresentationLayer", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingresa tu token JWT (sin la palabra 'Bearer', solo el token)"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new List<string>()
        }
    });
});

// Por defecto TODOS los endpoints exigen token.
// Los publicos (login, olvide contrasena...) se marcan con [AllowAnonymous].
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    // Endpoints de administracion: rol Administrador en el token y confirmado en la base de datos
    options.AddPolicy(Policies.AdministradorActivo, policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new ActiveAdminRequirement()));
});
builder.Services.AddScoped<IAuthorizationHandler, ActiveAdminHandler>();



// Limite de peticiones por IP en login y recuperacion de contrasena (contra ataques de fuerza bruta).
// Nota: en Docker todas las peticiones llegan con la IP del gateway, asi que el limite es compartido;
// detras de un proxy configurar ForwardedHeaders para usar la IP real del cliente.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimits.Auth, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Configuration.GetValue("RateLimit:AuthPerMinute", 20),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new ApiResponse<object>(2, "Demasiados intentos. Espera un minuto e inténtalo de nuevo."), token);
    };
});

var app = builder.Build();
app.UseRouting();

app.UseStaticFiles();
app.UseCors("AllowFrontend");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Contrasena temporal (puesta por un administrador): hasta cambiarla, la API solo permite
// verificar la sesion, cambiar la contrasena y cerrar sesion. El resto responde 403.
app.Use(async (context, next) =>
{
    if (context.Items.ContainsKey(MustChangePasswordKey) &&
        !PathsAllowedWithTemporaryPassword.Contains(context.Request.Path.Value ?? ""))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(
            new ApiResponse<object>(4, "Debes cambiar tu contraseña antes de continuar."));
        return;
    }
    await next();
});

app.MapControllers();

app.Run();