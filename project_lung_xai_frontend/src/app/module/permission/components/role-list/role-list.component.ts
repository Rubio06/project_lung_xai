import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { PermissionRole } from '../../interfaces/permission.interface';
import { PermissionStore } from '../../state/permission.store';
import { roleColors, USER_STATES } from '../../../../core/constants/roles';
import { roleInitials } from '../../utils/role-display.utils';

const ITEM_BASE = 'flex w-full items-center gap-3 rounded-xl px-3 py-2.5 text-left transition';
const ITEM_SELECTED = 'bg-[#e0e9f5] shadow-[inset_3px_0_0_#1d4e89]';
const ITEM_IDLE = 'hover:bg-slate-50';

/** Lista de roles a la izquierda: cuantas pantallas tiene cada uno y si tiene cambios sin guardar */
@Component({
    selector: 'app-role-list',
    templateUrl: './role-list.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block w-full self-start lg:w-[340px] lg:shrink-0' },
})
export class RoleListComponent {
    readonly store = inject(PermissionStore);
    readonly roleColors = roleColors;
    readonly roleInitials = roleInitials;

    itemClass(role: PermissionRole): string {
        const selected = role.cod_role === this.store.selectedRoleId() && this.store.mode() !== 'create';
        const inactive = role.state !== USER_STATES.ACTIVO ? ' opacity-60' : '';
        return `${ITEM_BASE} ${selected ? ITEM_SELECTED : ITEM_IDLE}${inactive}`;
    }
}
