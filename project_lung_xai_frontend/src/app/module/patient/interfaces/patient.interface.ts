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
    cod_smoking_status: string | null;
    treating_physician: string | null;
    notes: string | null;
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
