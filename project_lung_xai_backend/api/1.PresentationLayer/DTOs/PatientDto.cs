using System.ComponentModel.DataAnnotations;

namespace _1.PresentationLayer.DTOs
{
    // Primera barrera de validacion (formato). Las reglas de negocio (como el formato del numero
    // segun el tipo de documento, que viene del catalogo DOCUMENT_TYPE) se comprueban en
    // 2.BusinessLayer/Services/PatientBL.cs.
    // El estado, el cod_patient y los datos de auditoria nunca vienen en el cuerpo.

    /// <summary>Filtros de GET /system/patients (query string). Todos opcionales.</summary>
    public class PatientQueryDto
    {
        [StringLength(100, ErrorMessage = "La búsqueda es demasiado larga.")]
        public string? search { get; set; }

        /// <summary>ACT | INA (vacio = todos)</summary>
        public string? state { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "La página debe ser mayor o igual a 1.")]
        public int page { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "El tamaño de página debe estar entre 1 y 100.")]
        public int page_size { get; set; } = 20;
    }

    public class SavePatientDto
    {
        [Required(ErrorMessage = "Selecciona el tipo de documento.")]
        [StringLength(3, ErrorMessage = "Selecciona un tipo de documento válido.")]
        public string cod_document_type { get; set; } = string.Empty;

        [Required(ErrorMessage = "El número de documento es obligatorio.")]
        [StringLength(20, ErrorMessage = "El número de documento es demasiado largo.")]
        public string document_number { get; set; } = string.Empty;

        [StringLength(30, ErrorMessage = "La historia clínica no puede superar los 30 caracteres.")]
        public string? clinical_record { get; set; }

        [Required(ErrorMessage = "Los nombres son obligatorios.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Los nombres deben tener entre 2 y 100 caracteres.")]
        public string names { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido paterno es obligatorio.")]
        [StringLength(75, MinimumLength = 2, ErrorMessage = "El apellido paterno debe tener entre 2 y 75 caracteres.")]
        public string paternal_last_name { get; set; } = string.Empty;

        /// <summary>Opcional: hay personas con un solo apellido</summary>
        [StringLength(75, ErrorMessage = "El apellido materno no puede superar los 75 caracteres.")]
        public string? maternal_last_name { get; set; }

        [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
        public DateTime? birth_date { get; set; }

        [Required(ErrorMessage = "Selecciona el sexo del paciente.")]
        [RegularExpression("^(F|M)$", ErrorMessage = "Selecciona el sexo del paciente.")]
        public string sex { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "El teléfono es demasiado largo.")]
        public string? phone { get; set; }

        [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
        [StringLength(150, ErrorMessage = "El correo electrónico es demasiado largo.")]
        public string? email { get; set; }

        /// <summary>Ubigeo del distrito (6 digitos)</summary>
        [RegularExpression(@"^\d{6}$", ErrorMessage = "El distrito no es válido.")]
        public string? cod_district { get; set; }

        [StringLength(250, ErrorMessage = "La dirección no puede superar los 250 caracteres.")]
        public string? address { get; set; }

        [StringLength(150, ErrorMessage = "El nombre del médico tratante no puede superar los 150 caracteres.")]
        public string? treating_physician { get; set; }

        [StringLength(500, ErrorMessage = "Las observaciones no pueden superar los 500 caracteres.")]
        public string? notes { get; set; }

        /// <summary>Solo al crear: confirma que es otra persona pese al aviso de posible duplicado</summary>
        public bool confirm_duplicate { get; set; }

        /// <summary>Solo al editar: motivo para cambiar la identidad si ya hay un informe entregado</summary>
        [StringLength(300, ErrorMessage = "El motivo no puede superar los 300 caracteres.")]
        public string? identity_reason { get; set; }
    }

    public class FindDuplicatesDto
    {
        [Required(ErrorMessage = "El apellido paterno es obligatorio.")]
        [StringLength(75, ErrorMessage = "El apellido paterno es demasiado largo.")]
        public string paternal_last_name { get; set; } = string.Empty;

        [StringLength(75, ErrorMessage = "El apellido materno es demasiado largo.")]
        public string? maternal_last_name { get; set; }

        [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
        public DateTime? birth_date { get; set; }
    }

    /// <summary>Las reglas de cada factor (que detalle pide) vienen del catalogo y se validan en PatientBL.</summary>
    public class RiskAnswerDto
    {
        [Required(ErrorMessage = "Falta el factor de riesgo.")]
        [StringLength(3, ErrorMessage = "El factor de riesgo no es válido.")]
        public string cod_factor { get; set; } = string.Empty;
        public string? answer { get; set; }
        public string? smoking_status { get; set; }
        public string? detail { get; set; }
        public string? occupation { get; set; }
        public int? years { get; set; }
        public int? event_year { get; set; }
        public int? cigarettes_per_day { get; set; }
    }

    public class SaveRiskFactorsDto
    {
        [Required(ErrorMessage = "Faltan los factores de riesgo.")]
        [MaxLength(50, ErrorMessage = "Hay demasiados factores de riesgo.")]
        public List<RiskAnswerDto> factors { get; set; } = new();
    }

    public class UpdatePatientStateDto
    {
        [Required(ErrorMessage = "Indica si el paciente queda activo.")]
        public bool? active { get; set; }
    }
}
