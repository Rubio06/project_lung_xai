import { inject } from '@angular/core';
import { Router, type CanMatchFn } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../module/auth/services/auth.service';

/** /mfa-setup: solo con sesion iniciada y si su rol exige MFA y aun no lo configuro. */
export const MfaSetupGuard: CanMatchFn = async () => {
    const authService = inject(AuthService);
    const router = inject(Router);

    const isAuthenticated = await firstValueFrom(authService.checkStatus());
    if (!isAuthenticated) return router.createUrlTree(['/auth/login']);

    // La contrasena temporal va primero
    if (authService.mustChangePassword()) return router.createUrlTree(['/change-password']);
    return authService.mustSetupMfa() ? true : router.createUrlTree(['/system']);
};
