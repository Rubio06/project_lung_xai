import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { environment } from '@environments/environment';
import { ResponseRoute } from '../interfaces/home.interface';
import { catchError, finalize, Observable, of, tap } from 'rxjs';

@Injectable({
    providedIn: 'root',
})
export class HomeService {
    private http = inject(HttpClient);
    private env = environment.baseUrl;


    // Estado centralizado de las rutas del menú
    private _routes = signal<ResponseRoute[]>([]);
    private _isLoading = signal<boolean>(false);
    private _error = signal<string | null>(null);

    routes = this._routes.asReadonly();
    isLoading = this._isLoading.asReadonly();
    error = this._error.asReadonly();

    public getRoutes(cod_role: number) {
        this._isLoading.set(true);
        this._error.set(null);

        return this.http
            .get<ResponseRoute[]>(`${this.env}system/home/get-routes`, {
                params: { cod_role: cod_role },
            })
            .pipe(
                tap((routes) => this._routes.set(routes)),
                catchError((err) => {
                    this._error.set('No se pudieron cargar las rutas del menú');
                    this._routes.set([]);
                    console.error('Error al obtener rutas:', err);
                    return of([]);
                }),
                finalize(() => this._isLoading.set(false))
            );
    }

    /** Rutas del rol: las ya cargadas o, si aun no hay, las pide al backend (lo usa RoleRouteGuard). */
    public ensureRoutes(cod_role: number): Observable<ResponseRoute[]> {
        const loaded = this._routes();
        return loaded.length > 0 ? of(loaded) : this.getRoutes(cod_role);
    }

    clearRoutes() {
        this._routes.set([]);
    }

}
