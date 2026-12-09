import { computed, inject, Injectable, signal } from '@angular/core';
import { User } from '../interfaces/auth.interface';
import { HttpClient } from '@angular/common/http';
import { catchError, map, Observable, of, tap, throwError, timeout } from 'rxjs';
import { environment } from '@environments/environment';
import { authResponse, MfaSetupResponse, UserResponse } from '../interfaces/auth-response.interface';
import { rxResource } from '@angular/core/rxjs-interop';
import { HomeService } from '../../home/service/home.service';


type AuthStatus = 'checking' | 'authenticated' | 'not-authenticated';

@Injectable({
    providedIn: 'root',
})
export class AuthService {
    private _authStatus = signal<AuthStatus>('checking');
    private _user = signal<UserResponse | null>(null);
    private _token = signal<string | null>(typeof localStorage !== 'undefined' ? localStorage.getItem('token') : null);

    private http = inject(HttpClient);
    private homeService = inject(HomeService);
    private env = environment.baseUrl;

    checkStatusResource = rxResource({
        defaultValue: false,
        stream: () => this.checkStatus(),
    });

    authStatus = computed<AuthStatus>(() => {
        if (this._authStatus() === 'checking') return 'checking';


        if (this._user()) {
            return 'authenticated';
        }

        return 'not-authenticated';
    });

    user = computed<UserResponse | null>(() => this._user());

    /** Tiene contrasena temporal: hay que llevarlo a /change-password */
    mustChangePassword = computed(() => this._user()?.must_change_password === true);

    /** Su rol exige verificacion en dos pasos y aun no la configuro: hay que llevarlo a /mfa-setup */
    mustSetupMfa = computed(() => this._user()?.must_setup_mfa === true);

    /** Ruta a la que debe ir tras iniciar sesion (pasos obligatorios primero) */
    nextUrl(): string {
        if (this.mustChangePassword()) return '/change-password';
        if (this.mustSetupMfa()) return '/mfa-setup';
        return '/system';
    }
    token = computed<string | null>(() => this._token());

    public login(user: User): Observable<authResponse> {
        return this.http.post<authResponse>(`${this.env}system/auth/login`, user).pipe(
            tap((resp) => {
                if (resp.success === 1) {
                    this.handleAuthSuccess(resp);
                    return;
                }
                // 5: contrasena correcta, falta el codigo de verificacion (todavia no hay sesion)
                if (resp.success === 5) return;

                this.logout();
            }),
            catchError((err) => {
                this.logout();
                return throwError(() => err);
            })
        );
    }

    public recoverPassword(email: string): Observable<{ success: number; message: string; data?: any }> {
        return this.http.post<{ success: number; message: string; data?: any }>(
            `${this.env}system/auth/recover-password`,
            { email }
        );
    }

    /** Comprueba al abrir la pagina si el enlace sigue sirviendo (no se uso, no expiro) */
    public validateResetToken(token: string): Observable<{ success: number; message: string }> {
        return this.http.post<{ success: number; message: string }>(
            `${this.env}system/auth/reset-password/validate`,
            { token }
        );
    }

    public resetPassword(token: string, newPassword: string): Observable<{ success: number; message: string; data?: any }> {
        return this.http.post<{ success: number; message: string; data?: any }>(
            `${this.env}system/auth/reset-password`,
            { token, newPassword }
        );
    }



    /** Segundo paso del login: codigo de 6 digitos de la app o un codigo de recuperacion. */
    public verifyMfa(mfaToken: string, code: string): Observable<authResponse> {
        return this.http
            .post<authResponse>(`${this.env}system/auth/mfa/verify`, { mfaToken, code })
            .pipe(tap((resp) => resp.success === 1 && this.handleAuthSuccess(resp)));
    }

    /** Configurar MFA, paso 1: secreto y enlace otpauth:// para el QR */
    public mfaSetup(): Observable<MfaSetupResponse> {
        return this.http.post<MfaSetupResponse>(`${this.env}system/auth/mfa/setup`, {});
    }

    /** Configurar MFA, paso 2: confirma con un codigo. Devuelve sesion nueva y codigos de recuperacion. */
    public mfaEnable(code: string): Observable<authResponse> {
        return this.http
            .post<authResponse>(`${this.env}system/auth/mfa/enable`, { code })
            .pipe(tap((resp) => resp.success === 1 && this.handleAuthSuccess(resp)));
    }

    /** El usuario cambia su propia contrasena. Devuelve un token nuevo (el anterior deja de valer). */
    public changePassword(currentPassword: string, newPassword: string): Observable<authResponse> {
        return this.http
            .post<authResponse>(`${this.env}system/auth/change-password`, { currentPassword, newPassword })
            .pipe(tap((resp) => resp.success === 1 && this.handleAuthSuccess(resp)));
    }

    public checkStatus(): Observable<boolean> {
        const token = typeof localStorage !== 'undefined' ? localStorage.getItem('token') : null;

        if (!token) {
            this.logout();
            return of(false);
        }

        return this.http.get<authResponse>(`${this.env}system/auth/check-status`, {
            // headers: {
            //     'Authorization': `Bearer ${token}`
            // }
        }).pipe(
            map((resp) => resp.success === 1 && this.handleAuthSuccess(resp)),
            catchError((err) => this.handleAuthError(err))
        );
    }

    /**
     * Cierre de sesion iniciado por el usuario: avisa al backend (queda en la auditoria)
     * y luego borra la sesion local. Si el backend no responde, la sesion se cierra igual.
     */
    public signOut(): Observable<void> {
        return this.http.post(`${this.env}system/auth/logout`, {}).pipe(
            timeout(4000),
            catchError(() => of(null)),
            map(() => this.logout()),
        );
    }

    public logout(): void {
        // El menu (y los permisos que usa RoleRouteGuard) es del usuario que sale
        this.homeService.clearRoutes();
        this._token.set(null);
        this._user.set(null);
        this._authStatus.set('not-authenticated');
        if (typeof localStorage !== 'undefined') {

            localStorage.removeItem('token');
            localStorage.removeItem('cod_role');

        }


    }

    private handleAuthSuccess({ data }: authResponse) {
        this._user.set(data.user);
        this._authStatus.set('authenticated');
        this._token.set(data.token);

        if (typeof localStorage !== 'undefined') {
            localStorage.setItem('token', data.token);
            localStorage.setItem('cod_role', data.user.cod_role.toString());

        }
        return true;
    }

    private handleAuthError(error: any) {
        this.logout();
        return of(false);
    }
}
