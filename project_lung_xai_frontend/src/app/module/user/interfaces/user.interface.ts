export interface ApiResponse<T> {
    success: number;
    message: string;
    data?: T;
}

export interface User {
    cod_user: number;
    username: string;
    name: string;
    first_name: string;
    email: string;
    state: string;
    registration_date: string;
    cod_role: number;
    name_role: string;
    /** Ultimo inicio de sesion correcto (null = nunca) */
    last_login: string | null;
    /** Bloqueada hasta esta fecha por intentos fallidos */
    lockout_until: string | null;
    is_locked: boolean;
    /** Contrasena temporal: debe cambiarla en su proximo ingreso */
    must_change_password: boolean;
    /** Verificacion en dos pasos activada */
    mfa_enabled: boolean;
    /** Su rol exige verificacion en dos pasos */
    mfa_required: boolean;
}

export interface Role {
    cod_role: number;
    name: string;
    description: string | null;
}

export interface CreateUserRequest {
    username: string;
    name: string;
    first_name: string;
    email: string;
    password: string;
    cod_role: number;
}

export interface UpdateUserRequest {
    name: string;
    first_name: string;
    email: string;
    cod_role: number;
}
