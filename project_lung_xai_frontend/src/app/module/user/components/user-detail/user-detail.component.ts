import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal, untracked } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { AuthService } from '../../../auth/services/auth.service';
import { UserService } from '../../services/user.service';
import { ApiResponse, Role, User } from '../../interfaces/user.interface';
import { USER_STATES } from '../../../../core/constants/roles';
import { AlertUtils } from '../../../../shared/utils/alerts.utils';
import { strongPasswordValidator } from '../../../../shared/utils/password.validators';
import { timeAgo, userAvatar, userInitials } from '../../utils/user-display.utils';

const passwordMatchValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
    const password = group.get('password');
    const confirm = group.get('confirmPassword');
    if (!password || !confirm || password.disabled) return null;
    return password.value === confirm.value ? null : { passwordMismatch: true };
};

/**
 * Ficha del usuario seleccionado (o formulario de nuevo usuario) y sus acciones:
 * contraseña, sesiones, verificacion en dos pasos y acceso.
 * Cuando algo cambia en el backend emite (changed) con el usuario que debe quedar seleccionado.
 */
@Component({
    selector: 'app-user-detail',
    imports: [ReactiveFormsModule, DatePipe],
    templateUrl: './user-detail.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block min-w-0 flex-1 basis-[420px]' },
})
export class UserDetailComponent {
    private fb = inject(FormBuilder);
    private userService = inject(UserService);
    private authService = inject(AuthService);

    selectedUser = input<User | null>(null);
    roles = input<Role[]>([]);
    /** 'edit' = ficha del usuario seleccionado; 'create' = formulario de nuevo usuario */
    mode = input<'edit' | 'create'>('edit');
    isLoading = input(false);

    /** Algo cambio en el backend: recargar y dejar seleccionado este usuario */
    changed = output<number | null>();
    /** Se cancelo el formulario de nuevo usuario */
    cancelCreate = output<void>();

    readonly STATES = USER_STATES;
    readonly timeAgo = timeAgo;
    readonly avatar = userAvatar;
    readonly initials = userInitials;

    isSaving = signal(false);
    submitted = signal(false);
    showPassword = signal(false);

    currentUserId = computed(() => this.authService.user()?.cod_user ?? 0);
    isSelfSelected = computed(() => this.selectedUser()?.cod_user === this.currentUserId());

