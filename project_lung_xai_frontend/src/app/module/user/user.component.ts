import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { forkJoin, Observable } from 'rxjs';
import { AuthService } from '../auth/services/auth.service';
import { UserService } from './services/user.service';
import { ApiResponse, Role, User } from './interfaces/user.interface';
import { ROLES, USER_STATES } from '../../core/constants/roles';
import { AlertUtils } from '../../shared/utils/alerts.utils';
import { pageOfIndex, paginate } from '../../shared/utils/pagination.utils';
import { PaginationComponent } from '../../shared/components/pagination/pagination.component';

/** Misma politica que el backend (UserBL.ValidatePassword): 8+ caracteres, mayuscula, minuscula y numero. */
const strongPasswordValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
    const value: string = control.value ?? '';
    if (!value) return null;
    const ok = /[A-Z]/.test(value) && /[a-z]/.test(value) && /\d/.test(value);
    return ok ? null : { weakPassword: true };
};

const passwordMatchValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
    const password = group.get('password');
    const confirm = group.get('confirmPassword');
    if (!password || !confirm || password.disabled) return null;
    return password.value === confirm.value ? null : { passwordMismatch: true };
};

/**
 * Avatares estilo suave: fondo claro + iniciales oscuras del mismo tono, un color por rol.
 * (Iniciales con contraste mayor a 4.5:1 sobre su fondo.)
 */
type AvatarColors = { bg: string; fg: string; ring: string };
const AVATAR_BY_ROLE: Record<number, AvatarColors> = {
    [ROLES.ADMINISTRADOR]: { bg: '#dce6f4', fg: '#14284f', ring: '#1d4e89' }, // azul del sistema
    [ROLES.MEDICO]: { bg: '#d3efe9', fg: '#115e59', ring: '#0f766e' },        // verde azulado
    [ROLES.INVESTIGADOR]: { bg: '#e9e3fb', fg: '#5b21b6', ring: '#7c3aed' },  // violeta
};
const AVATAR_DEFAULT: AvatarColors = { bg: '#e2e8f0', fg: '#334155', ring: '#64748b' }; // otros roles: gris

/** Clases de una fila de la lista (Tailwind; se arman aqui porque llevan corchetes). */
const ITEM_BASE = 'flex w-full items-center gap-3 rounded-xl px-3 py-2.5 text-left transition';
const ITEM_SELECTED = 'bg-[#e0e9f5] shadow-[inset_3px_0_0_#1d4e89]';
const ITEM_IDLE = 'hover:bg-slate-50';

/**
 * Administracion de usuarios con diseño "lista + detalle":
 * a la izquierda la lista, a la derecha la ficha del usuario seleccionado
 * (o el formulario de nuevo usuario). No hay modal.
 */
