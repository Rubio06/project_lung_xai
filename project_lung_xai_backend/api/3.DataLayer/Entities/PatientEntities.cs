namespace _3.DataLayer.Entities
{
    /// <summary>Paciente leido de VW_PATIENT (ver database/procedures/SP_PATIENTS.sql).</summary>
    public class PatientEntities
    {
        public int cod_patient { get; set; }
        public string cod_document_type { get; set; } = string.Empty;
        public string document_type_name { get; set; } = string.Empty;
        public string document_number { get; set; } = string.Empty;
        /// <summary>Numero de historia clinica (opcional)</summary>
        public string? clinical_record { get; set; }
        public string names { get; set; } = string.Empty;
        public string paternal_last_name { get; set; } = string.Empty;
        public string? maternal_last_name { get; set; }
        public DateTime birth_date { get; set; }
        /// <summary>F | M</summary>
        public string sex { get; set; } = string.Empty;
        public string? phone { get; set; }
        public string? email { get; set; }
        /// <summary>Ubigeo del distrito (6 digitos); provincia y departamento salen de el</summary>
        public string? cod_district { get; set; }
        public string? district_name { get; set; }
        public string? cod_province { get; set; }
        public string? province_name { get; set; }
        public string? cod_department { get; set; }
        public string? department_name { get; set; }
        /// <summary>Calle y numero</summary>
        public string? address { get; set; }
        public string? cod_smoking_status { get; set; }
        public string? smoking_status_name { get; set; }
        public string? treating_physician { get; set; }
        public string? notes { get; set; }
        public string state { get; set; } = string.Empty;
        public string user_created { get; set; } = string.Empty;
        public DateTime creation_date { get; set; }
        public string? modifying_user { get; set; }
        public DateTime? modification_date { get; set; }
    }

    /// <summary>Datos para crear o editar un paciente (ya validados y normalizados).</summary>
    public class PatientSaveEntities
    {
        public int cod_patient { get; set; }
        public string cod_document_type { get; set; } = string.Empty;
        public string document_number { get; set; } = string.Empty;
        public string? clinical_record { get; set; }
        public string names { get; set; } = string.Empty;
        public string paternal_last_name { get; set; } = string.Empty;
        public string? maternal_last_name { get; set; }
        public DateTime birth_date { get; set; }
        public string sex { get; set; } = string.Empty;
        public string? phone { get; set; }
        public string? email { get; set; }
        public string? cod_district { get; set; }
        public string? address { get; set; }
        public string? treating_physician { get; set; }
        public string? notes { get; set; }
        /// <summary>Usuario que crea o modifica (sale del token)</summary>
        public string user { get; set; } = string.Empty;
        /// <summary>Al crear: el usuario ya vio el aviso de posible duplicado y confirma que es otra persona</summary>
        public bool confirm_duplicate { get; set; }
        /// <summary>Al editar: motivo para cambiar la identidad de un paciente con informes entregados</summary>
        public string? identity_reason { get; set; }
        /// <summary>El usuario tiene PATIENT_MANAGE (lo calcula PatientBL, nunca viene del cliente)</summary>
        public bool can_fix_identity { get; set; }
    }

    /// <summary>Filtros del listado (todos opcionales).</summary>
    public class PatientFilterEntities
    {
        public string? search { get; set; }
        public string? state { get; set; }
        public int page { get; set; } = 1;
        public int page_size { get; set; } = 20;
    }

    public class PatientPageEntities
    {
        public List<PatientEntities> items { get; set; } = new();
        public int total { get; set; }
        public int page { get; set; }
        public int page_size { get; set; }
    }

    /// <summary>Respuesta de un paciente a un factor de riesgo.</summary>
    public class RiskAnswerEntities
    {
        public string cod_factor { get; set; } = string.Empty;
        /// <summary>S = si, N = no, X = no se sabe, null = nadie lo pregunto</summary>
        public string? answer { get; set; }
        /// <summary>Solo tabaquismo: EXF | ACT</summary>
        public string? smoking_status { get; set; }
        public string? detail { get; set; }
        public string? occupation { get; set; }
        public int? years { get; set; }
        public int? event_year { get; set; }
        public int? cigarettes_per_day { get; set; }
    }

    /// <summary>Factor del catalogo RISK_FACTOR junto con la respuesta del paciente.</summary>
    public class RiskFactorEntities : RiskAnswerEntities
    {
        public string name { get; set; } = string.Empty;
        public string hint { get; set; } = string.Empty;
        /// <summary>null = no se pide detalle</summary>
        public string? detail_label { get; set; }
        public bool ask_occupation { get; set; }
        public bool ask_years { get; set; }
        public bool ask_event_year { get; set; }
        public bool is_smoking { get; set; }
    }

    /// <summary>Caso del historial de un paciente (leido de VW_CASE, ver database/procedures/SP_CASES.sql).</summary>
    public class PatientCaseEntities
    {
        public int cod_case { get; set; }
        public string case_number { get; set; } = string.Empty;
        public string specimen_type_name { get; set; } = string.Empty;
        public string? specimen_site { get; set; }
        /// <summary>Toma de la muestra</summary>
        public DateTime? collection_date { get; set; }
        public DateTime received_date { get; set; }
        /// <summary>NOR | URG</summary>
        public string priority { get; set; } = string.Empty;
        public string cod_status { get; set; } = string.Empty;
        public string status_name { get; set; } = string.Empty;
        /// <summary>true = entregado o anulado</summary>
        public bool is_final { get; set; }
        /// <summary>Usuario que solicito el caso o, si es de fuera, su nombre</summary>
        public string? requesting_physician { get; set; }
        public string? pathologist_name { get; set; }
        /// <summary>Diagnostico del patologo. Solo se informa cuando el caso esta entregado.</summary>
        public string? final_class_name { get; set; }
    }

    // ------------------------------------------------------------------ catalogos

    public class DocumentTypeEntities
    {
        public string cod_document_type { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
        /// <summary>Expresion regular del numero (sin espacios, en mayusculas)</summary>
        public string validation_pattern { get; set; } = string.Empty;
        /// <summary>Ayuda para el usuario, ej. "8 dígitos"</summary>
        public string validation_hint { get; set; } = string.Empty;
    }

    /// <summary>Elemento simple de un catalogo (tabaquismo, departamento, provincia, distrito).</summary>
    public class CatalogItemEntities
    {
        public string code { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
    }

    public class PatientCatalogsEntities
    {
        public List<DocumentTypeEntities> document_types { get; set; } = new();
        public List<CatalogItemEntities> smoking_statuses { get; set; } = new();
        public List<CatalogItemEntities> departments { get; set; } = new();
    }

    /// <summary>Valores fijos que no son catalogo (los mismos CHECK de la tabla).</summary>
    public static class PatientCodes
    {
        public static readonly IReadOnlySet<string> Sexes = new HashSet<string> { "F", "M" };
    }

    /// <summary>Codigos que devuelven los SP de escritura de pacientes (columna "result").</summary>
    public static class PatientDbResult
    {
        public const int DocumentoExiste = -1;
        public const int HistoriaClinicaExiste = -2;
        public const int TipoDocumentoInvalido = -3;
        public const int PacienteNoExiste = -4;
        /// <summary>Documento o historia repetidos detectados por la restriccion UNIQUE (peticiones simultaneas).</summary>
        public const int Duplicado = -5;
        public const int DistritoInvalido = -6;
        public const int TieneCasosAbiertos = -8;
        public const int IdentidadProtegida = -9;
        public const int FaltaMotivoIdentidad = -10;
    }
}
