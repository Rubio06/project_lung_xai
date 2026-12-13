import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { PageHeaderComponent } from '../page-header/page-header.component';

/**
 * Pagina provisional para los modulos que aun no estan construidos.
 * El texto sale de "data" de la ruta (home.routes.ts):
 *   { path: 'cases', component: ComingSoonComponent, data: { section: 'Diagnóstico', title: 'Casos', description: '...' } }
 */
@Component({
    selector: 'app-coming-soon',
    imports: [PageHeaderComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
        <div class="flex flex-col gap-5 p-1 text-[#0f1e3d] md:p-3">
            <app-page-header [section]="data['section'] ?? ''" [heading]="data['title'] ?? 'Módulo'"
                [description]="data['description'] ?? ''">
                <svg pageIcon class="h-7 w-7" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                    <rect x="3" y="4" width="18" height="16" rx="2" /><path d="M3 9h18M8 14h8M8 17h5" />
                </svg>
            </app-page-header>

            <section class="flex flex-col items-center gap-3 rounded-2xl border border-dashed border-slate-300 bg-white px-6 py-14 text-center">
                <span class="flex h-14 w-14 items-center justify-center rounded-2xl bg-[#e0e9f5] text-[#1d4e89]">
                    <svg class="h-7 w-7" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                        <circle cx="12" cy="12" r="9" /><path d="M12 7v5l3 2" />
                    </svg>
                </span>
                <h2 class="text-lg font-bold">Módulo en construcción</h2>
                <p class="max-w-md text-sm text-slate-600">
                    Esta sección estará disponible próximamente. Mientras tanto puedes usar los demás módulos del menú.
                </p>
            </section>
        </div>
    `,
})
export class ComingSoonComponent {
    readonly data = inject(ActivatedRoute).snapshot.data;
}
