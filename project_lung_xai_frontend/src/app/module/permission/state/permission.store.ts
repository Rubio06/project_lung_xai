import { computed, inject, Injectable, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { concatMap, from, toArray } from 'rxjs';
import { PermissionService } from '../services/permission.service';
import { PermissionRole, PermissionRoute } from '../interfaces/permission.interface';
import { MENU_GROUPS } from '../../home/interfaces/menu-groups';
import { HomeService } from '../../home/service/home.service';
import { AuthService } from '../../auth/services/auth.service';
import { AlertUtils } from '../../../shared/utils/alerts.utils';
import { USER_STATES } from '../../../core/constants/roles';

/** Pantallas asignadas por rol: { cod_role: [cod_route, ...] } */
type Assignments = Record<number, number[]>;

export interface MatrixRow {
    route: PermissionRoute;
    /** 0 = pantalla, 1 = subpantalla */
    depth: number;
}

export interface MatrixGroup {
    label: string;
    rows: MatrixRow[];
}

/**
 * Estado de la pagina Roles y permisos, compartido por la lista de roles y la ficha del rol:
 * roles, pantallas, cambios sin guardar (draft) y rol seleccionado.
 *
 * No es global: se provee en PermissionComponent, asi que nace y muere con la pagina.
 */
@Injectable()
export class PermissionStore {
    private permissionService = inject(PermissionService);
    private homeService = inject(HomeService);
    private authService = inject(AuthService);

    roles = signal<PermissionRole[]>([]);
    routes = signal<PermissionRoute[]>([]);
    private original = signal<Assignments>({});
    private draft = signal<Assignments>({});

    selectedRoleId = signal<number | null>(null);
    selectedRole = computed(() => this.roles().find((r) => r.cod_role === this.selectedRoleId()) ?? null);

    /** view: ver/editar pantallas · create: nuevo rol · edit: editar nombre y descripcion */
    mode = signal<'view' | 'create' | 'edit'>('view');

    isLoading = signal(true);
    loadError = signal<string | null>(null);
    /** Guardando las pantallas de los roles */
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

    // ------------------------------------------------------------------ carga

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

    // ------------------------------------------------------------------ seleccion y modo

    selectRole(codRole: number): void {
        this.mode.set('view');
        this.selectedRoleId.set(codRole);
    }

    startCreate(): void {
        this.mode.set('create');
    }

    startEdit(): void {
        this.mode.set('edit');
    }

    cancelForm(): void {
        this.mode.set('view');
    }

    /** Se creo o edito un rol: volver a la vista y recargar dejandolo seleccionado */
    roleSaved(codRole: number | null): void {
        this.mode.set('view');
        this.load(codRole);
    }

    isRoleInactive(codRole: number): boolean {
        return this.roles().find((r) => r.cod_role === codRole)?.state !== USER_STATES.ACTIVO;
    }

    // ------------------------------------------------------------------ pantallas del rol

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

    hasChanges(codRole: number): boolean {
        return this.diff(codRole) > 0;
    }

    countFor(codRole: number): number {
        return this.draft()[codRole]?.length ?? 0;
    }

    toggle(codRole: number, route: PermissionRoute): void {
        if (this.isLocked(route) || this.isSaving() || this.isRoleInactive(codRole)) return;

        const checked = this.isChecked(codRole, route);
        const children = this.routes().filter((r) => r.cod_route_parent === route.cod_route).map((r) => r.cod_route);

        this.draft.update((draft) => {
            const ids = new Set(draft[codRole] ?? []);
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

    discard(): void {
        this.draft.set(structuredClone(this.original()));
    }

    /** Guarda las pantallas de todos los roles con cambios */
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

    // ------------------------------------------------------------------ estado del rol

    async toggleRoleState(role: PermissionRole): Promise<void> {
        const activate = role.state !== USER_STATES.ACTIVO;
        const confirmed = await AlertUtils.confirm(
            activate ? '¿Activar rol?' : '¿Desactivar rol?',
            activate
                ? `El rol ${role.name} podrá volver a asignarse a usuarios.`
                : `El rol ${role.name} dejará de poder asignarse a usuarios. Sus pantallas se conservan por si lo vuelves a activar.`,
            activate ? 'Sí, activar' : 'Sí, desactivar',
            'Cancelar',
            activate ? 'success' : 'danger',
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
