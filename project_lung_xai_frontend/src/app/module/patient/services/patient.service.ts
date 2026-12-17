import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '@environments/environment';
import { map, Observable, shareReplay } from 'rxjs';
import { ApiResponse } from '../../user/interfaces/user.interface';
import {
    CatalogItem,
    Patient,
    PatientCase,
    PatientCatalogs,
    PatientFilters,
    PatientPage,
    PatientPermissions,
    RiskAnswer,
    RiskFactor,
    SavePatientRequest,
} from '../interfaces/patient.interface';

@Injectable({
    providedIn: 'root',
})
export class PatientService {
    private http = inject(HttpClient);
    private url = `${environment.baseUrl}system/patients`;

    /** Busqueda y paginacion en el servidor */
    getPatients(filters: PatientFilters, page: number, pageSize: number): Observable<PatientPage> {
        let params = new HttpParams().set('page', page).set('page_size', pageSize);

        // Solo se envian los filtros con valor
        for (const [key, value] of Object.entries(filters)) {
            const text = String(value ?? '').trim();
            if (text) params = params.set(key, text);
        }

        return this.http
            .get<ApiResponse<PatientPage>>(this.url, { params })
            .pipe(map((resp) => resp.data ?? { items: [], total: 0, page, page_size: pageSize }));
    }

    getPatient(codPatient: number): Observable<Patient | null> {
        return this.http.get<ApiResponse<Patient>>(`${this.url}/${codPatient}`).pipe(map((resp) => resp.data ?? null));
    }

    createPatient(patient: SavePatientRequest): Observable<ApiResponse<{ cod_patient: number }>> {
        return this.http.post<ApiResponse<{ cod_patient: number }>>(this.url, patient);
    }

    updatePatient(codPatient: number, patient: SavePatientRequest): Observable<ApiResponse<null>> {
        return this.http.put<ApiResponse<null>>(`${this.url}/${codPatient}`, patient);
    }

    changeState(codPatient: number, active: boolean): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(`${this.url}/${codPatient}/state`, { active });
    }

    getPermissions(): Observable<PatientPermissions> {
        return this.http.get<ApiResponse<string[]>>(`${this.url}/permissions`).pipe(
            map((resp) => {
                const codes = resp.data ?? [];
                return {
                    edit: codes.includes('PATIENT_EDIT'),
                    risk: codes.includes('PATIENT_RISK'),
                    manage: codes.includes('PATIENT_MANAGE'),
                };
            }),
        );
    }

    /** Pacientes con los mismos apellidos y fecha de nacimiento */
    findDuplicates(data: Pick<SavePatientRequest, 'paternal_last_name' | 'maternal_last_name' | 'birth_date'>): Observable<Patient[]> {
        return this.http.post<ApiResponse<Patient[]>>(`${this.url}/duplicates`, data).pipe(map((resp) => resp.data ?? []));
    }

    getRiskFactors(codPatient: number): Observable<RiskFactor[]> {
        return this.http
            .get<ApiResponse<RiskFactor[]>>(`${this.url}/${codPatient}/risk-factors`)
            .pipe(map((resp) => resp.data ?? []));
    }

    saveRiskFactors(codPatient: number, factors: RiskAnswer[]): Observable<ApiResponse<null>> {
        return this.http.put<ApiResponse<null>>(`${this.url}/${codPatient}/risk-factors`, { factors });
    }

    /** Historial de casos del paciente (solo los que el usuario puede ver) */
    getCases(codPatient: number): Observable<PatientCase[]> {
        return this.http
            .get<ApiResponse<PatientCase[]>>(`${this.url}/${codPatient}/cases`)
            .pipe(map((resp) => resp.data ?? []));
    }

    // ------------------------------------------------------------------ catalogos

    /** Tipos de documento, tabaquismo y departamentos. Se piden una vez y se reutilizan. */
    private catalogs$?: Observable<PatientCatalogs>;

    getCatalogs(): Observable<PatientCatalogs> {
        this.catalogs$ ??= this.http.get<ApiResponse<PatientCatalogs>>(`${this.url}/catalogs`).pipe(
            map((resp) => resp.data ?? { document_types: [], smoking_statuses: [], departments: [] }),
            shareReplay(1),
        );
        return this.catalogs$;
    }

    getProvinces(codDepartment: string): Observable<CatalogItem[]> {
        return this.http
            .get<ApiResponse<CatalogItem[]>>(`${this.url}/ubigeo/departments/${codDepartment}/provinces`)
            .pipe(map((resp) => resp.data ?? []));
    }

    getDistricts(codProvince: string): Observable<CatalogItem[]> {
        return this.http
            .get<ApiResponse<CatalogItem[]>>(`${this.url}/ubigeo/provinces/${codProvince}/districts`)
            .pipe(map((resp) => resp.data ?? []));
    }
}
