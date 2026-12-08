import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '@environments/environment';
import { map, Observable } from 'rxjs';
import {
    ApiResponse,
    CreateUserRequest,
    Role,
    UpdateUserRequest,
    User,
} from '../interfaces/user.interface';

@Injectable({
    providedIn: 'root',
})
export class UserService {
    private http = inject(HttpClient);
    private url = `${environment.baseUrl}system/users`;

    getUsers(): Observable<User[]> {
        return this.http.get<ApiResponse<User[]>>(this.url).pipe(map((resp) => resp.data ?? []));
    }

    getRoles(): Observable<Role[]> {
        return this.http.get<ApiResponse<Role[]>>(`${this.url}/roles`).pipe(map((resp) => resp.data ?? []));
    }

    createUser(user: CreateUserRequest): Observable<ApiResponse<{ cod_user: number }>> {
        return this.http.post<ApiResponse<{ cod_user: number }>>(this.url, user);
    }

    updateUser(codUser: number, user: UpdateUserRequest): Observable<ApiResponse<null>> {
        return this.http.put<ApiResponse<null>>(`${this.url}/${codUser}`, user);
    }

    changeState(codUser: number, active: boolean): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(`${this.url}/${codUser}/state`, { active });
    }

    /** Quita el bloqueo por intentos fallidos */
    unlock(cod_user: number): Observable<ApiResponse<unknown>> {
        return this.http.post<ApiResponse<unknown>>(`${this.url}/${cod_user}/unlock`, {});
    }

    /** Restablece la verificacion en dos pasos (perdio el celular). Cierra sus sesiones. */
    resetMfa(cod_user: number): Observable<ApiResponse<unknown>> {
        return this.http.post<ApiResponse<unknown>>(`${this.url}/${cod_user}/reset-mfa`, {});
    }

    /** Cierra todas las sesiones abiertas del usuario (invalida sus tokens) */
    revokeSessions(cod_user: number): Observable<ApiResponse<unknown>> {
        return this.http.post<ApiResponse<unknown>>(`${this.url}/${cod_user}/revoke-sessions`, {});
    }

    sendPasswordReset(codUser: number): Observable<ApiResponse<null>> {
        return this.http.post<ApiResponse<null>>(`${this.url}/${codUser}/send-reset`, {});
    }
}
