namespace _4.Common.Constants
{
    /// <summary>
    /// Pantallas de administracion (ROUTE_SYSTEM.route_path).
    /// Solo el rol Administrador puede tenerlas y nunca se le pueden quitar,
    /// para que nadie se quede fuera de la administracion por error.
    /// </summary>
    public static class AdminRoutes
    {
        public static readonly IReadOnlySet<string> Paths =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "users", "audit", "permissions" };
    }
}
