export type Sex = 'F' | 'M';

/** Paciente (backend: 3.DataLayer/Entities/PatientEntities.cs, vista VW_PATIENT) */
export interface Patient {
    cod_patient: number;
    cod_document_type: string;
    document_type_name: string;
    document_number: string;
    clinical_record: string | null;
    names: string;
    paternal_last_name: string;
    maternal_last_name: string | null;
    birth_date: string;
    sex: Sex;
    phone: string | null;
    email: string | null;
    /** Ubigeo del distrito (6 digitos) */
    cod_district: string | null;
    district_name: string | null;
    cod_province: string | null;
    province_name: string | null;
    cod_department: string | null;
    department_name: string | null;
    /** Calle y numero */
    address: string | null;
    cod_smoking_status: string | null;
    smoking_status_name: string | null;
    treating_physician: string | null;
    notes: string | null;
    state: string;
    user_created: string;
    creation_date: string;
    modifying_user: string | null;
    modification_date: string | null;
}

export interface PatientPage {
    items: Patient[];
    total: number;
    page: number;
    page_size: number;
}

/** Caso del historial (backend: PatientCaseEntities) */
export interface PatientCase {
    cod_case: number;
    case_number: string;
    specimen_type_name: string;
    specimen_site: string | null;
    collection_date: string | null;
    received_date: string;
    priority: 'NOR' | 'URG';
    cod_status: string;
    status_name: string;
    /** true = entregado o anulado */
    is_final: boolean;
    requesting_physician: string | null;
    pathologist_name: string | null;
    /** Diagnostico del patologo: solo llega cuando el caso esta entregado */
    final_class_name: string | null;
}

/** Filtros de GET /system/patients. Vacio = sin filtro. */
export interface PatientFilters {
    search: string;
    /** '' = todos, 'ACT' = activos, 'INA' = inactivos */
    state: '' | 'ACT' | 'INA';
}

/** Cuerpo de POST y PUT. Los opcionales vacios se envian como null. */
export interface SavePatientRequest {
    cod_document_type: string;
    document_number: string;
    clinical_record: string | null;
    names: string;
    paternal_last_name: string;
    maternal_last_name: string | null;
    /** yyyy-MM-dd */
    birth_date: string;
    sex: Sex;
    phone: string | null;
    email: string | null;
    cod_district: string | null;
    address: string | null;
    treating_physician: string | null;
    notes: string | null;
    /** Solo al crear: confirma que es otra persona pese al aviso de posible duplicado */
    confirm_duplicate?: boolean;
    /** Solo al editar: motivo del cambio de identidad si ya hay un informe entregado */
    identity_reason?: string | null;
}

/** Que puede hacer el usuario en esta pantalla (la API lo vuelve a comprobar) */
export interface PatientPermissions {
    /** Registrar pacientes y editar sus datos */
    edit: boolean;
    /** Editar los factores de riesgo */
    risk: boolean;
    /** Activar / desactivar y corregir identidades protegidas */
    manage: boolean;
}

/** S = si, N = no, X = no se sabe, null = nadie lo pregunto */
export type RiskAnswerValue = 'S' | 'N' | 'X' | null;

export interface RiskAnswer {
    cod_factor: string;
    answer: RiskAnswerValue;
    /** Solo tabaquismo: EXF | ACT */
    smoking_status: string | null;
    detail: string | null;
    occupation: string | null;
    years: number | null;
    event_year: number | null;
    cigarettes_per_day: number | null;
}

/** Factor del catalogo RISK_FACTOR con la respuesta del paciente */
export interface RiskFactor extends RiskAnswer {
    name: string;
    hint: string;
    detail_label: string | null;
    ask_occupation: boolean;
    ask_years: boolean;
    ask_event_year: boolean;
    is_smoking: boolean;
}

// ---------------------------------------------------------------- catalogos (vienen de la BD)

export interface DocumentType {
    cod_document_type: string;
    name: string;
    /** Expresion regular del numero (sin espacios, en mayusculas) */
    validation_pattern: string;
    /** Ayuda para el usuario, ej. "8 dígitos" */
    validation_hint: string;
}

/** Elemento simple de un catalogo (tabaquismo, departamento, provincia, distrito) */
export interface CatalogItem {
    code: string;
    name: string;
}

export interface PatientCatalogs {
    document_types: DocumentType[];
    smoking_statuses: CatalogItem[];
    departments: CatalogItem[];
}

/** El sexo no es catalogo: solo dos valores fijos (CHECK en la tabla) */
export const SEXES: { value: Sex; label: string }[] = [
    { value: 'F', label: 'Femenino' },
    { value: 'M', label: 'Masculino' },
];