    userForm = this.fb.nonNullable.group(
        {
            username: ['', [Validators.required, Validators.pattern(/^[a-zA-Z0-9._-]{4,50}$/)]],
            name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
            first_name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150)]],
            email: ['', [Validators.required, Validators.email, Validators.maxLength(150)]],
            cod_role: [0, [Validators.required, Validators.min(1)]],
            password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(72), strongPasswordValidator]],
            confirmPassword: ['', [Validators.required]],
        },
        { validators: passwordMatchValidator },
    );

    constructor() {
        // Al cambiar de usuario (o al recargarlo) o al pasar a "nuevo usuario", se rellena el formulario
        effect(() => {
            const mode = this.mode();
            const user = this.selectedUser();
            untracked(() => {
                if (mode === 'create') this.prepareCreate();
                else if (user) this.fillForm(user);
            });
        });
    }

    private fillForm(user: User): void {
        this.submitted.set(false);
        this.userForm.reset({
            username: user.username,
            name: user.name,
            first_name: user.first_name,
            email: user.email,
            cod_role: user.cod_role,
        });
        // El username no se cambia y la contraseña se gestiona con el enlace por correo
        this.userForm.controls.username.disable();
        this.userForm.controls.password.disable();
        this.userForm.controls.confirmPassword.disable();
        // Un administrador no puede quitarse su propio rol (el backend tambien lo impide)
        if (user.cod_user === this.currentUserId()) {
            this.userForm.controls.cod_role.disable();
        } else {
            this.userForm.controls.cod_role.enable();
        }
    }

    private prepareCreate(): void {
        this.submitted.set(false);
        this.showPassword.set(false);
        this.userForm.reset();
        this.userForm.enable();
    }

    /** Descarta los cambios: vuelve a los datos guardados o sale de "nuevo usuario". */
    discard(): void {
        if (this.mode() === 'create') {
            this.cancelCreate.emit();
            return;
        }
        const user = this.selectedUser();
        if (user) this.fillForm(user);
    }

    isInvalid(control: string): boolean {
        const c = this.userForm.get(control);
        return !!c && c.invalid && (this.submitted() || c.touched);
    }

    save(): void {
        this.submitted.set(true);
        if (this.userForm.invalid || this.isSaving()) {
            this.userForm.markAllAsTouched();
            return;
        }

        const value = this.userForm.getRawValue();
        const data = {
            name: value.name.trim(),
            first_name: value.first_name.trim(),
            email: value.email.trim(),
            cod_role: Number(value.cod_role),
        };
        const creating = this.mode() === 'create';
        const editingId = this.selectedUser()?.cod_user ?? null;

        const request$: Observable<ApiResponse<unknown>> = creating
            ? this.userService.createUser({ ...data, username: value.username.trim(), password: value.password })
            : this.userService.updateUser(editingId!, data);

        this.isSaving.set(true);
        request$.subscribe({
            next: (resp) => {
                this.isSaving.set(false);
                AlertUtils.toast('success', resp.message);
                const newId = (resp.data as { cod_user?: number } | undefined)?.cod_user ?? null;
                this.changed.emit(creating ? newId : editingId);
            },
            error: (err: HttpErrorResponse) => {
                this.isSaving.set(false);
                AlertUtils.toast('error', this.errorMessage(err));
            },
        });
    }

    // ------------------------------------------------------------------ acciones

    async toggleState(user: User): Promise<void> {
        const activate = user.state !== USER_STATES.ACTIVO;
        const fullName = `${user.name} ${user.first_name}`;

        const confirmed = await AlertUtils.confirm(
            activate ? '¿Activar usuario?' : '¿Desactivar usuario?',
            activate
                ? `${fullName} podrá volver a iniciar sesión.`
                : `${fullName} no podrá iniciar sesión y su sesión actual se cerrará. Sus registros se conservan.`,
            activate ? 'Sí, activar' : 'Sí, desactivar',
            'Cancelar',
            activate ? 'success' : 'danger',
        );
        if (!confirmed) return;

        this.userService.changeState(user.cod_user, activate).subscribe({
            next: (resp) => {
                AlertUtils.toast('success', resp.message);
                this.changed.emit(user.cod_user);
            },
            error: (err: HttpErrorResponse) => AlertUtils.toast('error', this.errorMessage(err)),
        });
    }

    async sendReset(user: User): Promise<void> {
        const confirmed = await AlertUtils.confirm(
            '¿Enviar enlace de contraseña?',
            `Se enviará a ${user.email} un enlace (válido 30 minutos) para que elija una nueva contraseña.`,
            'Sí, enviar',
            'Cancelar',
        );
        if (!confirmed) return;

        this.userService.sendPasswordReset(user.cod_user).subscribe({
            next: (resp) => AlertUtils.toast('success', resp.message),
            error: (err: HttpErrorResponse) => AlertUtils.toast('error', this.errorMessage(err)),
        });
    }

    /** Expulsa al usuario de todos sus dispositivos (ante un acceso sospechoso) */
    async revokeSessions(user: User): Promise<void> {
        const confirmed = await AlertUtils.confirm(
            '¿Cerrar todas sus sesiones?',
            `${user.name} ${user.first_name} será desconectado de inmediato en todos sus dispositivos y tendrá que volver a iniciar sesión.`,
            'Sí, cerrar sesiones',
            'Cancelar',
            'danger',
        );
        if (!confirmed) return;

        this.userService.revokeSessions(user.cod_user).subscribe({
            next: (resp) => AlertUtils.toast('success', resp.message),
            error: (err: HttpErrorResponse) => AlertUtils.toast('error', this.errorMessage(err)),
        });
    }

    /** Restablece la verificacion en dos pasos (perdio o cambio de celular) */
    async resetMfa(user: User): Promise<void> {
        const confirmed = await AlertUtils.confirm(
            '¿Restablecer verificación en dos pasos?',
            `Se desvinculará el celular de ${user.name} ${user.first_name}, sus códigos de recuperación dejarán de servir y se cerrarán sus sesiones.` +
                (user.mfa_required ? ' En su próximo ingreso deberá vincular su nuevo celular.' : ''),
            'Sí, restablecer',
            'Cancelar',
            'danger',
        );
        if (!confirmed) return;

        this.userService.resetMfa(user.cod_user).subscribe({
            next: (resp) => {
                AlertUtils.toast('success', resp.message);
                this.changed.emit(user.cod_user);
            },
            error: (err: HttpErrorResponse) => AlertUtils.toast('error', this.errorMessage(err)),
        });
    }

    /** Quita el bloqueo por intentos fallidos */
    async unlock(user: User): Promise<void> {
        const confirmed = await AlertUtils.confirm(
            '¿Desbloquear usuario?',
            `${user.name} ${user.first_name} podrá volver a iniciar sesión de inmediato. Si los intentos no fueron suyos, envíale también un enlace de contraseña.`,
            'Sí, desbloquear',
            'Cancelar',
            'success',
        );
        if (!confirmed) return;

        this.userService.unlock(user.cod_user).subscribe({
            next: (resp) => {
                AlertUtils.toast('success', resp.message);
                this.changed.emit(user.cod_user);
            },
            error: (err: HttpErrorResponse) => AlertUtils.toast('error', this.errorMessage(err)),
        });
    }

    private errorMessage(err: HttpErrorResponse): string {
        if (err.status === 0) return 'No se pudo conectar con el servidor.';
        if (err.status === 403) return 'No tienes permisos para realizar esta acción.';
        return err.error?.message || 'Ocurrió un error. Inténtalo nuevamente.';
    }
}
