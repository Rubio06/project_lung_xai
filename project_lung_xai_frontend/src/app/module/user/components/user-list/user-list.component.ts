import { ChangeDetectionStrategy, Component, computed, effect, input, output, signal, untracked } from '@angular/core';
import { DatePipe } from '@angular/common';
import { User } from '../../interfaces/user.interface';
import { USER_STATES } from '../../../../core/constants/roles';
import { pageOfIndex, paginate } from '../../../../shared/utils/pagination.utils';
import { PaginationComponent } from '../../../../shared/components/pagination/pagination.component';
import { timeAgo, userAvatar, userInitials } from '../../utils/user-display.utils';

/** Clases de una fila de la lista (Tailwind; se arman aqui porque llevan corchetes). */
const ITEM_BASE = 'flex w-full items-center gap-3 rounded-xl px-3 py-2.5 text-left transition';
const ITEM_SELECTED = 'bg-[#e0e9f5] shadow-[inset_3px_0_0_#1d4e89]';
const ITEM_IDLE = 'hover:bg-slate-50';

/**
 * Lista de usuarios: buscador, filas y paginacion.
 * No llama al backend: muestra lo que recibe y avisa al padre que usuario se eligio.
 */
@Component({
    selector: 'app-user-list',
    imports: [DatePipe, PaginationComponent],
    templateUrl: './user-list.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block w-full lg:w-[400px] lg:shrink-0' },
})
export class UserListComponent {
    users = input.required<User[]>();
    selectedId = input<number | null>(null);
    /** true mientras se llena el formulario de "nuevo usuario" */
    creating = input(false);
    isLoading = input(false);
    loadError = input<string | null>(null);

    select = output<User>();
    create = output<void>();
    retry = output<void>();

    readonly STATES = USER_STATES;
    readonly timeAgo = timeAgo;
    readonly avatar = userAvatar;
    readonly initials = userInitials;

    search = signal('');
    page = signal(1);
    /** Usuarios por pagina (el usuario lo cambia con el selector de la paginacion) */
    pageSize = signal(10);

    filteredUsers = computed(() => {
        const term = this.search().trim().toLowerCase();
        if (!term) return this.users();
        return this.users().filter((u) =>
            [u.username, u.name, u.first_name, u.email, u.name_role].some((v) => v?.toLowerCase().includes(term)),
        );
    });

    /** Solo los usuarios de la pagina actual */
    pagedUsers = computed(() => paginate(this.filteredUsers(), this.page(), this.pageSize()));

    constructor() {
        // Cuando cambia el seleccionado (p. ej. el recien creado), ir a la pagina donde esta
        effect(() => {
            const id = this.selectedId();
            if (id === null) return;
            untracked(() => {
                const index = this.filteredUsers().findIndex((u) => u.cod_user === id);
                if (index >= 0) this.page.set(pageOfIndex(index, this.pageSize()));
            });
        });
    }

    onSearch(value: string): void {
        this.search.set(value);
        this.page.set(1);
    }

    itemClass(user: User): string {
        const selected = user.cod_user === this.selectedId() && !this.creating();
        const inactive = user.state !== USER_STATES.ACTIVO ? ' opacity-60' : '';
        return `${ITEM_BASE} ${selected ? ITEM_SELECTED : ITEM_IDLE}${inactive}`;
    }
}
