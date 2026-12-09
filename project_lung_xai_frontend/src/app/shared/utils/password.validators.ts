import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/**
 * Politica de contrasenas del sistema (igual que el backend: 2.BusinessLayer/Service/PasswordPolicy.cs):
 * 8 a 72 caracteres, con mayuscula, minuscula y numero.
 */
export const PASSWORD_MIN_LENGTH = 8;
export const PASSWORD_MAX_LENGTH = 72;

/** Reglas para mostrar una lista de comprobacion mientras se escribe */
export function passwordRules(value: string): { label: string; ok: boolean }[] {
    return [
        { label: `Al menos ${PASSWORD_MIN_LENGTH} caracteres`, ok: value.length >= PASSWORD_MIN_LENGTH },
        { label: 'Una letra mayúscula', ok: /[A-Z]/.test(value) },
        { label: 'Una letra minúscula', ok: /[a-z]/.test(value) },
        { label: 'Un número', ok: /\d/.test(value) },
    ];
}

/** Mayuscula, minuscula y numero (la longitud se valida con Validators.minLength/maxLength) */
export const strongPasswordValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
    const value: string = control.value ?? '';
    if (!value) return null;
    const ok = /[A-Z]/.test(value) && /[a-z]/.test(value) && /\d/.test(value);
    return ok ? null : { weakPassword: true };
};

/** Para formularios con los campos "password" (o newPassword) y "confirmPassword" */
export const passwordsMatchValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
    const password = group.get('newPassword') ?? group.get('password');
    const confirm = group.get('confirmPassword');
    if (!password || !confirm || !confirm.value) return null;
    return password.value === confirm.value ? null : { passwordMismatch: true };
};
