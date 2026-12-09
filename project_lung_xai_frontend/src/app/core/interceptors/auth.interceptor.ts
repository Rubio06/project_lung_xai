import { HttpErrorResponse, HttpHandlerFn, HttpRequest } from '@angular/common/http';
import { catchError, finalize, throwError } from 'rxjs';
import { AuthService } from '../../module/auth/services/auth.service';
import { inject } from '@angular/core';
import { LoadingService } from '../services/loading.service';
import { AlertUtils } from '../../shared/utils/alerts.utils';
import { Router } from '@angular/router';

export function authInterceptor(req: HttpRequest<unknown>, next: HttpHandlerFn) {
    const authService = inject(AuthService);
    const loadingService = inject(LoadingService);
    const token = authService.token();
    const alertUtils = AlertUtils;
    const router = inject(Router);

    const newReq = req.clone({
        headers: req.headers.append('Authorization', `Bearer ${token}`),
    });

    loadingService.show();
    return next(newReq).pipe(
        catchError((err: HttpErrorResponse) => {
            // 403 con success 4: la contrasena es temporal y hay que cambiarla primero
            if (err.status === 403 && err.error?.success === 4) {
                router.navigate(['/change-password']);
            }
            // 403 con success 6: su rol exige verificacion en dos pasos y aun no la configuro
            if (err.status === 403 && err.error?.success === 6) {
                router.navigate(['/mfa-setup']);
            }
            if (err.status === 401 && authService.authStatus() === 'authenticated') {
                authService.logout();
                alertUtils.sessionExpired().then((result) => {
                    if (result) {
                        router.navigate(['/auth/login']);
                    }
                });
            }
            return throwError(() => err);
        }),
        finalize(() => loadingService.hide()),
    );

    //     async confirmLogout(): Promise<void> {
    //     const confirmed = await this.alertUtils.confirm(
    //         '¿Cerrar sesión?',
    //         '¿Está seguro de que desea cerrar sesión?',
    //         'Sí, cerrar sesión',
    //         'Cancelar'
    //     );

    //     if (!confirmed) {
    //         return;
    //     }

    //     this.authService.logout();
    //     this.router.navigate(['/auth/login']);
    // }
}
