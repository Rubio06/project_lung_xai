using _2.BusinessLayer.Interface;
using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _4.Common.Constants;
using _4.Common.Exceptions;

namespace _2.BusinessLayer.Services
{
    public class PermissionBL : IPermissionBL
    {
        private readonly IPermissionDL _permissionDL;
        private readonly IUserDL _userDL;
        private readonly IAuditService _audit;
        private readonly IAuditContext _context;

        public PermissionBL(IPermissionDL permissionDL, IUserDL userDL, IAuditService audit, IAuditContext context)
        {
            _permissionDL = permissionDL;
            _userDL = userDL;
            _audit = audit;
            _context = context;
        }

        public async Task<PermissionMatrixEntities> GetMatrixAsync()
        {
            var routes = await _permissionDL.ListRoutesAsync();
            foreach (var route in routes)
                route.admin_only = AdminRoutes.Paths.Contains(route.route_path);

            return new PermissionMatrixEntities
            {
                roles = await _permissionDL.ListRolesAsync(),
                routes = routes,
                assignments = await _permissionDL.ListRoleRoutesAsync(),
            };
        }

        public async Task<bool> SetRoleRoutesAsync(int cod_role, IReadOnlyCollection<int> routes)
        {
            var role = (await _userDL.GetRolesAsync()).FirstOrDefault(r => r.cod_role == cod_role)
                ?? throw new BusinessException("El rol no existe o está inactivo.");

            var allRoutes = (await _permissionDL.ListRoutesAsync()).ToDictionary(r => r.cod_route);

            if (routes.Any(id => !allRoutes.ContainsKey(id)))
                throw new BusinessException("Alguna de las pantallas seleccionadas no existe.");

            var selected = new HashSet<int>(routes);

            // Una subpantalla necesita a su pantalla padre (ej. "Nueva predicción" necesita "Predicción")
            foreach (var id in selected.ToList())
            {
                var parent = allRoutes[id].cod_route_parent;
                while (parent.HasValue && allRoutes.ContainsKey(parent.Value) && selected.Add(parent.Value))
                    parent = allRoutes[parent.Value].cod_route_parent;
            }

            var adminRouteIds = allRoutes.Values
                .Where(r => AdminRoutes.Paths.Contains(r.route_path))
                .Select(r => r.cod_route)
                .ToHashSet();

            if (cod_role == Roles.AdministradorId)
            {
                // Al Administrador nunca se le quitan las pantallas de administracion
                if (!adminRouteIds.IsSubsetOf(selected))
                    throw new BusinessException("No se pueden quitar al Administrador las pantallas de administración.");
            }
            else if (selected.Overlaps(adminRouteIds))
            {
                throw new BusinessException("Las pantallas de administración solo pueden asignarse al Administrador.");
            }

            // Cambios respecto a lo actual (para la auditoria)
            var current = (await _permissionDL.ListRoleRoutesAsync())
                .Where(a => a.cod_role == cod_role)
                .Select(a => a.cod_route)
                .ToHashSet();

            var added = selected.Except(current).ToList();
            var removed = current.Except(selected).Where(allRoutes.ContainsKey).ToList();

            if (added.Count == 0 && removed.Count == 0)
                return false;

            var result = await _permissionDL.SetRoleRoutesAsync(cod_role, selected.OrderBy(id => id));
            if (result == -3) throw new BusinessException("El rol no existe o está inactivo.");
            if (result == -6) throw new BusinessException("Alguna de las pantallas seleccionadas no existe.");

            string Names(IEnumerable<int> ids) => string.Join(", ", ids.Select(id => allRoutes[id].route_name));
            var parts = new List<string>();
            if (added.Count > 0) parts.Add($"Agregadas: {Names(added)}");
            if (removed.Count > 0) parts.Add($"Quitadas: {Names(removed)}");

            await _audit.LogAsync(AuditCategories.Permisos, AuditActions.PermisosActualizados, true,
                "ROLE_ROUTE", cod_role.ToString(), $"Rol {role.name} · {string.Join(" · ", parts)}");

            return true;
        }

