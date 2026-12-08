using _1.PresentationLayer.DTOs;
using _1.PresentationLayer.Filters;
using _2.BusinessLayer.Interface;
using _4.Common.Constants;
using _4.Common.Wappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace _1.PresentationLayer.Controllers
{
    /// <summary>
    /// Roles y permisos: que pantallas ve cada rol. Solo administradores activos.
    /// Las reglas (pantallas de administracion protegidas, padres de subpantallas) estan en PermissionBL.
    /// </summary>
    [Route("system/permissions")]
    [ApiController]
    [Authorize(Policy = Policies.AdministradorActivo)]
    [TypeFilter(typeof(BusinessExceptionFilter))]
    public class PermissionController : ControllerBase
    {
        private readonly IPermissionBL _permissionBL;

        public PermissionController(IPermissionBL permissionBL)
        {
            _permissionBL = permissionBL;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            return Ok(new ApiResponse<object>(1, "Permisos obtenidos", await _permissionBL.GetMatrixAsync()));
        }

        [HttpPost("roles")]
        public async Task<IActionResult> CreateRole([FromBody] SaveRoleDto request)
        {
            var codRole = await _permissionBL.CreateRoleAsync(request.name!, request.description, request.mfa_required);
            return Ok(new ApiResponse<object>(1, "Rol creado. Ahora elige sus pantallas.", new { cod_role = codRole }));
        }

        [HttpPut("roles/{cod_role:int}")]
        public async Task<IActionResult> UpdateRole(int cod_role, [FromBody] SaveRoleDto request)
        {
            await _permissionBL.UpdateRoleAsync(cod_role, request.name!, request.description, request.mfa_required);
            return Ok(new ApiResponse<object>(1, "Rol actualizado."));
        }

        [HttpPatch("roles/{cod_role:int}/state")]
        public async Task<IActionResult> ChangeRoleState(int cod_role, [FromBody] UpdateRoleStateDto request)
        {
            var active = request.active!.Value;
            await _permissionBL.ChangeRoleStateAsync(cod_role, active);
            return Ok(new ApiResponse<object>(1, active ? "Rol activado." : "Rol desactivado."));
        }

        /// <summary>Lista COMPLETA de pantallas del rol</summary>
        [HttpPut("roles/{cod_role:int}/routes")]
        public async Task<IActionResult> SetRoleRoutes(int cod_role, [FromBody] SetRoleRoutesDto request)
        {
            var changed = await _permissionBL.SetRoleRoutesAsync(cod_role, request.routes!);
            return Ok(new ApiResponse<object>(1, changed ? "Permisos actualizados." : "No había cambios que guardar."));
        }
    }
}
