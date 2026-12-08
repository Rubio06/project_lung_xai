using System;

namespace _3.DataLayer.Entities
{
    public class AuthEntities
    {
        public int cod_user { get; set; }
        public string username { get; set; } = string.Empty;
        public int cod_role { get; set; }
        public string name { get; set; } = string.Empty;
        public string first_name { get; set; } = string.Empty;
        public string? email { get; set; }
        public string state { get; set; } = string.Empty;
        public string photo_url { get; set; } = string.Empty;
        public string password_hash { get; set; } = string.Empty;
        public string name_role { get; set; } = string.Empty;
        /// <summary>Se compara con el claim "sv" del token; si cambia, las sesiones abiertas dejan de valer.</summary>
        public int session_version { get; set; }

        // Bloqueo por intentos fallidos y ultimo acceso (database/procedures/SP_LOCKOUT.sql)
        public DateTime? last_login { get; set; }
        public DateTime? lockout_until { get; set; }
        public bool is_locked { get; set; }
        public int lock_seconds_left { get; set; }

        /// <summary>La contrasena la puso un administrador: debe cambiarla antes de usar el sistema.</summary>
        public bool must_change_password { get; set; }
    }
}