import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '@environments/environment';
import { map, Observable } from 'rxjs';
import { ApiResponse } from '../../user/interfaces/user.interface';
import { AuditFilters, AuditPage } from '../interfaces/audit.interface';

@Injectable({
    providedIn: 'root',
})
export class AuditService {
    private http = inject(HttpClient);
    private url = `${environment.baseUrl}system/audit`;

    getEvents(filters: AuditFilters, page: number, pageSize: number): Observable<AuditPage> {
        let params = new HttpParams().set('page', page).set('page_size', pageSize);

        // Solo se envian los filtros con valor
        for (const [key, value] of Object.entries(filters)) {
            const text = String(value ?? '').trim();
            if (text) params = params.set(key, text);
        }

        return this.http
            .get<ApiResponse<AuditPage>>(this.url, { params })
            .pipe(map((resp) => resp.data ?? { items: [], total: 0, page, page_size: pageSize }));
    }
}
