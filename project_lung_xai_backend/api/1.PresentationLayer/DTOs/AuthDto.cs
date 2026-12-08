namespace _1.PresentationLayer.DTOs
{
    public class AuthDto
    {
        public string? username { get; set; }
        public string? password { get; set; }
    }

    public class RecoverPasswordDto
    {
        public string? email { get; set; }
    }

    public class ResetPasswordDto
    {
        public string? token { get; set; }
        public string? newPassword { get; set; }
    }

    /// <summary>Cambio de contrasena del propio usuario (POST /system/auth/change-password).</summary>
    public class ChangePasswordDto
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "La contraseña actual es obligatoria.")]
        public string? currentPassword { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
        public string? newPassword { get; set; }
    }
}