        public Task<bool> RoleHasRouteAsync(int cod_role, string route_path) =>
            _permissionDL.RoleHasRouteAsync(cod_role, route_path);

        // ------------------------------------------------------------------ administracion de roles

        public async Task<int> CreateRoleAsync(string name, string? description, bool mfaRequired)
        {
            (name, description) = Clean(name, description);

            var result = await _permissionDL.InsertRoleAsync(name, description, mfaRequired, _context.Username);
            ThrowIfRoleError(result);

            await _audit.LogAsync(AuditCategories.Permisos, AuditActions.RolCreado, true, "ROLE_USER", result.ToString(),
                $"Rol {name}" + (description != null ? $" · {description}" : "") + (mfaRequired ? " · Exige verificación en dos pasos" : ""));
            return result;
        }

        public async Task UpdateRoleAsync(int cod_role, string name, string? description, bool mfaRequired)
        {
            if (cod_role == Roles.AdministradorId)
                throw new BusinessException("El rol Administrador es del sistema y no se puede modificar.");

            (name, description) = Clean(name, description);
            var before = (await _permissionDL.ListRolesAsync()).FirstOrDefault(r => r.cod_role == cod_role);

            ThrowIfRoleError(await _permissionDL.UpdateRoleAsync(cod_role, name, description, mfaRequired, _context.Username));

            var changes = new List<string>();
            if (before != null)
            {
                if (before.name != name) changes.Add($"Nombre: {before.name} → {name}");
                if ((before.description ?? "") != (description ?? ""))
                    changes.Add($"Descripción: {before.description ?? "(vacía)"} → {description ?? "(vacía)"}");
                if (before.mfa_required != mfaRequired)
                    changes.Add($"Verificación en dos pasos: {(before.mfa_required ? "Exigida" : "Opcional")} → {(mfaRequired ? "Exigida" : "Opcional")}");
            }
            await _audit.LogAsync(AuditCategories.Permisos, AuditActions.RolEditado, true, "ROLE_USER", cod_role.ToString(),
                changes.Count == 0 ? $"Rol {name} · sin cambios" : $"Rol {before?.name ?? name} · {string.Join("; ", changes)}");
        }

        public async Task ChangeRoleStateAsync(int cod_role, bool active)
        {
            if (cod_role == Roles.AdministradorId)
                throw new BusinessException("El rol Administrador es del sistema y no se puede desactivar.");

            ThrowIfRoleError(await _permissionDL.UpdateRoleStateAsync(cod_role, active ? UserStates.Activo : UserStates.Inactivo, _context.Username));

            var role = (await _permissionDL.ListRolesAsync()).FirstOrDefault(r => r.cod_role == cod_role);
            await _audit.LogAsync(AuditCategories.Permisos, active ? AuditActions.RolActivado : AuditActions.RolDesactivado, true,
                "ROLE_USER", cod_role.ToString(), $"Rol {role?.name ?? "#" + cod_role}");
        }

        private static (string name, string? description) Clean(string name, string? description)
        {
            name = (name ?? "").Trim();
            description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

            if (name.Length < 3 || name.Length > 50)
                throw new BusinessException("El nombre del rol debe tener entre 3 y 50 caracteres.");
            if (description is { Length: > 200 })
                throw new BusinessException("La descripción no puede superar los 200 caracteres.");
            return (name, description);
        }

        private static void ThrowIfRoleError(int result)
        {
            switch (result)
            {
                case UserDbResult.RolInvalido:
                    throw new BusinessException("El rol no existe.");
                case UserDbResult.RolNombreExiste:
                    throw new ConflictException("Ya existe un rol con ese nombre.");
                case UserDbResult.RolConUsuariosActivos:
                    throw new BusinessException("El rol tiene usuarios activos. Cámbialos de rol o desactívalos antes de desactivar el rol.");
            }
        }
    }
}
