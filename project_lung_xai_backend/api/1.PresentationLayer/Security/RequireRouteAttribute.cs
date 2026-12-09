using _2.BusinessLayer.Interface;
using _4.Common.Constants;
using _4.Common.Wrappers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace _1.PresentationLayer.Security
{
    /// <summary>
    /// Protege un controlador o accion segun las pantallas asignadas al rol (ROLE_ROUTE),
    /// las mismas que se configuran en "Roles y permisos".
    /// Uso: [RequireRoute("patients")] en el controlador de pacientes.
    /// Asi, quitar una pantalla a un rol tambien le cierra la API, no solo el menu.
    /// </summary>
    public class RequireRouteAttribute : TypeFilterAttribute
    {
        public RequireRouteAttribute(string routePath) : base(typeof(RequireRouteFilter))
        {
            Arguments = new object[] { routePath };
        }
    }

    public class RequireRouteFilter : IAsyncAuthorizationFilter
    {
        private readonly string _routePath;
        private readonly IPermissionBL _permissionBL;
        private readonly IAuditService _audit;

        public RequireRouteFilter(string routePath, IPermissionBL permissionBL, IAuditService audit)
        {
            _routePath = routePath;
            _permissionBL = permissionBL;
            _audit = audit;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;
            if (user.Identity?.IsAuthenticated != true)
                return; // la autenticacion ya responde 401

            if (int.TryParse(user.FindFirstValue(ClaimTypes.Role), out var codRole) &&
                await _permissionBL.RoleHasRouteAsync(codRole, _routePath))
                return;

            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.AccesoDenegado, false,
                detail: $"Sin permiso para la pantalla '{_routePath}': {context.HttpContext.Request.Method} {context.HttpContext.Request.Path}");

            context.Result = new ObjectResult(new ApiResponse<object>(2, "No tienes permiso para acceder a esta sección."))
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }
    }
}
