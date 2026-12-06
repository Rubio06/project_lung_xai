import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter, map } from 'rxjs';
import { IconsComponent } from '../icons/icons.component';
import { ResponseRoute } from '../../../module/home/interfaces/home.interface';
import { SidebarService } from '../../../core/services/sidebar.service';

@Component({
    selector: 'app-sidebarmenu',
    imports: [RouterLink, RouterLinkActive, IconsComponent],
    templateUrl: './sidebarmenu.component.html',
    styleUrl: './sidebarmenu.component.css',
})
export class SidebarmenuComponent {
    private router = inject(Router);
    public sidebar = inject(SidebarService);

    items = input.required<ResponseRoute>();
    level = input<number>(0);

    /** Submenu abierto o cerrado */
    open = signal(false);

    hasChildren = computed(() => (this.items().children?.length ?? 0) > 0);

    routeSegments = computed(() => {
        const fullPath = this.items()?.full_path ?? this.items()?.route_path ?? '';
        const segments = fullPath
            .split('/')
            .map((segment) => segment.trim())
            .filter(Boolean);

        return ['/system', ...segments];
    });

    /** URL actual, se actualiza en cada navegacion */
    private currentUrl = toSignal(
        this.router.events.pipe(
            filter((e): e is NavigationEnd => e instanceof NavigationEnd),
            map((e) => e.urlAfterRedirects),
        ),
        { initialValue: this.router.url },
    );

    /** true si la pagina actual esta dentro de este submenu (ej. /system/prediction/new) */
    isBranchActive = computed(() => {
        const base = this.routeSegments().join('/'); // ej. "/system/prediction"
        const url = this.currentUrl().split('?')[0];
        return url === base || url.startsWith(base + '/');
    });

    constructor() {
        // Si entras a una pagina de un submenu, se abre solo
        effect(() => {
            if (this.hasChildren() && this.isBranchActive()) {
                this.open.set(true);
            }
        });
    }

    /** Click en una opcion con submenu */
    onParentClick(): void {
        // Si el sidebar esta colapsado (solo iconos), primero se expande y se abre el submenu
        if (this.sidebar.collapsed()) {
            this.sidebar.expand();
            this.open.set(true);
            return;
        }
        this.open.update((value) => !value);
    }
}
