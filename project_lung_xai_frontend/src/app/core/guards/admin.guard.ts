import { inject } from '@angular/core';
import { Router, type CanMatchFn } from '@angular/router';
import { AuthService } from '../../module/auth/services/auth.service';
import { ROLES } from '../constants/roles';

/**
 * Solo deja entrar a las pantallas de administracion al rol Administrador.
 * Es una ayuda de navegacion: la seguridad real esta en el backend
 * (politica "AdministradorActivo" en /system/users).
 * Se ejecuta despues de HomeGuard, que ya cargo el usuario.
 */
export const AdminGuard: CanMatchFn = () => {
    const authService = inject(AuthService);
    const router = inject(Router);

    if (authService.user()?.cod_role === ROLES.ADMINISTRADOR) {
        return true;
    }

    return router.createUrlTree(['/system/dashboard']);
};
