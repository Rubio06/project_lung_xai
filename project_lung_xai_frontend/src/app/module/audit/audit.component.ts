import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, of, Subject, switchMap, timer } from 'rxjs';
import { AuditService } from './services/audit.service';
import {
    AUDIT_ACTIONS,
    AUDIT_CATEGORIES,
    AuditCategory,
    AuditEvent,
    AuditFilters,
    AuditPage,
} from './interfaces/audit.interface';
import { PaginationComponent } from '../../shared/components/pagination/pagination.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';

const ACTION_ICONS: Record<string, string> = {
    LOGIN_OK: 'M15 3h4a2 2 0 012 2v14a2 2 0 01-2 2h-4M10 17l5-5-5-5M15 12H3',
    LOGIN_FALLIDO: 'M12 9v4m0 4h.01M10.3 3.9L1.8 18a2 2 0 001.7 3h17a2 2 0 001.7-3L13.7 3.9a2 2 0 00-3.4 0z',
    LOGOUT: 'M9 21H5a2 2 0 01-2-2V5a2 2 0 012-2h4M16 17l5-5-5-5M21 12H9',
    RECUPERACION_SOLICITADA: 'M4 6h16v12H4zM4 7l8 6 8-6',
    PASSWORD_RESTABLECIDA: 'M15 7a4 4 0 11-3.9 5H3v3h3v3h3v-3h2.1A4 4 0 0115 7z',
    PASSWORD_CAMBIADA: 'M15 7a4 4 0 11-3.9 5H3v3h3v3h3v-3h2.1A4 4 0 0115 7z',
    ACCESO_DENEGADO: 'M12 3L4 6v6c0 4.5 3.4 8.3 8 9 4.6-.7 8-4.5 8-9V6l-8-3zM9.5 9.5l5 5M14.5 9.5l-5 5',
    USUARIO_CREADO: 'M15 19a6 6 0 00-12 0M9 11a4 4 0 100-8 4 4 0 000 8zM19 8v6M16 11h6',
    USUARIO_EDITADO: 'M12 20h9M16.5 3.5a2.1 2.1 0 013 3L7 19l-4 1 1-4 12.5-12.5z',
    USUARIO_ACTIVADO: 'M12 2v10M18.4 6.6a9 9 0 11-12.8 0',
    USUARIO_DESACTIVADO: 'M12 2v10M18.4 6.6a9 9 0 11-12.8 0',
    ENLACE_PASSWORD_ENVIADO: 'M22 2L11 13M22 2l-7 20-4-9-9-4 20-7z',
    CUENTA_BLOQUEADA: 'M5 11h14v10H5zM8 11V7a4 4 0 018 0v4M12 15v2',
    MFA_ACTIVADO: 'M8 2.5h8a2 2 0 012 2v15a2 2 0 01-2 2H8a2 2 0 01-2-2v-15a2 2 0 012-2zM10.5 18.5h3M9.5 10.5l2 2 3.5-4',
    MFA_FALLIDO: 'M8 2.5h8a2 2 0 012 2v15a2 2 0 01-2 2H8a2 2 0 01-2-2v-15a2 2 0 012-2zM10.5 18.5h3M10 8.5l4 4M14 8.5l-4 4',
    MFA_RECUPERACION_USADA: 'M7.5 11a4.5 4.5 0 110 9 4.5 4.5 0 010-9zM10.7 12.3l9.8-9.8M17 6l3 3',
    MFA_RESTABLECIDO: 'M3 12a9 9 0 103-6.7L3 8M3 3v5h5',
    USUARIO_DESBLOQUEADO: 'M5 11h14v10H5zM8 11V7a4 4 0 017.8-1.3',
    PERMISOS_ACTUALIZADOS: 'M15 7a2 2 0 012 2m4 0a6 6 0 01-7.7 5.7L11 17H9v2H7v2H4a1 1 0 01-1-1v-2.6a1 1 0 01.3-.7l6-6A6 6 0 1121 9z',
    ROL_CREADO: 'M12 3L4 6v6c0 4.5 3.4 8.3 8 9 4.6-.7 8-4.5 8-9V6l-8-3zM12 9v6M9 12h6',
    ROL_EDITADO: 'M12 20h9M16.5 3.5a2.1 2.1 0 013 3L7 19l-4 1 1-4 12.5-12.5z',
    ROL_ACTIVADO: 'M12 2v10M18.4 6.6a9 9 0 11-12.8 0',
    ROL_DESACTIVADO: 'M12 2v10M18.4 6.6a9 9 0 11-12.8 0',
    SESIONES_CERRADAS: 'M9 21H5a2 2 0 01-2-2V5a2 2 0 012-2h4M16 17l5-5-5-5M21 12H9',
    USUARIO_ELIMINADO: 'M15 19a6 6 0 00-12 0M9 11a4 4 0 100-8 4 4 0 000 8zM16 11h6',
    PACIENTE_CREADO: 'M15 19a6 6 0 00-12 0M9 11a4 4 0 100-8 4 4 0 000 8zM19 8v6M16 11h6',
    PACIENTE_EDITADO: 'M12 20h9M16.5 3.5a2.1 2.1 0 013 3L7 19l-4 1 1-4 12.5-12.5z',
    PACIENTE_ACTIVADO: 'M12 2v10M18.4 6.6a9 9 0 11-12.8 0',
    PACIENTE_DESACTIVADO: 'M12 2v10M18.4 6.6a9 9 0 11-12.8 0',
    PACIENTE_FACTORES: 'M12 20h9M16.5 3.5a2.1 2.1 0 013 3L7 19l-4 1 1-4 12.5-12.5z',
};

