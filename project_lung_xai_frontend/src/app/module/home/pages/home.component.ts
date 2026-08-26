import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { AuthService } from '../../auth/services/auth.service';
import { HeaderSidebarComponent } from '../components/header-sidebar/header-sidebar.component';
import { SubtitleSidebarComponent } from '../components/header-subtitle/subtitle-sidebar.component';
import { RouterOutlet, RouterLinkWithHref } from '@angular/router';
import { SidebarmenuComponent } from '../../../shared/components/sidebarmenu/sidebarmenu.component';
import { NavBarComponent } from '../components/nav-bar/nav-bar.component';
import { IconsComponent } from '../../../shared/components/icons/icons.component';
import { HomeService } from '../service/home.service';
import { ResponseRoute } from '../interfaces/home.interface';
import { LoadingService } from '../../../core/services/loading.service';
import { GlobalLoaderComponent } from '../../../shared/components/global-loader/global-loader.component';
import { LogoutComponent } from '../components/logout/logout.component';

@Component({
    selector: 'app-home',
    imports: [
                HeaderSidebarComponent, 
                SubtitleSidebarComponent, 
                SidebarmenuComponent, 
                NavBarComponent, 
                RouterOutlet, 
                GlobalLoaderComponent,
                // RouterLinkWithHref,
                LogoutComponent
            ],
    templateUrl: './home.component.html',
    styleUrl: './home.component.css',
})
export class HomeComponent implements OnInit {
    public authService = inject(AuthService);
    private homeService = inject(HomeService);
    public loadingService = inject(LoadingService);
    public items = signal<ResponseRoute[]>([])

    ngOnInit(): void {
        this.getRoutes();

    }


    public getRoutes() {
        const user = this.authService.user();
        const codRole = user?.cod_role;

        if (!codRole) {
            return;
        }

        this.homeService.getRoutes(codRole).subscribe({
            next: (resp) => {
                const tree = this.buildRouteTree(resp);
                this.items.set(tree);
            },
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








