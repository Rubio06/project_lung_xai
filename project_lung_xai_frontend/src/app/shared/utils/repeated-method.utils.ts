import { signal } from '@angular/core';
import { authResponse } from '../../module/auth/interfaces/auth-response.interface';
import { HttpErrorResponse } from '@angular/common/http';

export class RepeatedMethodUtils {
    static errorMessage = signal<string>('');
    static hasError = signal<boolean>(false);
    static alertType = signal<'warning' | 'danger' | 'success'>('danger');

    constructor() { }

    static showSuccess(message: string, duration = 4000) {
        this.errorMessage.set(message);
        this.alertType.set('success');
        this.hasError.set(true);
        setTimeout(() => {
            this.hasError.set(false);
        }, duration);
    }

    static showWarning(message: string, duration = 4000) {
        this.errorMessage.set(message);
        this.alertType.set('warning');
        this.hasError.set(true);
        setTimeout(() => {
            this.hasError.set(false);
        }, duration);
    }

    static showDanger(message: string, duration = 4000) {
        this.errorMessage.set(message);
        this.alertType.set('danger');
        this.hasError.set(true);
        setTimeout(() => {
            this.hasError.set(false);
        }, duration);
    }

    static loginError(err: HttpErrorResponse) {
        const backendResponse = err?.error as Partial<authResponse> | undefined;
        const status = err.status;

        this.errorMessage.set(backendResponse?.message || 'No pudo ingresar al servidor, comuníquese con soporte.');

        if (status === 401) {
            this.alertType.set('warning');

        } else if (status === 400) {
            this.alertType.set('danger');

        } else {
            this.alertType.set('danger');
            this.errorMessage.set('No pudo ingresar al servidor, comuníquese con soporte.');
        }

        this.hasError.set(true);
        setTimeout(() => {
            this.hasError.set(false);
        }, 3000);


    }
}
