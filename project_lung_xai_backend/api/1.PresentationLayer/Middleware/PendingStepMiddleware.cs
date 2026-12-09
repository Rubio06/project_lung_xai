using _4.Common.Wrappers;

namespace _1.PresentationLayer.Middleware
{
    /// <summary>
    /// Pasos obligatorios antes de usar el sistema. La validacion del token
    /// (SecurityExtensions.ValidateSessionAsync) marca la peticion y este middleware solo deja pasar
    /// las rutas de ese paso; el resto responde 403:
    ///  - success 4: contrasena temporal (puesta por un administrador)
    ///  - success 6: su rol exige verificacion en dos pasos y aun no la configuro
    /// </summary>
    public class PendingStepMiddleware
    {
        public const string ItemKey = "pending_step";
        public const string Password = "password";
        public const string Mfa = "mfa";

        private static readonly HashSet<string> PathsAllowedWithTemporaryPassword = new(StringComparer.OrdinalIgnoreCase)
        {
            "/system/auth/check-status",
            "/system/auth/change-password",
            "/system/auth/logout",
        };

        private static readonly HashSet<string> PathsAllowedWithoutMfa = new(StringComparer.OrdinalIgnoreCase)
        {
            "/system/auth/check-status",
            "/system/auth/mfa/setup",
            "/system/auth/mfa/enable",
            "/system/auth/logout",
        };

        private readonly RequestDelegate _next;

        public PendingStepMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? "";
            var step = context.Items[ItemKey] as string;

            if (step == Password && !PathsAllowedWithTemporaryPassword.Contains(path))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(
                    new ApiResponse<object>(4, "Debes cambiar tu contraseña antes de continuar."));
                return;
            }
            if (step == Mfa && !PathsAllowedWithoutMfa.Contains(path))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(
                    new ApiResponse<object>(6, "Debes configurar la verificación en dos pasos antes de continuar."));
                return;
            }
            await _next(context);
        }
    }
}
