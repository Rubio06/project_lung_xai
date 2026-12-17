namespace _4.Common.Constants
{
    /// <summary>Categorias de AUDIT_LOG.category</summary>
    public static class AuditCategories
    {
        public const string Acceso = "ACCESO";
        public const string Usuarios = "USUARIOS";
        public const string Permisos = "PERMISOS";
        public const string Pacientes = "PACIENTES";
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
        public const string PasswordCambiada = "PASSWORD_CAMBIADA";
        public const string AccesoDenegado = "ACCESO_DENEGADO";
        public const string CuentaBloqueada = "CUENTA_BLOQUEADA";
        public const string MfaActivado = "MFA_ACTIVADO";
        public const string MfaFallido = "MFA_FALLIDO";
        public const string MfaRecuperacionUsada = "MFA_RECUPERACION_USADA";

        // Administracion de usuarios
        public const string UsuarioCreado = "USUARIO_CREADO";
        public const string UsuarioEditado = "USUARIO_EDITADO";
        public const string UsuarioActivado = "USUARIO_ACTIVADO";
        public const string UsuarioDesactivado = "USUARIO_DESACTIVADO";
        public const string EnlacePasswordEnviado = "ENLACE_PASSWORD_ENVIADO";
        public const string SesionesCerradas = "SESIONES_CERRADAS";
        public const string UsuarioDesbloqueado = "USUARIO_DESBLOQUEADO";
        public const string MfaRestablecido = "MFA_RESTABLECIDO";

        // Roles y permisos
        public const string PermisosActualizados = "PERMISOS_ACTUALIZADOS";
        public const string RolCreado = "ROL_CREADO";
        public const string RolEditado = "ROL_EDITADO";
        public const string RolActivado = "ROL_ACTIVADO";
        public const string RolDesactivado = "ROL_DESACTIVADO";

        // Pacientes
        public const string PacienteCreado = "PACIENTE_CREADO";
        public const string PacienteEditado = "PACIENTE_EDITADO";
        public const string PacienteActivado = "PACIENTE_ACTIVADO";
        public const string PacienteDesactivado = "PACIENTE_DESACTIVADO";
        public const string PacienteFactores = "PACIENTE_FACTORES";
    }
}
