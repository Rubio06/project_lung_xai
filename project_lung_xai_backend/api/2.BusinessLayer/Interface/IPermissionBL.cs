using _3.DataLayer.Entities;

namespace _2.BusinessLayer.Interface
{
    public interface IPermissionBL
    {
        Task<PermissionMatrixEntities> GetMatrixAsync();

        /// <summary>
        /// Reemplaza las pantallas de un rol aplicando las reglas de seguridad.
        /// Devuelve false si no habia cambios. Lanza BusinessException si algo no es valido.
        /// </summary>
        Task<bool> SetRoleRoutesAsync(int cod_role, IReadOnlyCollection<int> routes);

        /// <summary>¿El rol tiene asignada esta pantalla? (para proteger endpoints por pantalla)</summary>
        Task<bool> RoleHasRouteAsync(int cod_role, string route_path);

        /// <summary>Crea un rol activo y sin pantallas. Devuelve el cod_role.</summary>
        Task<int> CreateRoleAsync(string name, string? description, bool mfaRequired);
        Task UpdateRoleAsync(int cod_role, string name, string? description, bool mfaRequired);
        /// <summary>Activa o desactiva un rol (no se borran roles).</summary>
        Task ChangeRoleStateAsync(int cod_role, bool active);
    }
}
