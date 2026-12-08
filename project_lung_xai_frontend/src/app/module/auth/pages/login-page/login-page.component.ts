import { Component, inject, signal } from '@angular/core';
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

    // View state: 'login' | 'recover'
    mode = signal<'login' | 'recover'>('login');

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
                    // Contrasena temporal (la puso un administrador): primero debe cambiarla
                    this.router.navigateByUrl(this.authService.mustChangePassword() ? '/change-password' : '/system');
                    return;
                }
            },
            error: (err: HttpErrorResponse) => {
                this.isLoading.set(false);
                this.repeatMethodUtils.loginError(err);
            },
        });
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


