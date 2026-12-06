using _1.PresentationLayer.DTOs;
using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Services;
using _4.Common.Constants;
using _4.Common.Wappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace _1.PresentationLayer.Controllers
{
    [Route("system/home")]
    [ApiController]
    public class HomeController : ControllerBase
    {
        private readonly IHomeBL _homeBL;

        public HomeController(IHomeBL homeBL)
        {
            _homeBL = homeBL;
        }


        [HttpGet("get-routes")]
        public async Task<IActionResult> GetRoutes()
        {
            // El rol sale del token firmado: el usuario no lo puede cambiar
            var roleClaim = User.FindFirstValue(ClaimTypes.Role);

            if (!int.TryParse(roleClaim, out var codRole))
                return Forbid();   // token sin rol valido -> 403

            try
            {
                var routes = await _homeBL.RoutesAsync(codRole);
                return Ok(routes); // <- solo la data, sin wrapper
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // TEMPORAL: solo para probar los roles. Borrar despues.
        //[Authorize(Roles = Roles.Administrador)]
        //[HttpGet("solo-admin")]
        //public IActionResult SoloAdmin() => Ok("Eres administrador");


    }
}
