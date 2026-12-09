import { Component, DestroyRef, ElementRef, HostListener, computed, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';
import { AuthService } from '../../../auth/services/auth.service';
import { AlertUtils } from '../../../../shared/utils/alerts.utils';
import { environment } from '@environments/environment';
import { ResponseRoute } from '../../interfaces/home.interface';
import { MENU_GROUPS } from '../../interfaces/menu-groups';

// Nombre de cada rol (cod_role de ROLE_USER)
const ROLES: Record<number, string> = {
    1: 'Administrador',
    2: 'Médico Patólogo',
    3: 'Investigador',
};

@Component({
    selector: 'app-nav-bar',
    imports: [IconsComponent, RouterLink],
    templateUrl: './nav-bar.component.html',
    styleUrl: './nav-bar.component.css',
})
export class NavBarComponent {
    private authService = inject(AuthService);
    private router = inject(Router);
    private host = inject(ElementRef<HTMLElement>);
    private env = environment.baseUrl;

    /** Menu del usuario (viene de la BD, el mismo que arma el sidebar) */
    routes = input<ResponseRoute[]>([]);

    user = this.authService.user;

    /** Menu desplegable abierto: el del usuario, el de notificaciones o ninguno */
    openMenu = signal<'user' | 'notif' | null>(null);
    menuOpen = computed(() => this.openMenu() === 'user');
    notifOpen = computed(() => this.openMenu() === 'notif');

    /** Notificaciones (todavia no hay backend: lista vacia) */
    notifications = signal<{ title: string; time: string }[]>([]);

    /** Pantalla completa activa */
    fullscreen = signal(!!document.fullscreenElement);

    /** Hora actual, se actualiza cada 30 s. Ej: "19:07" */
    private now = signal(new Date());
    time = computed(() =>
        new Intl.DateTimeFormat('es-PE', { hour: '2-digit', minute: '2-digit', hour12: false }).format(this.now()),
    );

    constructor() {
        const timer = setInterval(() => this.now.set(new Date()), 30_000);
        inject(DestroyRef).onDestroy(() => clearInterval(timer));
    }

    fullName = computed(() => `${this.user()?.name ?? ''} ${this.user()?.first_name ?? ''}`.trim());

    roleName = computed(() => ROLES[this.user()?.cod_role ?? 0] ?? '');

    /** Iniciales para el avatar cuando no hay foto. Ej: "Enoc Rubio" -> "ER" */
    initials = computed(() => {
        const first = this.user()?.name?.trim().charAt(0) ?? '';
        const last = this.user()?.first_name?.trim().charAt(0) ?? '';
        return (first + last).toUpperCase() || '?';
    });

    // ---------- Pagina actual ----------

    private currentUrl = toSignal(
        this.router.events.pipe(
            filter((e): e is NavigationEnd => e instanceof NavigationEnd),
            map((e) => e.urlAfterRedirects),
        ),
        { initialValue: this.router.url },
    );

    /** Rutas del menu que corresponden a la URL actual. Ej: /system/prediction/new -> [Prediccion, Nueva Prediccion] */
    private trail = computed<ResponseRoute[]>(() => {
        const segments = this.currentUrl().split('?')[0].split('/').filter(Boolean).slice(1); // quita "system"
        const trail: ResponseRoute[] = [];
        let level = this.routes();

        for (const segment of segments) {
            const match = level.find((r) => r.route_path === segment);
            if (!match) break;
            trail.push(match);
            level = match.children ?? [];
        }
        return trail;
    });

    /** Icono del modulo actual (el del primer nivel del menu) */
    pageIcon = computed(() => this.trail()[0]?.icon_name || 'dasboard');

    /** Titulo grande: la opcion mas profunda en la que estas */
    pageTitle = computed(() => this.trail().at(-1)?.route_name ?? 'Inicio');

    /** Ruta de navegacion sobre el titulo: grupo del menu + opciones padre */
    breadcrumb = computed<string[]>(() => {
        const trail = this.trail();
        const root = trail[0]?.route_path;
        const group = MENU_GROUPS.find((g) => root && g.paths.includes(root))?.label;
        const parents = trail.slice(0, -1).map((r) => r.route_name);
        return ['LungXAI', ...(group ? [group] : []), ...parents];
    });

    /** Fecha de hoy, corta. Ej: "Dom, 6 dic" */
    today = (() => {
        const text = new Intl.DateTimeFormat('es-PE', { weekday: 'short', day: 'numeric', month: 'short' })
            .format(new Date())
            .replace(/\./g, '');
        return text.charAt(0).toUpperCase() + text.slice(1);
    })();

    online = computed(() => this.user()?.state === 'ACT');

    fotoUrl = computed(() => {
        const photoUrl = this.user()?.photo_url;
        return photoUrl ? `${this.env}${photoUrl}` : null;
    });

    toggleMenu(): void {
        this.openMenu.update((open) => (open === 'user' ? null : 'user'));
    }

    toggleNotif(): void {
        this.openMenu.update((open) => (open === 'notif' ? null : 'notif'));
    }

    closeMenus(): void {
        this.openMenu.set(null);
    }

    async toggleFullscreen(): Promise<void> {
        if (document.fullscreenElement) {
            await document.exitFullscreen();
        } else {
            await document.documentElement.requestFullscreen();
        }
    }

    /** Mantiene el icono correcto aunque se salga con la tecla Esc o F11 */
    @HostListener('document:fullscreenchange')
    onFullscreenChange(): void {
        this.fullscreen.set(!!document.fullscreenElement);
    }

    /** Cierra los menus al hacer click fuera de ellos */
    @HostListener('document:click', ['$event'])
    onDocumentClick(event: MouseEvent): void {
        if (this.openMenu() && !this.host.nativeElement.contains(event.target as Node)) {
            this.closeMenus();
        }
    }

    /** Cierra los menus con la tecla Escape */
    @HostListener('document:keydown.escape')
    onEscape(): void {
        this.closeMenus();
    }

    async confirmLogout(): Promise<void> {
        this.closeMenus();

        const confirmed = await AlertUtils.confirm(
            '¿Cerrar sesión?',
            '¿Está seguro de que desea cerrar sesión?',
            'Sí, cerrar sesión',
            'Cancelar',
            'danger',
        );

        if (!confirmed) {
            return;
        }

        this.authService.signOut().subscribe(() => this.router.navigate(['/auth/login']));
    }
}
