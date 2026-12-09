namespace _3.DataLayer.Entities
{
    /// <summary>
    /// Usuario para el modulo de administracion.
    /// No tiene password_hash a proposito: este objeto se devuelve al frontend.
    /// </summary>
    public class UserEntities
    {
        public int cod_user { get; set; }
        public string username { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
        public string first_name { get; set; } = string.Empty;
        public string email { get; set; } = string.Empty;
        public string state { get; set; } = string.Empty;
        public DateTime registration_date { get; set; }
        public int cod_role { get; set; }
        public string name_role { get; set; } = string.Empty;
        public DateTime? last_login { get; set; }
        public DateTime? lockout_until { get; set; }
        public bool is_locked { get; set; }
        public bool must_change_password { get; set; }
        public bool mfa_enabled { get; set; }
        /// <summary>Su rol exige MFA</summary>
        public bool mfa_required { get; set; }
    }

    /// <summary>Datos para crear o editar un usuario (ya validados y con la contrasena hasheada).</summary>
    public class UserSaveEntities
    {
        public int cod_user { get; set; }
        public string username { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
        public string first_name { get; set; } = string.Empty;
        public string email { get; set; } = string.Empty;
        public string password_hash { get; set; } = string.Empty;
        public int cod_role { get; set; }
    }

    public class RoleEntities
    {
        public int cod_role { get; set; }
        public string name { get; set; } = string.Empty;
        public string? description { get; set; }
    }

    /// <summary>
    /// Codigos que devuelven los SP de escritura (columna "result").
    /// Ver database/procedures/SP_USERS_ADMIN.sql
    /// </summary>
    public static class UserDbResult
    {
        public const int UsernameExiste = -1;
        public const int EmailExiste = -2;
        public const int RolInvalido = -3;
        public const int UsuarioNoExiste = -4;
        /// <summary>Username o email repetido detectado por la restriccion UNIQUE de la tabla.</summary>
        public const int Duplicado = -5;
        // Roles (database/procedures/SP_ROLES_ADMIN.sql)
        public const int RolNombreExiste = -7;
        public const int RolConUsuariosActivos = -8;
    }
}
