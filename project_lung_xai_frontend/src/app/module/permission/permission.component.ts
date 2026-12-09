import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { concatMap, from, toArray } from 'rxjs';
import { PermissionService } from './services/permission.service';
import { PermissionRole, PermissionRoute } from './interfaces/permission.interface';
import { MENU_GROUPS } from '../home/interfaces/menu-groups';
import { HomeService } from '../home/service/home.service';
import { AuthService } from '../auth/services/auth.service';
import { IconsComponent } from '../../shared/components/icons/icons.component';
import { AlertUtils } from '../../shared/utils/alerts.utils';
import { ROLES, roleColors, RoleColors, USER_STATES } from '../../core/constants/roles';

const ITEM_BASE = 'flex w-full items-center gap-3 rounded-xl px-3 py-2.5 text-left transition';
const ITEM_SELECTED = 'bg-[#e0e9f5] shadow-[inset_3px_0_0_#1d4e89]';
const ITEM_IDLE = 'hover:bg-slate-50';

/** Pantallas asignadas por rol: { cod_role: [cod_route, ...] } */
type Assignments = Record<number, number[]>;

interface MatrixRow {
    route: PermissionRoute;
    /** 0 = pantalla, 1 = subpantalla */
    depth: number;
}

interface MatrixGroup {
    label: string;
    rows: MatrixRow[];
}

