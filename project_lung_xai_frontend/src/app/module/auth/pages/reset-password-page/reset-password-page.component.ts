import { Component, inject, OnInit, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';
import { CarruselComponent } from '../../layout/carrusel/carrusel.component';
import { LoginIconComponent } from '../../layout/login-icon/login-icon.component';
import { RepeatedMethodUtils } from '../../../../shared/utils/repeated-method.utils';
import { HttpErrorResponse } from '@angular/common/http';
import { PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH, strongPasswordValidator } from '../../../../shared/utils/password.validators';

export const passwordMatchValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
    const password = control.get('password');
    const confirmPassword = control.get('confirmPassword');

    if (!password || !confirmPassword) return null;
    return password.value === confirmPassword.value ? null : { passwordMismatch: true };
};

@Component({
    selector: 'app-reset-password-page',
    imports: [ReactiveFormsModule, IconsComponent, CarruselComponent, LoginIconComponent, RouterLink],
    templateUrl: './reset-password-page.component.html',
    styleUrl: '../login-page/login-page.component.css',
})
export class ResetPasswordPageComponent implements OnInit {
    private fb = inject(FormBuilder);
    private route = inject(ActivatedRoute);
    public router = inject(Router);
    private authService = inject(AuthService);
    public repeatMethodUtils = RepeatedMethodUtils;

    token = signal<string>('');
    submitted = signal<boolean>(false);
    isLoading = signal<boolean>(false);
    isSuccess = signal<boolean>(false);
    showPassword = signal<boolean>(false);

    /** Estado del enlace: se comprueba al abrir la pagina */
    linkState = signal<'checking' | 'valid' | 'invalid'>('checking');
    linkError = signal<string>('');

    resetForm = this.fb.group(
        {
            password: ['', [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH), Validators.maxLength(PASSWORD_MAX_LENGTH), strongPasswordValidator]],
            confirmPassword: ['', [Validators.required]],
        },
        { validators: passwordMatchValidator }
    );

    ngOnInit(): void {
        const queryToken = this.route.snapshot.queryParamMap.get('token');
        if (!queryToken) {
            this.linkError.set('El enlace de recuperación está incompleto. Ábrelo de nuevo desde el correo o solicita uno nuevo.');
            this.linkState.set('invalid');
            return;
        }
        this.token.set(queryToken);

        // Si ya se uso o expiro, se avisa de entrada en lugar de mostrar el formulario
        if (typeof window === 'undefined') return; // en el servidor (SSR) no se comprueba
        this.authService.validateResetToken(queryToken).subscribe({
            next: () => this.linkState.set('valid'),
            error: (err: HttpErrorResponse) => {
                if (err.status === 400) {
                    this.linkError.set(err.error?.message || 'Este enlace ya no es válido. Solicita uno nuevo.');
                    this.linkState.set('invalid');
                } else {
                    // Sin conexion u otro error: se deja intentar; el envio vuelve a validar
                    this.linkState.set('valid');
                }
            },
        });
    }

    public onSubmit(): void {
        this.submitted.set(true);

        if (this.resetForm.invalid) {
            this.resetForm.markAllAsTouched();
            return;
        }

        if (!this.token()) {
            this.repeatMethodUtils.showWarning('Token no encontrado. Por favor, solicita un nuevo enlace.');
            return;
        }

        if (this.isLoading()) return;

        this.isLoading.set(true);
        const newPassword = this.resetForm.value.password!;

        this.authService.resetPassword(this.token(), newPassword).subscribe({
            next: (res) => {
                this.isLoading.set(false);
                if (res.success === 1) {
                    this.isSuccess.set(true);
                    this.repeatMethodUtils.showSuccess(
                        '¡Contraseña actualizada con éxito! Redirigiendo al login...'
                    );
                    setTimeout(() => {
                        this.router.navigateByUrl('/auth/login');
                    }, 2500);
                } else {
                    this.repeatMethodUtils.showWarning(res.message || 'No se pudo actualizar la contraseña.');
                }
            },
            error: (err: HttpErrorResponse) => {
                this.isLoading.set(false);
                const message = err.error?.message || 'Error al actualizar la contraseña. El enlace puede haber expirado.';
                // success 2: el enlace dejo de servir (usado, expirado o anulado)
                if (err.error?.success === 2) {
                    this.linkError.set(message);
                    this.linkState.set('invalid');
                    return;
                }
                this.repeatMethodUtils.showWarning(message);
            },
        });
    }

    toggleShowPassword(): void {
        this.showPassword.update((val) => !val);
    }
}
