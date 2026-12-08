import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { AuthService } from '../../services/auth.service';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';
import { CarruselComponent } from '../../layout/carrusel/carrusel.component';
import { LoginIconComponent } from '../../layout/login-icon/login-icon.component';
import { RepeatedMethodUtils } from '../../../../shared/utils/repeated-method.utils';
import { AlertUtils } from '../../../../shared/utils/alerts.utils';
import {
    PASSWORD_MAX_LENGTH,
    PASSWORD_MIN_LENGTH,
    passwordRules,
    passwordsMatchValidator,
    strongPasswordValidator,
} from '../../../../shared/utils/password.validators';

/**
 * Cambio obligatorio de contrasena en el primer ingreso: la contrasena la puso un administrador.
 * Hasta cambiarla, el backend no deja usar nada mas (responde 403).
 */
@Component({
    selector: 'app-change-password-page',
    imports: [ReactiveFormsModule, IconsComponent, CarruselComponent, LoginIconComponent],
    templateUrl: './change-password-page.component.html',
    styleUrl: '../login-page/login-page.component.css',
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChangePasswordPageComponent {
    private fb = inject(FormBuilder);
    private router = inject(Router);
    private authService = inject(AuthService);
    public repeatMethodUtils = RepeatedMethodUtils;

    submitted = signal(false);
    isLoading = signal(false);
    showPassword = signal(false);

    userName = computed(() => this.authService.user()?.name ?? '');

    form = this.fb.nonNullable.group(
        {
            currentPassword: ['', [Validators.required]],
            newPassword: ['', [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH), Validators.maxLength(PASSWORD_MAX_LENGTH), strongPasswordValidator]],
            confirmPassword: ['', [Validators.required]],
        },
        { validators: passwordsMatchValidator },
    );

    private newPasswordValue = toSignal(this.form.controls.newPassword.valueChanges, { initialValue: '' });

    /** Lista de requisitos que se marca mientras escribe */
    rules = computed(() => passwordRules(this.newPasswordValue()));

    isInvalid(field: 'currentPassword' | 'newPassword' | 'confirmPassword'): boolean {
        const control = this.form.controls[field];
        return control.invalid && (control.touched || this.submitted());
    }

    mismatch(): boolean {
        const confirm = this.form.controls.confirmPassword;
        return this.form.hasError('passwordMismatch') && (confirm.touched || this.submitted());
    }

    onSubmit(): void {
        this.submitted.set(true);
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }
        if (this.isLoading()) return;

        this.isLoading.set(true);
        const { currentPassword, newPassword } = this.form.getRawValue();

        this.authService.changePassword(currentPassword, newPassword).subscribe({
            next: (resp) => {
                this.isLoading.set(false);
                if (resp.success === 1) {
                    AlertUtils.toast('success', 'Contraseña actualizada. ¡Bienvenido!');
                    // Si su rol exige MFA y aun no lo tiene, el siguiente paso es configurarlo
                    this.router.navigateByUrl(this.authService.nextUrl());
                } else {
                    this.repeatMethodUtils.showWarning(resp.message || 'No se pudo cambiar la contraseña.');
                }
            },
            error: (err: HttpErrorResponse) => {
                this.isLoading.set(false);
                this.repeatMethodUtils.showWarning(err.error?.message || 'No se pudo cambiar la contraseña.');
            },
        });
    }

    logout(): void {
        this.authService.signOut().subscribe(() => this.router.navigateByUrl('/auth/login'));
    }
}
