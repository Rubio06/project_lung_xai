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

        public AuthController(IAuthBL uniqueUserBL, IEmailService emailService, IConfiguration configuration, JwtBL jwtBL,
                              IAuditService audit)
        {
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
                return NotFound(
                    new ApiResponse<object>(2, "No se encontro ningun usuario asociado a este correo electronico"));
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

                return Ok(new ApiResponse<object>(
                    1,
                    "Correo de recuperacion enviado exitosamente. Revisa tu bandeja de entrada."));
            }
            catch (Exception ex)
            {
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.RecuperacionSolicitada, false,
                    "UNIQUE_USER", user.cod_user.ToString(), "No se pudo enviar el correo de recuperación",
                    actorId: user.cod_user, actorUsername: user.username);
                return StatusCode(500, new ApiResponse<object>(
                    0,
                    $"Error al enviar el correo: {ex.Message}"));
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

            var principal = _jwtBL.ValidatePasswordResetToken(request.token);
            if (principal == null)
            {
                return BadRequest(
                    new ApiResponse<object>(2, "El enlace de recuperacion es invalido o ha expirado. Por favor, solicita uno nuevo."));
            }

            var codUserClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(codUserClaim) || !int.TryParse(codUserClaim, out int codUser))
            {
                return BadRequest(
                    new ApiResponse<object>(2, "Token de usuario invalido"));
            }

            var success = await _uniqueUserBL.ResetPasswordAsync(codUser, request.newPassword);
            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.PasswordRestablecida, success,
                "UNIQUE_USER", codUser.ToString(), success ? "Contraseña cambiada con el enlace" : "No se pudo actualizar",
                actorId: codUser);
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