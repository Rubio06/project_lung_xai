export interface authResponse {
    /** 1 sesion iniciada · 5 falta el codigo de verificacion en dos pasos (data.mfaToken) */
    success: 1 | 0 | -1 | 2 | 3 | 5;
    message: string;
    data: {
        token: string;
        user: UserResponse;
        /** Solo con success 5: token de 5 minutos para enviar el codigo */
        mfaToken?: string;
        expiresInMinutes?: number;
        /** Solo al activar el MFA: codigos de recuperacion (se muestran una vez) */
        recoveryCodes?: string[];
    }
}

/** POST /system/auth/mfa/setup */
export interface MfaSetupResponse {
    success: number;
    message: string;
    data: { secret: string; uri: string };
}

export interface UserResponse {
    cod_user: number;
    username: string;
    cod_role: number;
    name: string;
    first_name: string;
    state: string;
    photo_url: string;
    password_hash: string;
    name_role: string;
    /** La contrasena la puso un administrador: debe cambiarla antes de usar el sistema */
    must_change_password?: boolean;
    /** Verificacion en dos pasos */
    mfa_enabled?: boolean;
    mfa_required?: boolean;
    /** Su rol exige MFA y aun no lo configuro: hay que llevarlo a /mfa-setup */
    must_setup_mfa?: boolean;
    recovery_codes_left?: number;
}
