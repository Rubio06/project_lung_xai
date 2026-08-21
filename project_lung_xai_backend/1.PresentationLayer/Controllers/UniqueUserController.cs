using _1.PresentationLayer.DTOs;
using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Services;
using _4.Common.Wappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace _1.PresentationLayer.Controllers
{
    [Route("system/auth")]
    [ApiController]
    public class UniqueUserController : ControllerBase
    {
        private readonly IUniqueUserBL _uniqueUserBL;

        public UniqueUserController(IUniqueUserBL uniqueUserBL)
        {
            _uniqueUserBL = uniqueUserBL;
        }


        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] UniqueUserDto request)
        {
            if (string.IsNullOrWhiteSpace(request.username) ||
                string.IsNullOrWhiteSpace(request.password))
            {
                return BadRequest(
                    new ApiResponse<object>(false, "El usuario y la contraseña son obligatorios"));
            }

            var user = await _uniqueUserBL.LoginAsync(
                request.username,
                request.password);

            if (user == null)
            {
                return Unauthorized(
                    new ApiResponse<object>(false, "El usuario o contraseña es incorrecta"));
            }

            var token = _uniqueUserBL.GenerateToken(user);

            user.password_hash = string.Empty;

            return Ok(new ApiResponse<object>(
                true,
                "Credenciales Correctas. Ingresando al Sistema.",
                new
                {
                    token,
                    user
                }));
        }

        [Authorize]   // <-- ¿está esto?
        [HttpGet("check-status")]
        public async Task<IActionResult> CheckStatus()
        {
            var cod_user = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var cod_role = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (cod_user == null)
            {
                return Unauthorized(new ApiResponse<object>(false, "Token inválido"));
            }

            var user = await _uniqueUserBL.GetByIdAsync(Convert.ToInt32(cod_user)); // ajusta al nombre real si existe
            if (user == null)
            {
                return Unauthorized(new ApiResponse<object>(false, "Usuario no encontrado"));
            }

            var newToken = _uniqueUserBL.GenerateToken(user);
            user.password_hash = string.Empty;

            return Ok(new ApiResponse<object>(
                true,
                "Sesión válida",
                new
                {
                    token = newToken,
                    cod_role,
                    user
                }));
        }

    }
}
