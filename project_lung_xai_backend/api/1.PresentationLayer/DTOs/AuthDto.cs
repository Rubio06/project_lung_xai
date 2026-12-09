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

    /// <summary>Segundo paso del login: token del paso MFA + codigo (6 digitos o de recuperacion).</summary>
    public class MfaVerifyDto
    {
        public string? mfaToken { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Escribe el código de verificación.")]
        [System.ComponentModel.DataAnnotations.StringLength(20, ErrorMessage = "El código no es válido.")]
        public string? code { get; set; }
    }

    /// <summary>Confirmar la app de autenticacion con un codigo de 6 digitos.</summary>
    public class MfaEnableDto
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Escribe el código de 6 dígitos.")]
        [System.ComponentModel.DataAnnotations.StringLength(10, ErrorMessage = "El código no es válido.")]
        public string? code { get; set; }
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