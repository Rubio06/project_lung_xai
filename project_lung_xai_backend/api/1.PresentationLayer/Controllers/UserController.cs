using _1.PresentationLayer.DTOs;
using _1.PresentationLayer.Filters;
using _2.BusinessLayer.Interface;
using _4.Common.Constants;
using _4.Common.Wappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace _1.PresentationLayer.Controllers
{
    /// <summary>
    /// Administracion de usuarios. Solo para administradores activos
    /// (ver Security/ActiveAdminRequirement.cs). Los usuarios no se eliminan: se desactivan.
    /// </summary>
    [Route("system/users")]
    [ApiController]
    [Authorize(Policy = Policies.AdministradorActivo)]
    [TypeFilter(typeof(BusinessExceptionFilter))]
    public class UserController : ControllerBase
    {
        private readonly IUserBL _userBL;

        public UserController(IUserBL userBL)
        {
            _userBL = userBL;
        }

        /// <summary>cod_user del administrador que hace la peticion (sale del token firmado).</summary>
        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _userBL.GetAllAsync();
            return Ok(new ApiResponse<object>(1, "Usuarios obtenidos", users));
        }

        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles()
        {
            var roles = await _userBL.GetRolesAsync();
            return Ok(new ApiResponse<object>(1, "Roles obtenidos", roles));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateUserDto request)
        {
            var codUser = await _userBL.CreateAsync(
                request.username, request.name, request.first_name,
                request.email, request.password, request.cod_role);

            return StatusCode(StatusCodes.Status201Created,
                new ApiResponse<object>(1, "Usuario creado correctamente.", new { cod_user = codUser }));
        }

        [HttpPut("{cod_user:int}")]
        public async Task<IActionResult> Update(int cod_user, [FromBody] UpdateUserDto request)
        {
            await _userBL.UpdateAsync(
                cod_user, request.name, request.first_name,
                request.email, request.cod_role, CurrentUserId);

            return Ok(new ApiResponse<object>(1, "Usuario actualizado correctamente."));
        }

        [HttpPatch("{cod_user:int}/state")]
        public async Task<IActionResult> ChangeState(int cod_user, [FromBody] UpdateUserStateDto request)
        {
            var active = request.active!.Value;
            await _userBL.ChangeStateAsync(cod_user, active, CurrentUserId);

            return Ok(new ApiResponse<object>(1,
                active ? "Usuario activado correctamente." : "Usuario desactivado correctamente."));
        }

        [HttpPost("{cod_user:int}/send-reset")]
        public async Task<IActionResult> SendPasswordReset(int cod_user)
        {
            await _userBL.SendPasswordResetAsync(cod_user);
            return Ok(new ApiResponse<object>(1, "Se envió al usuario un enlace para establecer su contraseña."));
        }

        /// <summary>Cierra todas las sesiones abiertas del usuario (por ejemplo, ante un acceso sospechoso).</summary>
        [HttpPost("{cod_user:int}/revoke-sessions")]
        public async Task<IActionResult> RevokeSessions(int cod_user)
        {
            await _userBL.RevokeSessionsAsync(cod_user, CurrentUserId);
            return Ok(new ApiResponse<object>(1, "Se cerraron todas las sesiones del usuario."));
        }

        /// <summary>Quita el bloqueo por intentos fallidos.</summary>
        [HttpPost("{cod_user:int}/unlock")]
        public async Task<IActionResult> Unlock(int cod_user)
        {
            await _userBL.UnlockAsync(cod_user);
            return Ok(new ApiResponse<object>(1, "Usuario desbloqueado. Ya puede iniciar sesión."));
        }

        /// <summary>Restablece la verificacion en dos pasos (perdio el celular).</summary>
        [HttpPost("{cod_user:int}/reset-mfa")]
        public async Task<IActionResult> ResetMfa(int cod_user)
        {
            await _userBL.ResetMfaAsync(cod_user, CurrentUserId);
            return Ok(new ApiResponse<object>(1, "Verificación en dos pasos restablecida. Se cerraron sus sesiones."));
        }
    }
}
