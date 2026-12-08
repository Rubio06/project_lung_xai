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

        public ActiveAdminHandler(IAuthBL authBL)
        {
            _authBL = authBL;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ActiveAdminRequirement requirement)
        {
            if (!context.User.IsInRole(Roles.Administrador))
                return;

            if (!int.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var codUser))
                return;

            var user = await _authBL.GetByIdAsync(codUser);

            if (user != null &&
                user.state == UserStates.Activo &&
                user.cod_role == Roles.AdministradorId)
            {
                context.Succeed(requirement);
            }
        }
    }
}
