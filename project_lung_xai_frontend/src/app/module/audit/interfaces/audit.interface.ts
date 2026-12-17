export type AuditCategory = 'ACCESO' | 'USUARIOS' | 'PERMISOS' | 'PACIENTES';

export interface AuditEvent {
    cod_audit: number;
    event_date: string;
    cod_user: number | null;
    username: string | null;
    category: AuditCategory;
    action: string;
    entity: string | null;
    entity_id: string | null;
    success: boolean;
    ip_address: string | null;
    user_agent: string | null;
    detail: string | null;
}

export interface AuditPage {
    items: AuditEvent[];
    total: number;
    page: number;
    page_size: number;
}

/** Filtros de GET /system/audit. Vacio = sin filtro. */
export interface AuditFilters {
    search: string;
    category: AuditCategory | '';
    action: string;
    success: '' | 'true' | 'false';
    date_from: string; // yyyy-MM-dd
    date_to: string;   // yyyy-MM-dd (incluido)
}

/** Mismas acciones que el backend (4.Common/Constants/AuditActions.cs) */
export const AUDIT_CATEGORIES: { value: AuditCategory; label: string }[] = [
    { value: 'ACCESO', label: 'Accesos' },
    { value: 'USUARIOS', label: 'Usuarios' },
    { value: 'PERMISOS', label: 'Permisos' },
    { value: 'PACIENTES', label: 'Pacientes' },
];

export const AUDIT_ACTIONS: { value: string; label: string; category: AuditCategory }[] = [
    { value: 'LOGIN_OK', label: 'Inicio de sesión', category: 'ACCESO' },
    { value: 'LOGIN_FALLIDO', label: 'Inicio de sesión fallido', category: 'ACCESO' },
    { value: 'LOGOUT', label: 'Cierre de sesión', category: 'ACCESO' },
    { value: 'RECUPERACION_SOLICITADA', label: 'Recuperación de contraseña', category: 'ACCESO' },
    { value: 'PASSWORD_RESTABLECIDA', label: 'Contraseña restablecida', category: 'ACCESO' },
    { value: 'PASSWORD_CAMBIADA', label: 'Contraseña cambiada', category: 'ACCESO' },
    { value: 'ACCESO_DENEGADO', label: 'Acceso denegado', category: 'ACCESO' },
    { value: 'CUENTA_BLOQUEADA', label: 'Cuenta bloqueada', category: 'ACCESO' },
    { value: 'MFA_ACTIVADO', label: 'Verificación en dos pasos activada', category: 'ACCESO' },
    { value: 'MFA_FALLIDO', label: 'Código de verificación incorrecto', category: 'ACCESO' },
    { value: 'MFA_RECUPERACION_USADA', label: 'Código de recuperación usado', category: 'ACCESO' },
    { value: 'USUARIO_CREADO', label: 'Usuario creado', category: 'USUARIOS' },
    { value: 'USUARIO_EDITADO', label: 'Usuario editado', category: 'USUARIOS' },
    { value: 'USUARIO_ACTIVADO', label: 'Usuario activado', category: 'USUARIOS' },
    { value: 'USUARIO_DESACTIVADO', label: 'Usuario desactivado', category: 'USUARIOS' },
    { value: 'ENLACE_PASSWORD_ENVIADO', label: 'Enlace de contraseña enviado', category: 'USUARIOS' },
    { value: 'SESIONES_CERRADAS', label: 'Sesiones cerradas', category: 'USUARIOS' },
    { value: 'USUARIO_DESBLOQUEADO', label: 'Usuario desbloqueado', category: 'USUARIOS' },
    { value: 'MFA_RESTABLECIDO', label: 'Verificación en dos pasos restablecida', category: 'USUARIOS' },
    { value: 'USUARIO_ELIMINADO', label: 'Usuarios eliminados', category: 'USUARIOS' },
    { value: 'PERMISOS_ACTUALIZADOS', label: 'Permisos actualizados', category: 'PERMISOS' },
    { value: 'ROL_CREADO', label: 'Rol creado', category: 'PERMISOS' },
    { value: 'ROL_EDITADO', label: 'Rol editado', category: 'PERMISOS' },
    { value: 'ROL_ACTIVADO', label: 'Rol activado', category: 'PERMISOS' },
    { value: 'ROL_DESACTIVADO', label: 'Rol desactivado', category: 'PERMISOS' },
    { value: 'PACIENTE_CREADO', label: 'Paciente registrado', category: 'PACIENTES' },
    { value: 'PACIENTE_EDITADO', label: 'Paciente editado', category: 'PACIENTES' },
    { value: 'PACIENTE_ACTIVADO', label: 'Paciente activado', category: 'PACIENTES' },
    { value: 'PACIENTE_DESACTIVADO', label: 'Paciente desactivado', category: 'PACIENTES' },
    { value: 'PACIENTE_FACTORES', label: 'Factores de riesgo editados', category: 'PACIENTES' },
];