const EMPTY_FILTERS: AuditFilters = {
    search: '',
    category: '',
    action: '',
    success: '',
    date_from: '',
    date_to: '',
};

@Component({
    selector: 'app-audit',
    imports: [DatePipe, PaginationComponent, PageHeaderComponent],
    templateUrl: './audit.component.html',
    styles: `
        /* Entrada suave de las filas al cargar */
        .lx-audit-row { animation: lx-row-in 0.35s ease-out both; }
        @keyframes lx-row-in { from { opacity: 0; transform: translateY(4px); } }

        /* Barra de carga que recorre el borde superior */
        .lx-audit-loading { animation: lx-loading 1.1s ease-in-out infinite; }
        @keyframes lx-loading { from { transform: translateX(-100%); } to { transform: translateX(300%); } }

        @media (prefers-reduced-motion: reduce) {
            .lx-audit-row, .lx-audit-loading { animation: none; }
        }
    `,
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditComponent implements OnInit {
    private auditService = inject(AuditService);
    private destroyRef = inject(DestroyRef);

    readonly categories = AUDIT_CATEGORIES;

    filters = signal<AuditFilters>({ ...EMPTY_FILTERS });
    page = signal(1);
    pageSize = signal(20);

    events = signal<AuditEvent[]>([]);
    total = signal(0);
    isLoading = signal(false);
    loadError = signal<string | null>(null);
    expandedId = signal<number | null>(null);

    /** Acciones del select: solo las de la categoria elegida */
    actions = computed(() => {
        const category = this.filters().category;
        return category ? AUDIT_ACTIONS.filter((a) => a.category === category) : AUDIT_ACTIONS;
    });

    /** Cuantos filtros hay aplicados (las dos fechas cuentan como uno) */
    activeFilterCount = computed(() => {
        const f = this.filters();
        return [f.search.trim(), f.category, f.action, f.success, f.date_from || f.date_to].filter(Boolean).length;
    });

    hasFilters = computed(() => Object.values(this.filters()).some((v) => v !== ''));

    /** Cada peticion pasa por aqui (valor = espera en ms) */
    private load$ = new Subject<number>();

    ngOnInit(): void {
        this.load$
            .pipe(
                // timer: espera para la busqueda mientras se escribe; switchMap descarta respuestas viejas
                switchMap((delay) =>
                    timer(delay).pipe(
                        switchMap(() => this.auditService.getEvents(this.filters(), this.page(), this.pageSize())),
                        catchError((err: HttpErrorResponse) => {
                            this.loadError.set(err.error?.message ?? 'No se pudo cargar la auditoría.');
                            return of<AuditPage | null>(null);
                        }),
                    ),
                ),
                takeUntilDestroyed(this.destroyRef),
            )
            .subscribe((result) => {
                this.isLoading.set(false);
                if (!result) return;
                this.events.set(result.items);
                this.total.set(result.total);
            });

        this.reload();
    }

    reload(delay = 0): void {
        this.isLoading.set(true);
        this.loadError.set(null);
        this.load$.next(delay);
    }

    setFilter<K extends keyof AuditFilters>(key: K, value: AuditFilters[K]): void {
        this.filters.update((f) => {
            const next = { ...f, [key]: value };
            // Si la accion elegida no pertenece a la nueva categoria, se limpia
            if (key === 'category' && next.action && !AUDIT_ACTIONS.some((a) => a.value === next.action && a.category === value)) {
                next.action = '';
            }
            return next;
        });
        this.page.set(1);
        this.reload(key === 'search' ? 350 : 0);
    }

    clearFilters(): void {
        this.filters.set({ ...EMPTY_FILTERS });
        this.page.set(1);
        this.reload();
    }

    changePage(page: number): void {
        this.page.set(page);
        this.reload();
    }

    changePageSize(size: number): void {
        this.pageSize.set(size);
        this.page.set(1);
        this.reload();
    }

    toggle(id: number): void {
        this.expandedId.update((current) => (current === id ? null : id));
    }

    actionLabel(action: string): string {
        return AUDIT_ACTIONS.find((a) => a.value === action)?.label ?? action;
    }

    /** Boton de filtro rapido: azul del sistema cuando esta activo */
    chipClass(active: boolean): string {
        const base = 'inline-flex h-8 items-center gap-1.5 rounded-full px-3.5 text-[13px] font-semibold transition';
        return active
            ? `${base} bg-[#1d4e89] text-white shadow-sm shadow-[#1d4e89]/25`
            : `${base} bg-white text-[#14284f] ring-1 ring-[#c7d5ea] hover:bg-[#e0e9f5]`;
    }

    categoryClass(category: AuditCategory): string {
        if (category === 'ACCESO') return 'bg-[#e0e9f5] text-[#14284f]';
        if (category === 'PERMISOS') return 'bg-[#d3efe9] text-[#115e59]';
        if (category === 'PACIENTES') return 'bg-[#fdebd8] text-[#8a3a0c]';
        return 'bg-[#ede7fb] text-[#5b21b6]';
    }

    /** Icono de cada accion (trazos SVG de 24x24) */
    actionIcon(action: string): string {
        return ACTION_ICONS[action] ?? 'M12 8v4m0 4h.01M12 3a9 9 0 100 18 9 9 0 000-18z';
    }

    initials(username: string | null): string {
        return (username ?? '?').replace(/[^a-zA-Z0-9]/g, '').slice(0, 2).toUpperCase() || '?';
    }

    /**
     * Cambios de una edicion. El backend los escribe como
     * "Usuario x · Campo: antes → despues; Campo: antes → despues".
     */
    changes(e: AuditEvent): { field: string; before: string; after: string }[] {
        if ((e.action !== 'USUARIO_EDITADO' && e.action !== 'ROL_EDITADO') || !e.detail) return [];
        const body = e.detail.split(' · ').slice(1).join(' · ');
        return body
            .split('; ')
            .map((part) => /^([^:]+):\s*(.*?)\s*→\s*(.*)$/.exec(part))
            .filter((m): m is RegExpExecArray => m !== null)
            .map((m) => ({ field: m[1], before: m[2] || '(vacío)', after: m[3] || '(vacío)' }));
    }

    /** Primera parte del detalle, ej. "Usuario patologo02" */
    subject(e: AuditEvent): string {
        return e.detail?.split(' · ')[0] ?? '';
    }

    /** Navegador legible a partir del user-agent */
    browser(userAgent: string | null): string {
        if (!userAgent) return '—';
        if (/Edg\//.test(userAgent)) return 'Edge';
        if (/OPR\//.test(userAgent)) return 'Opera';
        if (/Chrome\//.test(userAgent)) return 'Chrome';
        if (/Firefox\//.test(userAgent)) return 'Firefox';
        if (/Safari\//.test(userAgent)) return 'Safari';
        return userAgent.split(' ')[0];
    }
}
