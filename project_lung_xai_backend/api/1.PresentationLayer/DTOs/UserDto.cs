using System.ComponentModel.DataAnnotations;

namespace _1.PresentationLayer.DTOs
{
    // Primera barrera de validacion (formato). Las reglas de negocio se vuelven a
    // comprobar en 2.BusinessLayer/Services/UserBL.cs.
    // Solo se aceptan estos campos: el estado, el hash o el cod_user nunca vienen del cliente
    // en el cuerpo (evita "mass assignment").

    public class CreateUserDto
    {
        [Required(ErrorMessage = "El usuario es obligatorio.")]
        [RegularExpression(@"^[a-zA-Z0-9._-]{4,50}$",
            ErrorMessage = "El usuario debe tener entre 4 y 50 caracteres: letras, números, punto, guion o guion bajo.")]
        public string username { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
        public string name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Los apellidos son obligatorios.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "Los apellidos deben tener entre 2 y 150 caracteres.")]
        public string first_name { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
        [StringLength(150, ErrorMessage = "El correo electrónico es demasiado largo.")]
        public string email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(72, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 72 caracteres.")]
        public string password { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un rol.")]
        public int cod_role { get; set; }
    }

    public class UpdateUserDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
        public string name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Los apellidos son obligatorios.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "Los apellidos deben tener entre 2 y 150 caracteres.")]
        public string first_name { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
        [StringLength(150, ErrorMessage = "El correo electrónico es demasiado largo.")]
        public string email { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un rol.")]
        public int cod_role { get; set; }
    }

    public class UpdateUserStateDto
    {
        [Required(ErrorMessage = "Indica si el usuario queda activo.")]
        public bool? active { get; set; }
    }
}
