import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '@environments/environment';
import { map, Observable } from 'rxjs';
import { ApiResponse } from '../../user/interfaces/user.interface';
import { PermissionMatrix, SaveRoleRequest } from '../interfaces/permission.interface';

@Injectable({
    providedIn: 'root',
})
export class PermissionService {
    private http = inject(HttpClient);
    private url = `${environment.baseUrl}system/permissions`;

    getMatrix(): Observable<PermissionMatrix> {
        return this.http
            .get<ApiResponse<PermissionMatrix>>(this.url)
            .pipe(map((resp) => resp.data ?? { roles: [], routes: [], assignments: [] }));
    }

    /** Envia la lista COMPLETA de pantallas del rol */
    setRoleRoutes(codRole: number, routes: number[]): Observable<ApiResponse<unknown>> {
        return this.http.put<ApiResponse<unknown>>(`${this.url}/roles/${codRole}/routes`, { routes });
    }

    createRole(role: SaveRoleRequest): Observable<ApiResponse<{ cod_role: number }>> {
        return this.http.post<ApiResponse<{ cod_role: number }>>(`${this.url}/roles`, role);
    }

    updateRole(codRole: number, role: SaveRoleRequest): Observable<ApiResponse<unknown>> {
        return this.http.put<ApiResponse<unknown>>(`${this.url}/roles/${codRole}`, role);
    }

    setRoleState(codRole: number, active: boolean): Observable<ApiResponse<unknown>> {
        return this.http.patch<ApiResponse<unknown>>(`${this.url}/roles/${codRole}/state`, { active });
    }
}
