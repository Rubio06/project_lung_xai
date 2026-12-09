import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { forkJoin } from 'rxjs';
import { UserService } from './services/user.service';
import { Role, User } from './interfaces/user.interface';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { UserListComponent } from './components/user-list/user-list.component';
import { UserDetailComponent } from './components/user-detail/user-detail.component';

/**
 * Administracion de usuarios con diseño "lista + detalle":
 * a la izquierda la lista (UserListComponent), a la derecha la ficha del usuario
 * seleccionado o el formulario de nuevo usuario (UserDetailComponent). No hay modal.
 *
 * Esta pagina solo carga los datos y sabe que usuario esta seleccionado.
 */
@Component({
    selector: 'app-user',
    imports: [PageHeaderComponent, UserListComponent, UserDetailComponent],
    templateUrl: './user.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserComponent implements OnInit {
    private userService = inject(UserService);

    users = signal<User[]>([]);
    roles = signal<Role[]>([]);
    isLoading = signal<boolean>(true);
    loadError = signal<string | null>(null);

    /** 'edit' = ficha del usuario seleccionado; 'create' = formulario de nuevo usuario */
    mode = signal<'edit' | 'create'>('edit');
    selectedId = signal<number | null>(null);

    selectedUser = computed(() => this.users().find((u) => u.cod_user === this.selectedId()) ?? null);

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
                this.selectedId.set(target?.cod_user ?? null);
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

    onSelect(user: User): void {
        this.mode.set('edit');
        this.selectedId.set(user.cod_user);
    }

    onCreate(): void {
        this.mode.set('create');
        this.selectedId.set(null);
    }

    onCancelCreate(): void {
        this.mode.set('edit');
        this.selectedId.set(this.users()[0]?.cod_user ?? null);
    }

    /** La ficha guardo o cambio algo: recargar y dejar seleccionado ese usuario */
    onChanged(keepId: number | null): void {
        this.mode.set('edit');
        this.loadData(keepId);
    }
}