@Component({
    selector: 'app-user',
    imports: [ReactiveFormsModule, DatePipe, PaginationComponent],
    templateUrl: './user.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserComponent implements OnInit {
    private fb = inject(FormBuilder);
    private userService = inject(UserService);
    private authService = inject(AuthService);

    readonly STATES = USER_STATES;
    readonly ROLES = ROLES;

    users = signal<User[]>([]);
    roles = signal<Role[]>([]);
    isLoading = signal<boolean>(true);
    loadError = signal<string | null>(null);
    isSaving = signal<boolean>(false);
    submitted = signal<boolean>(false);
    showPassword = signal<boolean>(false);
    search = signal<string>('');
    page = signal<number>(1);
    /** Usuarios por pagina (el usuario lo cambia con el selector de la paginacion) */
    pageSize = signal<number>(10);

    /** 'edit' = ficha del usuario seleccionado; 'create' = formulario de nuevo usuario */
    mode = signal<'edit' | 'create'>('edit');
    selectedId = signal<number | null>(null);

    selectedUser = computed(() => this.users().find((u) => u.cod_user === this.selectedId()) ?? null);
    currentUserId = computed(() => this.authService.user()?.cod_user ?? 0);
    isSelfSelected = computed(() => this.selectedId() === this.currentUserId());

    filteredUsers = computed(() => {
        const term = this.search().trim().toLowerCase();
        if (!term) return this.users();
        return this.users().filter((u) =>
            [u.username, u.name, u.first_name, u.email, u.name_role].some((v) => v?.toLowerCase().includes(term)),
        );
    });

    /** Solo los usuarios de la pagina actual */
    pagedUsers = computed(() => paginate(this.filteredUsers(), this.page(), this.pageSize()));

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

    ngOnInit(): void {
        this.loadData();
    }

    /** Carga usuarios y roles. keepId: usuario que debe quedar seleccionado despues. */
    loadData(keepId: number | null = this.selectedId()): void {
        this.isLoading.set(true);
        this.loadError.set(null);

        forkJoin({ users: this.userService.getUsers(), roles: this.userService.getRoles() }).subscribe({
            next: ({ users, roles }) => {
                this.users.set(users);
                this.roles.set(roles);
                this.isLoading.set(false);

                if (this.mode() === 'create') return;
                const target = users.find((u) => u.cod_user === keepId) ?? users[0];
                if (target) {
                    this.selectUser(target);
                    this.showPageOf(target.cod_user);
                }
            },
            error: (err: HttpErrorResponse) => {
                this.isLoading.set(false);
                this.loadError.set(
                    err.status === 403
                        ? 'No tienes permisos para administrar usuarios.'
                        : 'No se pudieron cargar los usuarios. Inténtalo nuevamente.',
                );
            },
        });
    }

    onSearch(value: string): void {
        this.search.set(value);
        this.page.set(1);
    }

    /** Cambia a la pagina donde esta el usuario (p. ej. el recien creado). */
    private showPageOf(codUser: number): void {
        const index = this.filteredUsers().findIndex((u) => u.cod_user === codUser);
        if (index >= 0) this.page.set(pageOfIndex(index, this.pageSize()));
    }

    itemClass(user: User): string {
        const selected = user.cod_user === this.selectedId() && this.mode() === 'edit';
        const inactive = user.state !== USER_STATES.ACTIVO ? ' opacity-60' : '';
        return `${ITEM_BASE} ${selected ? ITEM_SELECTED : ITEM_IDLE}${inactive}`;
    }

    // ------------------------------------------------------------------ seleccion y formulario

    selectUser(user: User): void {
        this.mode.set('edit');
        this.selectedId.set(user.cod_user);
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

    startCreate(): void {
        this.mode.set('create');
        this.selectedId.set(null);
        this.submitted.set(false);
        this.showPassword.set(false);
        this.userForm.reset();
        this.userForm.enable();
    }

    /** Descarta los cambios: vuelve a los datos guardados o sale de "nuevo usuario". */
    discard(): void {
        if (this.mode() === 'create') {
            this.mode.set('edit');
            const first = this.users()[0];
            if (first) this.selectUser(first);
            return;
        }
        const user = this.selectedUser();
        if (user) this.selectUser(user);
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
        const editingId = this.selectedId();

        const request$: Observable<ApiResponse<unknown>> = creating
            ? this.userService.createUser({ ...data, username: value.username.trim(), password: value.password })
            : this.userService.updateUser(editingId!, data);

        this.isSaving.set(true);
        request$.subscribe({
            next: (resp) => {
                this.isSaving.set(false);
                AlertUtils.toast('success', resp.message);
                const newId = (resp.data as { cod_user?: number } | undefined)?.cod_user ?? null;
                this.mode.set('edit');
                this.loadData(creating ? newId : editingId);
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
        );
        if (!confirmed) return;

        this.userService.changeState(user.cod_user, activate).subscribe({
            next: (resp) => {
                AlertUtils.toast('success', resp.message);
                this.loadData(user.cod_user);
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
        );
        if (!confirmed) return;

        this.userService.revokeSessions(user.cod_user).subscribe({
            next: (resp) => AlertUtils.toast('success', resp.message),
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
        );
        if (!confirmed) return;

        this.userService.unlock(user.cod_user).subscribe({
            next: (resp) => {
                AlertUtils.toast('success', resp.message);
                this.loadData(user.cod_user);
            },
            error: (err: HttpErrorResponse) => AlertUtils.toast('error', this.errorMessage(err)),
        });
    }

    /** "hace 5 min", "hace 3 h", "ayer", "hace 4 días" o la fecha si es antiguo */
    timeAgo(value: string | null): string {
        if (!value) return 'Nunca';
        const date = new Date(value);
        const minutes = Math.floor((Date.now() - date.getTime()) / 60000);
        if (minutes < 1) return 'Hace un momento';
        if (minutes < 60) return `Hace ${minutes} min`;
        const hours = Math.floor(minutes / 60);
        if (hours < 24) return `Hace ${hours} h`;
        const days = Math.floor(hours / 24);
        if (days === 1) return 'Ayer';
        if (days < 30) return `Hace ${days} días`;
        return date.toLocaleDateString('es-PE', { day: '2-digit', month: '2-digit', year: 'numeric' });
    }

    /** Colores del avatar segun el rol del usuario */
    avatar(user: Pick<User, 'cod_role'>): AvatarColors {
        return AVATAR_BY_ROLE[user.cod_role] ?? AVATAR_DEFAULT;
    }

    initials(user: Pick<User, 'name' | 'first_name'>): string {
        return `${user.name.charAt(0)}${user.first_name.charAt(0)}`.toUpperCase();
    }

    private errorMessage(err: HttpErrorResponse): string {
        if (err.status === 0) return 'No se pudo conectar con el servidor.';
        if (err.status === 403) return 'No tienes permisos para realizar esta acción.';
        return err.error?.message || 'Ocurrió un error. Inténtalo nuevamente.';
    }
}
