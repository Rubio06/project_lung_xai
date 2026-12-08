import { inject } from '@angular/core';
import { Router, type CanMatchFn } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../module/auth/services/auth.service';
import { HomeService } from '../../module/home/service/home.service';

/**
 * Solo deja entrar a una pantalla si el rol del usuario la tiene asignada
 * en "Roles y permisos" (ROLE_ROUTE). Compara el path de la ruta de Angular
 * con ROUTE_SYSTEM.route_path.
 *
 * Es una ayuda de navegacion (evita que se escriba la URL a mano): la seguridad real
 * de los datos esta en el backend ([RequireRoute("...")] en cada controlador).
 * Se ejecuta despues de HomeGuard, que ya cargo el usuario.
 */
export const RoleRouteGuard: CanMatchFn = async (route) => {
    const authService = inject(AuthService);
    const homeService = inject(HomeService);
    const router = inject(Router);

    const codRole = authService.user()?.cod_role;
    if (!codRole) return router.createUrlTree(['/auth/login']);

    const routes = await firstValueFrom(homeService.ensureRoutes(codRole));
    if (routes.some((r) => r.route_path === route.path)) return true;

    // Sin permiso: a la primera pantalla raiz que si tenga (o a la portada vacia)
    const first = routes.find((r) => r.cod_route_parent === null);
    return router.createUrlTree(first ? ['/system', first.route_path] : ['/system']);
};
