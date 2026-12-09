/** Codigos de ROLE_USER.cod_role (deben coincidir con 4.Common/Constants/Roles.cs del backend). */
export const ROLES = {
    ADMINISTRADOR: 1,
    MEDICO: 2,
    INVESTIGADOR: 3,
} as const;

/** Valores de UNIQUE_USER.state */
export const USER_STATES = {
    ACTIVO: 'ACT',
    INACTIVO: 'INA',
} as const;

/**
 * Colores por rol (avatares, columnas de "Roles y permisos"): fondo claro + texto oscuro del mismo tono.
 * Texto con contraste mayor a 4.5:1 sobre su fondo.
 */
export type RoleColors = { bg: string; fg: string; ring: string };

const ROLE_COLORS: Record<number, RoleColors> = {
    [ROLES.ADMINISTRADOR]: { bg: '#dce6f4', fg: '#14284f', ring: '#1d4e89' }, // azul del sistema
    [ROLES.MEDICO]: { bg: '#d3efe9', fg: '#115e59', ring: '#0f766e' },        // verde azulado
    [ROLES.INVESTIGADOR]: { bg: '#e9e3fb', fg: '#5b21b6', ring: '#7c3aed' },  // violeta
};
/** Roles creados desde "Roles y permisos": cada uno recibe uno de estos segun su codigo */
const EXTRA_ROLE_COLORS: RoleColors[] = [
    { bg: '#fdebd8', fg: '#8a3a0c', ring: '#c2570c' }, // durazno
    { bg: '#fbe4ee', fg: '#8a1c4a', ring: '#be185d' }, // rosa
    { bg: '#dff1fb', fg: '#0c4a6e', ring: '#0369a1' }, // celeste
    { bg: '#e8ecd6', fg: '#3f4a12', ring: '#65730f' }, // oliva
    { bg: '#e2e8f0', fg: '#334155', ring: '#64748b' }, // gris
];

export function roleColors(codRole: number): RoleColors {
    return ROLE_COLORS[codRole] ?? EXTRA_ROLE_COLORS[Math.abs(codRole) % EXTRA_ROLE_COLORS.length];
}