@Component({
    selector: 'app-permission',
    imports: [IconsComponent, ReactiveFormsModule],
    templateUrl: './permission.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    styles: `
        /* Al cambiar de rol, las tarjetas entran suavemente */
        .lx-fade-in { animation: lx-fade-in 0.3s ease-out both; }
        @keyframes lx-fade-in { from { opacity: 0; transform: translateY(6px); } }
        @media (prefers-reduced-motion: reduce) { .lx-fade-in { animation: none; } }
    `,
})
export class PermissionComponent implements OnInit {
    private permissionService = inject(PermissionService);
    private homeService = inject(HomeService);
    private authService = inject(AuthService);
    private fb = inject(FormBuilder);

    readonly ADMIN = ROLES.ADMINISTRADOR;

    roles = signal<PermissionRole[]>([]);
    routes = signal<PermissionRoute[]>([]);
    private original = signal<Assignments>({});
    draft = signal<Assignments>({});

    selectedRoleId = signal<number | null>(null);

    /** view: ver/editar pantallas · create: nuevo rol · edit: editar nombre y descripcion */
    mode = signal<'view' | 'create' | 'edit'>('view');
    submitted = signal(false);
    isSavingRole = signal(false);

    roleForm = this.fb.nonNullable.group({
        name: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(50)]],
        description: ['', [Validators.maxLength(200)]],
        mfa_required: [false],
    });
    selectedRole = computed(() => this.roles().find((r) => r.cod_role === this.selectedRoleId()) ?? null);

    isLoading = signal(true);
    loadError = signal<string | null>(null);
    isSaving = signal(false);

    /** Filas agrupadas como en el menu lateral; cada subpantalla debajo de su pantalla */
    groups = computed<MatrixGroup[]>(() => {
        const all = this.routes();
        const roots = all.filter((r) => r.cod_route_parent === null);
        const rowsOf = (root: PermissionRoute): MatrixRow[] => [
            { route: root, depth: 0 },
            ...all.filter((r) => r.cod_route_parent === root.cod_route).map((r) => ({ route: r, depth: 1 })),
        ];

        const used = new Set<number>();
        const groups = MENU_GROUPS.map((g) => {
            const items = g.paths
                .map((path) => roots.find((r) => r.route_path === path))
                .filter((r): r is PermissionRoute => !!r);
            items.forEach((r) => used.add(r.cod_route));
            return { label: g.label, rows: items.flatMap(rowsOf) };
        }).filter((g) => g.rows.length > 0);

        const others = roots.filter((r) => !used.has(r.cod_route));
        if (others.length > 0) groups.push({ label: 'Otros', rows: others.flatMap(rowsOf) });
        return groups;
    });

    /** Roles con cambios sin guardar */
    changedRoles = computed(() => this.roles().filter((role) => this.diff(role.cod_role) > 0));

    changeCount = computed(() => this.roles().reduce((total, role) => total + this.diff(role.cod_role), 0));

    ngOnInit(): void {
        this.load();
    }

    load(selectId: number | null = null): void {
        this.isLoading.set(true);
        this.loadError.set(null);

        this.permissionService.getMatrix().subscribe({
            next: (matrix) => {
                const assignments: Assignments = {};
                matrix.roles.forEach((r) => (assignments[r.cod_role] = []));
                matrix.assignments.forEach((a) => (assignments[a.cod_role] ??= []).push(a.cod_route));

                this.roles.set(matrix.roles);
                this.routes.set(matrix.routes);
                this.original.set(assignments);
                this.draft.set(structuredClone(assignments));
                if (selectId !== null) {
                    this.selectedRoleId.set(selectId);
                } else if (!matrix.roles.some((r) => r.cod_role === this.selectedRoleId())) {
                    this.selectedRoleId.set(matrix.roles[0]?.cod_role ?? null);
                }
                this.isLoading.set(false);
            },
            error: (err: HttpErrorResponse) => {
                this.loadError.set(err.error?.message ?? 'No se pudieron cargar los permisos.');
                this.isLoading.set(false);
            },
        });
    }

    isChecked(codRole: number, route: PermissionRoute): boolean {
        return this.draft()[codRole]?.includes(route.cod_route) ?? false;
    }

    /** Las pantallas de administracion son fijas: siempre del Administrador y de nadie mas */
    isLocked(route: PermissionRoute): boolean {
        return route.admin_only;
    }

    isChanged(codRole: number, route: PermissionRoute): boolean {
        const before = this.original()[codRole]?.includes(route.cod_route) ?? false;
        return before !== this.isChecked(codRole, route);
    }

    toggle(codRole: number, route: PermissionRoute): void {
        if (this.isLocked(route) || this.isSaving() || this.isRoleInactive(codRole)) return;

        const checked = this.isChecked(codRole, route);
        const children = this.routes().filter((r) => r.cod_route_parent === route.cod_route).map((r) => r.cod_route);

        this.draft.update((draft) => {
            let ids = new Set(draft[codRole] ?? []);
            if (checked) {
                // Quitar una pantalla quita tambien sus subpantallas
                ids.delete(route.cod_route);
                children.forEach((id) => ids.delete(id));
            } else {
                // Dar una subpantalla da tambien su pantalla padre
                ids.add(route.cod_route);
                if (route.cod_route_parent !== null) ids.add(route.cod_route_parent);
            }
            return { ...draft, [codRole]: [...ids] };
        });
    }

    selectRole(codRole: number): void {
        this.mode.set('view');
        this.selectedRoleId.set(codRole);
    }

    itemClass(role: PermissionRole): string {
        const selected = role.cod_role === this.selectedRoleId() && this.mode() !== 'create';
        const inactive = role.state !== USER_STATES.ACTIVO ? ' opacity-60' : '';
        return `${ITEM_BASE} ${selected ? ITEM_SELECTED : ITEM_IDLE}${inactive}`;
    }

    isRoleInactive(codRole: number): boolean {
        return this.roles().find((r) => r.cod_role === codRole)?.state !== USER_STATES.ACTIVO;
    }

    // ------------------------------------------------------------------ crear / editar / activar roles

    startCreate(): void {
        this.roleForm.reset({ name: '', description: '', mfa_required: false });
        this.submitted.set(false);
        this.mode.set('create');
    }

    startEdit(role: PermissionRole): void {
        this.roleForm.reset({ name: role.name, description: role.description ?? '', mfa_required: role.mfa_required });
        this.submitted.set(false);
        this.mode.set('edit');
    }

    cancelForm(): void {
        this.mode.set('view');
    }

    isInvalid(field: 'name' | 'description'): boolean {
        const control = this.roleForm.controls[field];
        return control.invalid && (control.touched || this.submitted());
    }

    saveRole(): void {
        this.submitted.set(true);
        if (this.roleForm.invalid || this.isSavingRole()) {
            this.roleForm.markAllAsTouched();
            return;
        }

        const { name, description, mfa_required } = this.roleForm.getRawValue();
        const body = { name: name.trim(), description: description.trim() || null, mfa_required };
        const editingId = this.mode() === 'edit' ? this.selectedRoleId() : null;

        this.isSavingRole.set(true);
        const request = editingId !== null
            ? this.permissionService.updateRole(editingId, body)
            : this.permissionService.createRole(body);

        request.subscribe({
            next: (resp) => {
                this.isSavingRole.set(false);
                AlertUtils.toast('success', resp.message);
                this.mode.set('view');
                const newId = (resp.data as { cod_role?: number } | undefined)?.cod_role ?? editingId;
                this.load(newId);
            },
            error: (err: HttpErrorResponse) => {
                this.isSavingRole.set(false);
                AlertUtils.toast('error', err.error?.message ?? 'No se pudo guardar el rol.');
            },
        });
    }

    async toggleRoleState(role: PermissionRole): Promise<void> {
        const activate = role.state !== USER_STATES.ACTIVO;
        const confirmed = await AlertUtils.confirm(
            activate ? '¿Activar rol?' : '¿Desactivar rol?',
            activate
                ? `El rol ${role.name} podrá volver a asignarse a usuarios.`
                : `El rol ${role.name} dejará de poder asignarse a usuarios. Sus pantallas se conservan por si lo vuelves a activar.`,
            activate ? 'Sí, activar' : 'Sí, desactivar',
            'Cancelar',
        );
        if (!confirmed) return;

        this.permissionService.setRoleState(role.cod_role, activate).subscribe({
            next: (resp) => {
                AlertUtils.toast('success', resp.message);
                this.load(role.cod_role);
            },
            error: (err: HttpErrorResponse) => AlertUtils.toast('error', err.error?.message ?? 'No se pudo cambiar el estado del rol.'),
        });
    }

    hasChanges(codRole: number): boolean {
        return this.diff(codRole) > 0;
    }

    /** Marcadas / total de un grupo para el rol */
    groupCount(codRole: number, group: MatrixGroup): string {
        const checked = group.rows.filter((row) => this.isChecked(codRole, row.route)).length;
        return `${checked}/${group.rows.length}`;
    }

    /** ¿Se puede usar "Todas / Ninguna" en este grupo? (no si todo es fijo) */
    groupEditable(group: MatrixGroup): boolean {
        return group.rows.some((row) => !this.isLocked(row.route));
    }

    groupAllChecked(codRole: number, group: MatrixGroup): boolean {
        return group.rows.filter((row) => !this.isLocked(row.route)).every((row) => this.isChecked(codRole, row.route));
    }

    /** Marca o desmarca todas las pantallas editables de un grupo */
    setGroup(codRole: number, group: MatrixGroup, value: boolean): void {
        if (this.isSaving()) return;
        const ids = group.rows.filter((row) => !this.isLocked(row.route)).map((row) => row.route.cod_route);
        this.draft.update((draft) => {
            const set = new Set(draft[codRole] ?? []);
            ids.forEach((id) => (value ? set.add(id) : set.delete(id)));
            return { ...draft, [codRole]: [...set] };
        });
    }

    roleColors(codRole: number): RoleColors {
        return roleColors(codRole);
    }

    roleInitials(name: string): string {
        return name
            .split(/\s+/)
            .filter(Boolean)
            .slice(0, 2)
            .map((w) => w.charAt(0))
            .join('')
            .toUpperCase();
    }

    countFor(codRole: number): number {
        return this.draft()[codRole]?.length ?? 0;
    }

    discard(): void {
        this.draft.set(structuredClone(this.original()));
    }

    save(): void {
        const changed = this.changedRoles();
        if (changed.length === 0 || this.isSaving()) return;

        this.isSaving.set(true);
        // Uno tras otro: si uno falla, los anteriores ya quedaron guardados y se recarga lo real
        from(changed)
            .pipe(
                concatMap((role) => this.permissionService.setRoleRoutes(role.cod_role, this.draft()[role.cod_role] ?? [])),
                toArray(),
            )
            .subscribe({
                next: () => {
                    this.isSaving.set(false);
                    AlertUtils.toast('success', changed.length === 1
                        ? `Permisos de ${changed[0].name} actualizados.`
                        : `Permisos de ${changed.length} roles actualizados.`);
                    this.afterSave(changed);
                },
                error: (err: HttpErrorResponse) => {
                    this.isSaving.set(false);
                    AlertUtils.toast('error', err.error?.message ?? 'No se pudieron guardar los permisos.');
                    this.load();
                },
            });
    }

    private afterSave(changed: PermissionRole[]): void {
        this.load();
        // Si cambiaron las pantallas de mi propio rol, el menu lateral se actualiza al momento
        const myRole = this.authService.user()?.cod_role;
        if (myRole && changed.some((r) => r.cod_role === myRole)) {
            this.homeService.getRoutes(myRole).subscribe();
        }
    }

    /** Numero de celdas distintas a lo guardado para un rol */
    private diff(codRole: number): number {
        const before = new Set(this.original()[codRole] ?? []);
        const after = new Set(this.draft()[codRole] ?? []);
        let count = 0;
        after.forEach((id) => !before.has(id) && count++);
        before.forEach((id) => !after.has(id) && count++);
        return count;
    }
}
