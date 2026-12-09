using _1.PresentationLayer.DTOs;
using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Service;
using _1.PresentationLayer.Filters;
using _2.BusinessLayer.Services;
using _3.DataLayer.Entities;
using _4.Common.Constants;
using _4.Common.Exceptions;
using Microsoft.AspNetCore.RateLimiting;
using _4.Common.Wappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace _1.PresentationLayer.Controllers
{
    [Route("system/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthBL _uniqueUserBL;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly JwtBL _jwtBL;
        private readonly IAuditService _audit;
        private readonly ILogger<AuthController> _logger;

        // Misma respuesta exista o no el correo: asi no se puede averiguar que correos estan registrados
        private const string RecoverGenericMessage =
            "Si el correo está registrado, recibirás un enlace para restablecer tu contraseña. Revisa tu bandeja de entrada y el correo no deseado.";

        public AuthController(IAuthBL uniqueUserBL, IEmailService emailService, IConfiguration configuration, JwtBL jwtBL,
                              IAuditService audit, ILogger<AuthController> logger)
        {
            _logger = logger;
            _uniqueUserBL = uniqueUserBL;
            _emailService = emailService;
            _configuration = configuration;
            _jwtBL = jwtBL;
            _audit = audit;
        }

        [AllowAnonymous]
        [EnableRateLimiting(RateLimits.Auth)]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AuthDto request)
        {
            if (string.IsNullOrWhiteSpace(request.username) ||
                string.IsNullOrWhiteSpace(request.password))
            {
                return BadRequest(
                    new ApiResponse<object>(3, "El usuario y la contrasenia son obligatorios"));
            }

            AuthEntities? user;
            try
            {
                user = await _uniqueUserBL.LoginAsync(
                    request.username,
                    request.password);
            }
            catch (AccountLockedException ex)
            {
                // 423 Locked: la cuenta esta bloqueada temporalmente
                return StatusCode(StatusCodes.Status423Locked, new ApiResponse<object>(2, ex.Message));
            }

            if (user == null)
            {
                return Unauthorized(
                    new ApiResponse<object>(2, "El usuario o contrasenia es incorrecta"));
            }

            // Verificacion en dos pasos: todavia no hay sesion, solo un token de 5 minutos para enviar el codigo
            if (user.mfa_enabled)
            {
                return Ok(new ApiResponse<object>(5, "Ingresa el código de tu app de autenticación.",
                    new { mfaToken = _jwtBL.GenerateMfaToken(user), expiresInMinutes = JwtBL.MfaTokenMinutes }));
            }

            var token = _uniqueUserBL.GenerateToken(user);
            user.password_hash = string.Empty;

            return Ok(new ApiResponse<object>(
                1,
                "Credenciales Correctas. Ingresando al Sistema.",
                new
                {
                    token,
                    user
                }));
        }

        [AllowAnonymous]
        [EnableRateLimiting(RateLimits.Auth)]
        [HttpPost("recover-password")]
        public async Task<IActionResult> RecoverPassword([FromBody] RecoverPasswordDto request)
        {
            if (string.IsNullOrWhiteSpace(request.email))
            {
                return BadRequest(
                    new ApiResponse<object>(3, "El correo electronico es obligatorio"));
            }

            var cleanEmail = request.email.Trim();
            var user = await _uniqueUserBL.LoginAsync(cleanEmail);

            if (user == null)
            {
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.RecuperacionSolicitada, false,
                    detail: "Correo no registrado o usuario inactivo", actorUsername: cleanEmail);
                return Ok(new ApiResponse<object>(1, RecoverGenericMessage));
            }

            var token = _jwtBL.GeneratePasswordResetToken(user, 30);
            var frontendUrl = _configuration["FrontendUrl"] ?? "http://localhost:4200";
            var resetLink = $"{frontendUrl}/auth/reset-password?token={Uri.EscapeDataString(token)}";

            try
            {
                var displayName = !string.IsNullOrWhiteSpace(user.name) ? user.name : user.username;
                var targetEmail = !string.IsNullOrWhiteSpace(user.email) ? user.email : cleanEmail;
                await _emailService.SendPasswordResetEmailAsync(targetEmail, displayName, resetLink);

                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.RecuperacionSolicitada, true,
                    "UNIQUE_USER", user.cod_user.ToString(), "Correo de recuperación enviado",
                    actorId: user.cod_user, actorUsername: user.username);

                return Ok(new ApiResponse<object>(1, RecoverGenericMessage));
            }
            catch (Exception ex)
            {
                // El detalle queda en el log del servidor y en la auditoria, nunca en la respuesta
                _logger.LogError(ex, "No se pudo enviar el correo de recuperacion al usuario {CodUser}", user.cod_user);
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.RecuperacionSolicitada, false,
                    "UNIQUE_USER", user.cod_user.ToString(), "No se pudo enviar el correo de recuperación (ver log del servidor)",
                    actorId: user.cod_user, actorUsername: user.username);
                return Ok(new ApiResponse<object>(1, RecoverGenericMessage));
            }
        }


        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto request)
        {
            if (string.IsNullOrWhiteSpace(request.token) || string.IsNullOrWhiteSpace(request.newPassword))
            {
                return BadRequest(
                    new ApiResponse<object>(3, "El token y la nueva contrasenia son obligatorios"));
            }

            // Misma politica que al crear usuarios: 8+ caracteres, mayuscula, minuscula y numero
            var policyError = PasswordPolicy.GetError(request.newPassword);
            if (policyError != null)
            {
                return BadRequest(new ApiResponse<object>(3, policyError));
            }

            var (linkUser, linkError) = await CheckResetLinkAsync(request.token, audit: true);
            if (linkUser == null)
                return BadRequest(new ApiResponse<object>(2, linkError!));

            var codUser = linkUser.cod_user;
            var success = await _uniqueUserBL.ResetPasswordAsync(codUser, request.newPassword);
            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.PasswordRestablecida, success,
                "UNIQUE_USER", codUser.ToString(), success ? "Contraseña cambiada con el enlace" : "No se pudo actualizar",
                actorId: codUser, actorUsername: linkUser.username);
            if (!success)
            {
                return StatusCode(500,
                    new ApiResponse<object>(0, "No se pudo actualizar la contrasenia. Intentalo nuevamente."));
            }

            return Ok(new ApiResponse<object>(
                1,
                "Tu contrasenia ha sido actualizada con exito. Ya puedes iniciar sesion con tu nueva contrasenia."));
        }

        /// <summary>
        /// La pagina de restablecer lo llama al abrirse: si el enlace ya se uso, expiro o fue anulado,
        /// muestra el aviso en lugar del formulario. No cambia nada.
        /// </summary>
        [AllowAnonymous]
        [EnableRateLimiting(RateLimits.Auth)]
        [HttpPost("reset-password/validate")]
        public async Task<IActionResult> ValidateResetLink([FromBody] ResetPasswordDto request)
        {
            var (linkUser, linkError) = await CheckResetLinkAsync(request.token, audit: false);
            return linkUser == null
                ? BadRequest(new ApiResponse<object>(2, linkError!))
                : Ok(new ApiResponse<object>(1, "Enlace válido."));
        }

        /// <summary>
        /// Comprueba el enlace de recuperacion: firma, caducidad (30 min) y que no se haya usado.
        /// Es de un solo uso porque lleva la version de sesion del momento en que se envio: al cambiar
        /// la contrasena (o si un administrador cierra sus sesiones) la version sube y deja de servir.
        /// </summary>
        private async Task<(AuthEntities? user, string? error)> CheckResetLinkAsync(string? token, bool audit)
        {
            const string expired = "El enlace de recuperación no es válido o ya expiró (dura 30 minutos). Solicita uno nuevo.";
            const string used = "Este enlace ya fue usado o dejó de ser válido. Solicita uno nuevo.";

            var principal = string.IsNullOrWhiteSpace(token) ? null : _jwtBL.ValidatePasswordResetToken(token);
            if (principal == null || !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var codUser))
                return (null, expired);

            var user = await _uniqueUserBL.GetByIdAsync(codUser);
            if (user == null || user.state != UserStates.Activo ||
                principal.FindFirstValue(SessionClaims.Version) != user.session_version.ToString())
            {
                if (audit)
                    await _audit.LogAsync(AuditCategories.Acceso, AuditActions.PasswordRestablecida, false,
                        "UNIQUE_USER", codUser.ToString(), "Enlace ya usado o anulado",
                        actorId: codUser, actorUsername: user?.username);
                return (null, used);
            }
            return (user, null);
        }

        /// <summary>Segundo paso del login con MFA: devuelve la sesion si el codigo es correcto.</summary>
        [AllowAnonymous]
        [EnableRateLimiting(RateLimits.Auth)]
        [TypeFilter(typeof(BusinessExceptionFilter))]
        [HttpPost("mfa/verify")]
        public async Task<IActionResult> VerifyMfa([FromBody] MfaVerifyDto request)
        {
            var step = _jwtBL.ValidateMfaToken(request.mfaToken);
            if (step == null)
                return Unauthorized(new ApiResponse<object>(2, "La verificación expiró. Inicia sesión de nuevo."));

            AuthEntities? user;
            try
            {
                user = await _uniqueUserBL.VerifyMfaAsync(step.Value.codUser, step.Value.sessionVersion, request.code!);
            }
            catch (AccountLockedException ex)
            {
                return StatusCode(StatusCodes.Status423Locked, new ApiResponse<object>(2, ex.Message));
            }

            if (user == null)
                return Unauthorized(new ApiResponse<object>(3, "El código no es correcto."));

            var token = _uniqueUserBL.GenerateToken(user);
            user.password_hash = string.Empty;
            return Ok(new ApiResponse<object>(1, "Credenciales Correctas. Ingresando al Sistema.", new { token, user }));
        }

        /// <summary>Configurar MFA, paso 1: secreto y enlace para el codigo QR.</summary>
        [Authorize]
        [TypeFilter(typeof(BusinessExceptionFilter))]
        [HttpPost("mfa/setup")]
        public async Task<IActionResult> SetupMfa()
        {
            var (secret, uri) = await _uniqueUserBL.BeginMfaSetupAsync(CurrentUserId);
            return Ok(new ApiResponse<object>(1, "Escanea el código con tu app de autenticación.", new { secret, uri }));
        }

        /// <summary>
        /// Configurar MFA, paso 2: confirma con un codigo de la app. Devuelve un token nuevo
        /// (se cierran las demas sesiones) y los codigos de recuperacion, que solo se muestran esta vez.
        /// </summary>
        [Authorize]
        [EnableRateLimiting(RateLimits.Auth)]
        [TypeFilter(typeof(BusinessExceptionFilter))]
        [HttpPost("mfa/enable")]
        public async Task<IActionResult> EnableMfa([FromBody] MfaEnableDto request)
        {
            var (user, recoveryCodes) = await _uniqueUserBL.EnableMfaAsync(CurrentUserId, request.code!);
            var token = _uniqueUserBL.GenerateToken(user);
            user.password_hash = string.Empty;
            return Ok(new ApiResponse<object>(1, "Verificación en dos pasos activada.", new { token, user, recoveryCodes }));
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        /// <summary>
        /// El usuario cambia su contrasena (obligatorio en el primer ingreso, o voluntario).
        /// Devuelve un token nuevo: el anterior deja de valer porque cambia session_version.
        /// </summary>
        [Authorize]
        [EnableRateLimiting(RateLimits.Auth)]
        [TypeFilter(typeof(BusinessExceptionFilter))]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto request)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var codUser))
                return Unauthorized(new ApiResponse<object>(3, "Token invalido"));

            var user = await _uniqueUserBL.ChangePasswordAsync(codUser, request.currentPassword!, request.newPassword!);
            var token = _uniqueUserBL.GenerateToken(user);
            user.password_hash = string.Empty;

            return Ok(new ApiResponse<object>(1, "Contraseña actualizada correctamente.", new { token, user }));
        }

        /// <summary>
        /// Solo registra el cierre de sesion en la auditoria. El token es JWT (sin estado):
        /// quien cierra la sesion de verdad es el frontend al borrarlo.
        /// </summary>
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.Logout, true);
            return Ok(new ApiResponse<object>(1, "Sesion cerrada"));
        }

        [AllowAnonymous]
        [Authorize]
        [HttpGet("check-status")]
        public async Task<IActionResult> CheckStatus()
        {
            var cod_user = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var cod_role = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (cod_user == null)
            {
                return Unauthorized(new ApiResponse<object>(3, "Token invalido"));
            }

            var user = await _uniqueUserBL.GetByIdAsync(Convert.ToInt32(cod_user));
            if (user == null)
            {
                return Unauthorized(new ApiResponse<object>(2, "Usuario no encontrado"));
            }

            // Si el administrador lo desactivo, la sesion abierta deja de ser valida
            if (user.state != UserStates.Activo)
            {
                return Unauthorized(new ApiResponse<object>(2, "Usuario inactivo"));
            }

            var newToken = _uniqueUserBL.GenerateToken(user);
            user.password_hash = string.Empty;

            return Ok(new ApiResponse<object>(
                1,
                "Sesion valida",
                new
                {
                    token = newToken,
                    cod_role,
                    user
                }));
        }
    }
}