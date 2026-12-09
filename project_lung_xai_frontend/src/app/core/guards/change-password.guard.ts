import { inject } from '@angular/core';
import { Router, type CanMatchFn } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../module/auth/services/auth.service';

/** /change-password: solo con sesion iniciada y contrasena temporal pendiente de cambiar. */
export const ChangePasswordGuard: CanMatchFn = async () => {
    const authService = inject(AuthService);
    const router = inject(Router);

    const isAuthenticated = await firstValueFrom(authService.checkStatus());
    if (!isAuthenticated) return router.createUrlTree(['/auth/login']);

    return authService.mustChangePassword() ? true : router.createUrlTree(['/system']);
};
