import { ChangeDetectionStrategy, Component, inject, OnInit } from '@angular/core';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { PermissionStore } from './state/permission.store';
import { RoleListComponent } from './components/role-list/role-list.component';
import { RoleDetailComponent } from './components/role-detail/role-detail.component';

/**
 * Roles y permisos con diseño "lista + detalle", como Usuarios:
 * roles a la izquierda (RoleListComponent) y la ficha del rol a la derecha (RoleDetailComponent).
 *
 * El estado (roles, pantallas, cambios sin guardar) vive en PermissionStore, que se provee aqui
 * para que la lista y la ficha compartan la misma instancia.
 */
@Component({
    selector: 'app-permission',
    imports: [PageHeaderComponent, RoleListComponent, RoleDetailComponent],
    providers: [PermissionStore],
    templateUrl: './permission.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PermissionComponent implements OnInit {
    readonly store = inject(PermissionStore);

    ngOnInit(): void {
        this.store.load();
    }
}
