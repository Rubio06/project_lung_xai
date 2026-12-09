import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { PermissionStore } from '../../state/permission.store';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';
import { RoleFormComponent } from '../role-form/role-form.component';
import { ROLES, roleColors } from '../../../../core/constants/roles';
import { roleInitials } from '../../utils/role-display.utils';

/**
 * Ficha del rol a la derecha: nuevo rol, editar nombre, pantallas por grupo y estado del rol.
 */
@Component({
    selector: 'app-role-detail',
    imports: [IconsComponent, RoleFormComponent],
    templateUrl: './role-detail.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block min-w-0 flex-1 basis-[420px]' },
    styles: `
        /* Al cambiar de rol, las tarjetas entran suavemente */
        .lx-fade-in { animation: lx-fade-in 0.3s ease-out both; }
        @keyframes lx-fade-in { from { opacity: 0; transform: translateY(6px); } }
        @media (prefers-reduced-motion: reduce) { .lx-fade-in { animation: none; } }
    `,
})
export class RoleDetailComponent {
    readonly store = inject(PermissionStore);
    readonly ADMIN = ROLES.ADMINISTRADOR;
    readonly roleColors = roleColors;
    readonly roleInitials = roleInitials;
}
