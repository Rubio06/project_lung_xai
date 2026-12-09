import { Component, computed, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../../services/auth.service';
import { User } from '../../interfaces/auth.interface';
import { Router } from '@angular/router';
import { authResponse } from '../../interfaces/auth-response.interface';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';
import { CarruselComponent } from '../../layout/carrusel/carrusel.component';
import { LoginIconComponent } from '../../layout/login-icon/login-icon.component';
import { RepeatedMethodUtils } from '../../../../shared/utils/repeated-method.utils';
import { HttpErrorResponse } from '@angular/common/http';

@Component({
    selector: 'app-login-page',
    imports: [ReactiveFormsModule, IconsComponent, CarruselComponent, LoginIconComponent],
    templateUrl: './login-page.component.html',
    styleUrl: './login-page.component.css',
})
export class LoginPageComponent {
    private fb = inject(FormBuilder);
    public router = inject(Router);
    private authService = inject(AuthService);
    public repeatMethodUtils = RepeatedMethodUtils;

    // View state: 'login' | 'recover' | 'mfa' (codigo de verificacion en dos pasos)
    mode = signal<'login' | 'recover' | 'mfa'>('login');

    /** Titulos de la cabecera segun el paso */
    heading = computed(() => {
        switch (this.mode()) {
            case 'recover':
                return { kicker: 'Seguridad & Acceso', title: 'Recuperar contraseña', text: 'Ingresa tu correo electrónico registrado para restablecer tu acceso.' };
            case 'mfa':
                return this.useRecovery()
                    ? { kicker: 'Verificación en dos pasos', title: 'Código de recuperación', text: 'Escribe uno de los códigos que guardaste al activar la verificación. Cada código sirve una sola vez.' }
                    : { kicker: 'Verificación en dos pasos', title: 'Ingresa tu código', text: 'Abre tu app de autenticación y escribe el código de 6 dígitos de Lung XAI.' };
            default:
                return { kicker: 'Sistema Inteligente', title: 'Inicia sesión', text: 'Accede a tu espacio inteligente de análisis pulmonar.' };
        }
    });

    // MFA state
    private mfaToken = '';
    mfaCode = signal('');
    useRecovery = signal(false);
    mfaError = signal('');
    private mfaInput = viewChild<ElementRef<HTMLInputElement>>('mfaInput');

    // Login state
    submitted = signal<boolean>(false);
    isLoading = signal<boolean>(false);
    activeSlide = signal(0);

    // Password Recovery state
    isRecovering = signal<boolean>(false);
    recoverSubmitted = signal<boolean>(false);
    recoverSuccess = signal<boolean>(false);
    sentEmail = signal<string>('');

    loginForm = this.fb.group({
        username: ['', [Validators.required]],
        password: ['', [Validators.required]],
    });

    recoverForm = this.fb.group({
        email: ['', [Validators.required, Validators.email]],
    });

    public setMode(newMode: 'login' | 'recover'): void {
        this.mode.set(newMode);
        this.recoverSubmitted.set(false);
        this.recoverSuccess.set(false);
        this.recoverForm.reset();
    }

    public onSubmit() {
        this.submitted.set(true);

        if (this.loginForm.invalid) {
            this.loginForm.markAllAsTouched();
            return;
        }

        if (this.isLoading()) {
            return;
        }

        this.isLoading.set(true);

        const user: User = {
            username: this.loginForm.value.username!,
            password: this.loginForm.value.password!,
        };

        this.authService.login(user).subscribe({
            next: (response: authResponse) => {
                this.isLoading.set(false);

                if (response.success === 1) {
                    // Pasos obligatorios primero: contrasena temporal, configurar MFA
                    this.router.navigateByUrl(this.authService.nextUrl());
                    return;
                }
                // Contrasena correcta y tiene MFA: pedir el codigo
                if (response.success === 5 && response.data.mfaToken) {
                    this.mfaToken = response.data.mfaToken;
                    this.startMfa();
                }
            },
            error: (err: HttpErrorResponse) => {
                this.isLoading.set(false);
                this.repeatMethodUtils.loginError(err);
            },
        });
    }

    // ------------------------------------------------------------ verificacion en dos pasos

    private startMfa(): void {
        this.mode.set('mfa');
        this.useRecovery.set(false);
        this.mfaCode.set('');
        this.mfaError.set('');
        this.focusMfa();
    }

    private focusMfa(): void {
        setTimeout(() => this.mfaInput()?.nativeElement.focus());
    }

    /** Solo digitos (codigo de la app) o letras/numeros con guion (codigo de recuperacion) */
    onMfaInput(event: Event): void {
        const input = event.target as HTMLInputElement;
        const value = this.useRecovery()
            ? input.value.toUpperCase().replace(/[^A-Z0-9-]/g, '').slice(0, 11)
            : input.value.replace(/\D/g, '').slice(0, 6);
        input.value = value;
        this.mfaCode.set(value);
        this.mfaError.set('');
        // Con los 6 digitos se envia solo
        if (!this.useRecovery() && value.length === 6) this.onMfaSubmit();
    }

    toggleRecovery(): void {
        this.useRecovery.update((v) => !v);
        this.mfaCode.set('');
        this.mfaError.set('');
        const input = this.mfaInput()?.nativeElement;
        if (input) input.value = '';
        this.focusMfa();
    }

    onMfaSubmit(): void {
        const code = this.mfaCode();
        const valid = this.useRecovery() ? code.replace(/-/g, '').length === 10 : code.length === 6;
        if (!valid) {
            this.mfaError.set(this.useRecovery() ? 'El código de recuperación tiene 10 caracteres (XXXXX-XXXXX).' : 'Escribe los 6 dígitos.');
            return;
        }
        if (this.isLoading()) return;

        this.isLoading.set(true);
        this.authService.verifyMfa(this.mfaToken, code).subscribe({
            next: (resp) => {
                this.isLoading.set(false);
                if (resp.success === 1) this.router.navigateByUrl(this.authService.nextUrl());
            },
            error: (err: HttpErrorResponse) => {
                this.isLoading.set(false);
                const message: string = err.error?.message || 'No se pudo verificar el código.';
                // Expiro (5 min) o la cuenta se bloqueo: volver a empezar
                if (err.status === 423 || err.error?.success === 2) {
                    this.backToLogin();
                    this.repeatMethodUtils.loginError(err);
                    return;
                }
                this.mfaError.set(message);
                this.mfaCode.set('');
                const input = this.mfaInput()?.nativeElement;
                if (input) input.value = '';
                this.focusMfa();
            },
        });
    }

    backToLogin(): void {
        this.mfaToken = '';
        this.mode.set('login');
        this.loginForm.controls.password.reset('');
        this.submitted.set(false);
    }

    public onRecoverSubmit(): void {
        this.recoverSubmitted.set(true);

        if (this.recoverForm.invalid) {
            this.recoverForm.markAllAsTouched();
            return;
        }

        if (this.isRecovering()) {
            return;
        }

        const email = this.recoverForm.value.email?.trim() || '';
        this.isRecovering.set(true);

        this.authService.recoverPassword(email).subscribe({
            next: (res) => {
                this.isRecovering.set(false);
                if (res.success === 1) {
                    this.sentEmail.set(email);
                    this.recoverSuccess.set(true);
                    this.repeatMethodUtils.showSuccess(
                        res.message || 'Se ha enviado el enlace de recuperación a tu correo.'
                    );
                } else {
                    this.repeatMethodUtils.showWarning(res.message || 'No se pudo enviar el correo.');
                }
            },
            error: (err: HttpErrorResponse) => {
                this.isRecovering.set(false);

                if (err.status === 404) {
                    this.repeatMethodUtils.showWarning(
                        err.error?.message || 'El correo electrónico no se encuentra registrado en el sistema.'
                    );
                } else if (err.status === 500) {
                    this.repeatMethodUtils.showDanger(
                        err.error?.message || 'Error en el servidor al enviar el correo. Verifica las credenciales SMTP en el backend.'
                    );
                } else if (err.status === 0) {
                    this.repeatMethodUtils.showDanger(
                        'No se pudo conectar con el servidor backend (http://localhost:8080). Asegúrate de que el API esté en ejecución.'
                    );
                } else if (err.error?.message) {
                    this.repeatMethodUtils.showWarning(err.error.message);
                } else {
                    this.repeatMethodUtils.loginError(err);
                }
            },
        });
    }

    public resendEmail(): void {
        if (!this.sentEmail()) return;
        this.recoverForm.patchValue({ email: this.sentEmail() });
        this.onRecoverSubmit();
    }
}


