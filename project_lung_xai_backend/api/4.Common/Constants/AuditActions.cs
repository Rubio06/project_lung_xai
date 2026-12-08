namespace _4.Common.Constants
{
    /// <summary>Categorias de AUDIT_LOG.category</summary>
    public static class AuditCategories
    {
        public const string Acceso = "ACCESO";
        public const string Usuarios = "USUARIOS";
    }

    /// <summary>Acciones de AUDIT_LOG.action (el frontend tiene la misma lista para los filtros).</summary>
    public static class AuditActions
    {
        // Accesos
        public const string LoginOk = "LOGIN_OK";
        public const string LoginFallido = "LOGIN_FALLIDO";
        public const string Logout = "LOGOUT";
        public const string RecuperacionSolicitada = "RECUPERACION_SOLICITADA";
        public const string PasswordRestablecida = "PASSWORD_RESTABLECIDA";
        public const string AccesoDenegado = "ACCESO_DENEGADO";
        public const string CuentaBloqueada = "CUENTA_BLOQUEADA";

        // Administracion de usuarios
        public const string UsuarioCreado = "USUARIO_CREADO";
        public const string UsuarioEditado = "USUARIO_EDITADO";
        public const string UsuarioActivado = "USUARIO_ACTIVADO";
        public const string UsuarioDesactivado = "USUARIO_DESACTIVADO";
        public const string EnlacePasswordEnviado = "ENLACE_PASSWORD_ENVIADO";
        public const string SesionesCerradas = "SESIONES_CERRADAS";
        public const string UsuarioDesbloqueado = "USUARIO_DESBLOQUEADO";
    }
}
