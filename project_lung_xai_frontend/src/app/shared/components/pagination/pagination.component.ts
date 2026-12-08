import { ChangeDetectionStrategy, Component, computed, effect, input, model } from '@angular/core';

/** Elemento de la barra de paginas: un numero o "..." */
type PageItem = { type: 'page'; value: number } | { type: 'gap'; key: string };

/**
 * Paginacion reutilizable.
 *
 * Uso:
 *   <app-pagination [total]="lista().length" [(pageSize)]="porPagina" [(page)]="pagina" />
 *
 * - total:           cantidad total de elementos (ya filtrados).
 * - pageSize:        elementos por pagina (10 por defecto). Bidireccional con [(pageSize)]:
 *                    el usuario lo cambia con el selector "Mostrar".
 * - pageSizeOptions: opciones del selector (por defecto 5, 10, 20, 50). Con una sola, se oculta.
 * - page:            pagina actual, empezando en 1. Bidireccional con [(page)].
 * - itemLabel: palabra para el texto "Mostrando 1–8 de 23 {itemLabel}".
 * - compact:   version reducida (solo flechas y "2 / 5"), para paneles angostos.
 *
 * Para recortar la lista usa paginate() de shared/utils/pagination.utils.ts.
 * Si la pagina actual queda fuera de rango (p. ej. al filtrar), se corrige sola.
 */
@Component({
    selector: 'app-pagination',
    imports: [],
    templateUrl: './pagination.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaginationComponent {
    total = input.required<number>();
    pageSize = model<number>(10);
    pageSizeOptions = input<number[]>([5, 10, 20, 50]);
    itemLabel = input<string>('registros');
    compact = input<boolean>(false);
    page = model<number>(1);

    totalPages = computed(() => Math.max(1, Math.ceil(this.total() / Math.max(1, this.pageSize()))));

    from = computed(() => (this.total() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1));
    to = computed(() => Math.min(this.page() * this.pageSize(), this.total()));

    /** Numeros a mostrar: siempre la primera, la ultima y dos vecinas de la actual. */
    items = computed<PageItem[]>(() => {
        const totalPages = this.totalPages();
        const current = this.page();
        const pages = new Set([1, totalPages, current - 1, current, current + 1]);
        const sorted = [...pages].filter((p) => p >= 1 && p <= totalPages).sort((a, b) => a - b);

        const result: PageItem[] = [];
        sorted.forEach((p, i) => {
            if (i > 0 && p - sorted[i - 1] > 1) result.push({ type: 'gap', key: `gap-${p}` });
            result.push({ type: 'page', value: p });
        });
        return result;
    });

    constructor() {
        // Si al filtrar hay menos paginas, vuelve a la ultima valida
        effect(() => {
            const totalPages = this.totalPages();
            if (this.page() > totalPages) this.page.set(totalPages);
            if (this.page() < 1) this.page.set(1);
        });
    }

    pageClass(value: number): string {
        const base = 'h-9 min-w-9 rounded-lg px-2 font-semibold transition';
        return value === this.page()
            ? `${base} bg-[#1d4e89] text-white`
            : `${base} text-[#1d4e89] hover:bg-[#e0e9f5]`;
    }

    /** Al cambiar cuantos se muestran, vuelve a la primera pagina. */
    changePageSize(value: string | number): void {
        const size = Number(value);
        if (!Number.isFinite(size) || size < 1) return;
        this.pageSize.set(size);
        this.page.set(1);
    }

    goTo(page: number): void {
        const target = Math.min(Math.max(1, page), this.totalPages());
        if (target !== this.page()) this.page.set(target);
    }
}
