/**
 * Devuelve solo los elementos de la pagina pedida (paginas empiezan en 1).
 * Se usa junto con <app-pagination>.
 *
 *   pagedUsers = computed(() => paginate(this.filteredUsers(), this.page(), 8));
 */
export function paginate<T>(items: readonly T[], page: number, pageSize: number): T[] {
    const size = Math.max(1, pageSize);
    const totalPages = Math.max(1, Math.ceil(items.length / size));
    const current = Math.min(Math.max(1, page), totalPages);
    const start = (current - 1) * size;
    return items.slice(start, start + size);
}

/** Pagina (empezando en 1) en la que esta el elemento de la posicion index. */
export function pageOfIndex(index: number, pageSize: number): number {
    return index < 0 ? 1 : Math.floor(index / Math.max(1, pageSize)) + 1;
}
