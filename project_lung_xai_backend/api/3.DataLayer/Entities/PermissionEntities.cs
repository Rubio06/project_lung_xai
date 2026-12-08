namespace _3.DataLayer.Entities
{
    /// <summary>Una fila de ROLE_ROUTE.</summary>
    public class RoleRouteEntities
    {
        public int cod_role { get; set; }
        public int cod_route { get; set; }
    }

    /// <summary>Pantalla del sistema con la marca de si es de administracion.</summary>
    public class PermissionRouteEntities
    {
        public int cod_route { get; set; }
        public string route_name { get; set; } = string.Empty;
        public string route_path { get; set; } = string.Empty;
        public string? description { get; set; }
        public int? cod_route_parent { get; set; }
        public string? icon_name { get; set; }
        public bool admin_only { get; set; }
    }

    /// <summary>Rol con su estado y cuantos usuarios lo tienen (pantalla "Roles y permisos").</summary>
    public class RoleAdminEntities
    {
        public int cod_role { get; set; }
        public string name { get; set; } = string.Empty;
        public string? description { get; set; }
        public string state { get; set; } = string.Empty;
        public int active_users { get; set; }
        public int total_users { get; set; }
        /// <summary>El rol exige verificacion en dos pasos</summary>
        public bool mfa_required { get; set; }
    }

    /// <summary>Todo lo que necesita la pantalla "Roles y permisos".</summary>
    public class PermissionMatrixEntities
    {
        public List<RoleAdminEntities> roles { get; set; } = new();
        public List<PermissionRouteEntities> routes { get; set; } = new();
        public List<RoleRouteEntities> assignments { get; set; } = new();
    }
}
