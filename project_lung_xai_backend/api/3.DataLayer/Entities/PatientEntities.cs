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
        public string? cod_smoking_status { get; set; }
        public string? treating_physician { get; set; }
        public string? notes { get; set; }
        /// <summary>Usuario que crea o modifica (sale del token)</summary>
        public string user { get; set; } = string.Empty;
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
        public const int TabaquismoInvalido = -7;
    }
}
