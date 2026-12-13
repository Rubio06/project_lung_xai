using System.ComponentModel.DataAnnotations;

namespace _1.PresentationLayer.DTOs
{
    public class SaveRoleDto
    {
        [Required(ErrorMessage = "El nombre del rol es obligatorio.")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "El nombre del rol debe tener entre 3 y 50 caracteres.")]
        public string? name { get; set; }

        [StringLength(200, ErrorMessage = "La descripción no puede superar los 200 caracteres.")]
        public string? description { get; set; }

        /// <summary>Los usuarios del rol deben usar verificacion en dos pasos</summary>
        public bool mfa_required { get; set; } = true;
    }

    public class UpdateRoleStateDto
    {
        [Required(ErrorMessage = "Indica si el rol queda activo o inactivo.")]
        public bool? active { get; set; }
    }

    public class SetRoleRoutesDto
    {
        /// <summary>cod_route de las pantallas que tendra el rol (lista completa, no solo los cambios).</summary>
        [Required(ErrorMessage = "La lista de pantallas es obligatoria.")]
        [MaxLength(200)]
        public List<int>? routes { get; set; }
    }
}
