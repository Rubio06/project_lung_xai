using _3.DataLayer.Entities;

namespace _3.DataLayer.Interface
{
    public interface IPermissionDL
    {
        Task<List<PermissionRouteEntities>> ListRoutesAsync();
        Task<List<RoleRouteEntities>> ListRoleRoutesAsync();
        /// <summary>Reemplaza las pantallas del rol. Devuelve cod_role, -3 (rol invalido) o -6 (pantalla inexistente).</summary>
        Task<int> SetRoleRoutesAsync(int cod_role, IEnumerable<int> routes);
        Task<bool> RoleHasRouteAsync(int cod_role, string route_path);

        // Administracion de roles. Devuelven cod_role o un codigo de UserDbResult (-3, -7, -8).
        Task<List<RoleAdminEntities>> ListRolesAsync();
        Task<int> InsertRoleAsync(string name, string? description, bool mfaRequired, string? user);
        Task<int> UpdateRoleAsync(int cod_role, string name, string? description, bool mfaRequired, string? user);
        Task<int> UpdateRoleStateAsync(int cod_role, string state, string? user);
    }
}
