using _2.BusinessLayer.Interface;
using _4.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace _1.PresentationLayer.Security
{
    /// <summary>
    /// Politica <see cref="Policies.AdministradorActivo"/>.
    /// El token dura unos minutos: si en ese tiempo a un administrador le quitan el rol o lo
    /// desactivan, su token todavia diria "Administrador". Por eso, ademas del claim, se consulta
    /// la base de datos en cada peticion a los endpoints de administracion.
    /// </summary>
    public class ActiveAdminRequirement : IAuthorizationRequirement { }

    public class ActiveAdminHandler : AuthorizationHandler<ActiveAdminRequirement>
    {
        private readonly IAuthBL _authBL;
        private readonly IAuditService _audit;
        private readonly IAuditContext _auditContext;

        public ActiveAdminHandler(IAuthBL authBL, IAuditService audit, IAuditContext auditContext)
        {
            _authBL = authBL;
            _audit = audit;
            _auditContext = auditContext;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ActiveAdminRequirement requirement)
        {
            // Sin sesion valida no se registra nada: eso ya es un 401 normal
            if (context.User.Identity?.IsAuthenticated != true)
                return;

            if (context.User.IsInRole(Roles.Administrador) &&
                int.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var codUser))
            {
                var user = await _authBL.GetByIdAsync(codUser);

                if (user != null &&
                    user.state == UserStates.Activo &&
                    user.cod_role == Roles.AdministradorId)
                {
                    context.Succeed(requirement);
                    return;
                }
            }

            // Usuario con sesion que intenta entrar a una funcion de administracion
            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.AccesoDenegado, false,
                detail: $"Intento de acceso sin permisos de administrador: {_auditContext.Request}");
        }
    }
}
