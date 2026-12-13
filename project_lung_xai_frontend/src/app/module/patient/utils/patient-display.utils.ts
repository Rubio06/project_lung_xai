import { Patient, SEXES } from '../interfaces/patient.interface';

type PatientName = Pick<Patient, 'names' | 'paternal_last_name' | 'maternal_last_name'>;

/** Edad en años cumplidos a partir de la fecha de nacimiento (yyyy-MM-dd...). */
export function patientAge(birthDate: string | null | undefined): number | null {
    if (!birthDate) return null;
    const [y, m, d] = birthDate.slice(0, 10).split('-').map(Number);
    if (!y || !m || !d) return null;

    const today = new Date();
    let age = today.getFullYear() - y;
    const beforeBirthday = today.getMonth() + 1 < m || (today.getMonth() + 1 === m && today.getDate() < d);
    if (beforeBirthday) age--;
    return age;
}

/** Apellidos: "Pérez Gómez" (el materno es opcional) */
export function patientLastNames(p: Omit<PatientName, 'names'>): string {
    return [p.paternal_last_name, p.maternal_last_name].filter(Boolean).join(' ');
}

/** "Pérez Gómez, María" */
export function patientFullName(p: PatientName): string {
    return `${patientLastNames(p)}, ${p.names}`;
}

/** Iniciales para el avatar: nombre + apellido paterno */
export function patientInitials(p: PatientName): string {
    return ((p.names?.trim().charAt(0) ?? '') + (p.paternal_last_name?.trim().charAt(0) ?? '')).toUpperCase() || '?';
}

/** "DNI 12345678" */
export function patientDocument(p: Pick<Patient, 'cod_document_type' | 'document_number'>): string {
    return `${p.cod_document_type} ${p.document_number}`;
}

/** "Lima / Lima / Miraflores" o null si no tiene distrito */
export function patientLocation(p: Pick<Patient, 'department_name' | 'province_name' | 'district_name'>): string | null {
    const parts = [p.department_name, p.province_name, p.district_name].filter(Boolean).map((s) => titleCase(s!));
    return parts.length ? parts.join(' / ') : null;
}

export function sexLabel(value: string): string {
    return SEXES.find((s) => s.value === value)?.label ?? value;
}

/** Los nombres del ubigeo vienen en mayusculas (INEI): "SAN JUAN DE LURIGANCHO" -> "San Juan de Lurigancho" */
export function titleCase(text: string): string {
    const lower = new Set(['de', 'del', 'la', 'las', 'los', 'y', 'el']);
    return text
        .toLowerCase()
        .split(' ')
        .map((w, i) => (i > 0 && lower.has(w) ? w : w.charAt(0).toUpperCase() + w.slice(1)))
        .join(' ');
}

/** Color del avatar segun el sexo (tonos suaves del sistema) */
export function patientAvatar(p: Pick<Patient, 'sex'>): { bg: string; fg: string } {
    return p.sex === 'F' ? { bg: '#fbe4ee', fg: '#8a1c4a' } : { bg: '#dff1fb', fg: '#0c4a6e' };
}

/** Fecha de hoy en formato yyyy-MM-dd (hora local), para el "max" del selector de fecha */
export function todayIso(): string {
    const now = new Date();
    const pad = (n: number) => String(n).padStart(2, '0');
    return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}
