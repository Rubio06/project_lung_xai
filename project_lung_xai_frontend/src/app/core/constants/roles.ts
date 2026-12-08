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
