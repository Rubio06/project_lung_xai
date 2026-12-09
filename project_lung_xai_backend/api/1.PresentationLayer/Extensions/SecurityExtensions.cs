using _1.PresentationLayer.Middleware;
using _1.PresentationLayer.Security;
using _2.BusinessLayer.Interface;
using _4.Common.Constants;
using _4.Common.Wrappers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

namespace _1.PresentationLayer.Extensions
{
    /// <summary>Autenticacion JWT, politicas de autorizacion y limite de peticiones.</summary>
    public static class SecurityExtensions
    {
        public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtKey = configuration["Jwt:Key"]!;
            var jwtIssuer = configuration["Jwt:Issuer"];
            var jwtAudience = configuration["Jwt:Audience"];

            services.AddAuthentication(options =>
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
                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents { OnTokenValidated = ValidateSessionAsync };
            });

            return services;
        }

        /// <summary>
        /// Cada peticion con token se comprueba contra la base de datos. El token deja de valer si:
        ///  - el usuario ya no existe o fue desactivado,
        ///  - un administrador cerro sus sesiones (o cambio la contrasena): session_version distinto,
        ///  - le cambiaron el rol (el token lleva el rol antiguo).
        /// Asi un token robado se puede invalidar al momento, sin esperar a que caduque.
        /// Si el usuario tiene un paso obligatorio pendiente, se marca para <see cref="PendingStepMiddleware"/>.
        /// </summary>
        private static async Task ValidateSessionAsync(TokenValidatedContext context)
        {
            var principal = context.Principal!;
            var services = context.HttpContext.RequestServices;

            string? reason = null;
            if (!int.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var codUser) ||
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
                else if (principal.FindFirst(ClaimTypes.Role)?.Value != user.cod_role.ToString())
                    reason = "El rol del usuario cambió";
                else if (user.must_change_password)
                    context.HttpContext.Items[PendingStepMiddleware.ItemKey] = PendingStepMiddleware.Password;
                else if (user.must_setup_mfa)
                    context.HttpContext.Items[PendingStepMiddleware.ItemKey] = PendingStepMiddleware.Mfa;
            }

            if (reason != null)
            {
                await services.GetRequiredService<IAuditService>().LogAsync(
                    AuditCategories.Acceso, AuditActions.AccesoDenegado, false,
                    detail: $"Sesión rechazada: {reason} · {context.Request.Method} {context.Request.Path}",
                    actorId: codUser > 0 ? codUser : null,
                    actorUsername: principal.FindFirst(ClaimTypes.Name)?.Value);
                context.Fail(reason);
            }
        }

        public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
        {
            // Por defecto TODOS los endpoints exigen token.
            // Los publicos (login, olvide contrasena...) se marcan con [AllowAnonymous].
            services.AddAuthorization(options =>
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();

                // Endpoints de administracion: rol Administrador en el token y confirmado en la base de datos
                options.AddPolicy(Policies.AdministradorActivo, policy => policy
                    .RequireAuthenticatedUser()
                    .AddRequirements(new ActiveAdminRequirement()));
            });
            services.AddScoped<IAuthorizationHandler, ActiveAdminHandler>();

            return services;
        }

        /// <summary>
        /// Limite de peticiones por IP en login y recuperacion de contrasena (contra ataques de fuerza bruta).
        /// Nota: en Docker todas las peticiones llegan con la IP del gateway, asi que el limite es compartido;
        /// detras de un proxy configurar ForwardedHeaders para usar la IP real del cliente.
        /// </summary>
        public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy(RateLimits.Auth, httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = configuration.GetValue("RateLimit:AuthPerMinute", 20),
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

            return services;
        }
    }
}
