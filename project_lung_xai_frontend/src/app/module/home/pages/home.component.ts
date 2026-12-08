import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { AuthService } from '../../auth/services/auth.service';
import { HeaderSidebarComponent } from '../components/header-sidebar/header-sidebar.component';
import { RouterOutlet, RouterLinkWithHref } from '@angular/router';
import { SidebarmenuComponent } from '../../../shared/components/sidebarmenu/sidebarmenu.component';
import { NavBarComponent } from '../components/nav-bar/nav-bar.component';
import { IconsComponent } from '../../../shared/components/icons/icons.component';
import { HomeService } from '../service/home.service';
import { ResponseRoute } from '../interfaces/home.interface';
import { groupMenu } from '../interfaces/menu-groups';
import { LoadingService } from '../../../core/services/loading.service';
import { SidebarService } from '../../../core/services/sidebar.service';
import { GlobalLoaderComponent } from '../../../shared/components/global-loader/global-loader.component';

@Component({
    selector: 'app-home',
    imports: [
                HeaderSidebarComponent,
                SidebarmenuComponent,
                NavBarComponent,
                RouterOutlet,
                GlobalLoaderComponent,
                IconsComponent,
            ],
    templateUrl: './home.component.html',
    styleUrl: './home.component.css',
})
export class HomeComponent implements OnInit {
    public authService = inject(AuthService);
    private homeService = inject(HomeService);
    public loadingService = inject(LoadingService);
    public sidebar = inject(SidebarService);
    /** Menu en arbol. Sale del estado de HomeService: si otra pantalla recarga las rutas
     *  (ej. "Roles y permisos" al cambiar las del propio rol), el menu se actualiza solo. */
    public items = computed(() => this.buildRouteTree(this.homeService.routes()));

    /** Modulos del menu repartidos por grupo (ver interfaces/menu-groups.ts) */
    public menuGroups = computed(() => groupMenu(this.items()));

    ngOnInit(): void {
        this.getRoutes();
    }


    public getRoutes() {
        const user = this.authService.user();

        console.log("los datos son " + JSON.stringify(user))
        const codRole = user?.cod_role;

        if (!codRole) {
            return;
        }

        this.homeService.getRoutes(codRole).subscribe({
            error: (err) => {
                console.error('Error al obtener las rutas', err);
            },
        });
    }

    private buildRouteTree(routes: ResponseRoute[]): ResponseRoute[] {
        const map = new Map<number, ResponseRoute>();
        const tree: ResponseRoute[] = [];

        routes.forEach(route => {
            map.set(route.cod_route, { ...route, children: [] });
        });

        routes.forEach(route => {
            const node = map.get(route.cod_route)!;

            if (route.cod_route_parent === null) {
                node.full_path = node.route_path; // raíz: el path completo es el propio
                tree.push(node);
            } else {
                const parent = map.get(route.cod_route_parent!);

                if (parent) {
                    // el path completo del hijo = path completo del padre + el propio segmento
                    node.full_path = `${parent.full_path}/${node.route_path}`;

                    parent.children!.push(node);
                } else {
                    node.full_path = node.route_path;
                    tree.push(node);
                }
            }
        });

        return tree;
    }

}








