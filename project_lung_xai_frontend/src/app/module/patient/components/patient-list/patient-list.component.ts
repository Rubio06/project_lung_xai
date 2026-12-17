import { ChangeDetectionStrategy, Component, DestroyRef, inject, input, model, output, signal } from '@angular/core';
import { Patient, PatientFilters } from '../../interfaces/patient.interface';
import { USER_STATES } from '../../../../core/constants/roles';
import { PaginationComponent } from '../../../../shared/components/pagination/pagination.component';
import { patientAge, patientAvatar, patientDocument, patientFullName, patientInitials } from '../../utils/patient-display.utils';

/** Clases de una fila de la lista (Tailwind; se arman aqui porque llevan corchetes). */
const ITEM_BASE = 'flex w-full items-center gap-3 rounded-xl px-3 py-2.5 text-left transition';
const ITEM_SELECTED = 'bg-[#e0e9f5] shadow-[inset_3px_0_0_#1d4e89]';
const ITEM_IDLE = 'hover:bg-slate-50';

/** Espera tras la ultima tecla antes de buscar en el servidor */
const SEARCH_DEBOUNCE_MS = 350;

/**
 * Lista de pacientes: buscador, filtro de estado, filas y paginacion.
 * La busqueda y la paginacion se hacen en el servidor: este componente solo cambia
 * los filtros (bidireccionales) y el padre vuelve a pedir la pagina.
 */
@Component({
    selector: 'app-patient-list',
    imports: [PaginationComponent],
    templateUrl: './patient-list.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block w-full lg:w-[400px] lg:shrink-0' },
})
export class PatientListComponent {
    patients = input.required<Patient[]>();
    total = input(0);
    selectedId = input<number | null>(null);
    /** true mientras se llena el formulario de "nuevo paciente" */
    creating = input(false);
    /** El rol puede registrar pacientes */
    canCreate = input(false);
    isLoading = input(false);
    loadError = input<string | null>(null);

    filters = model.required<PatientFilters>();
    page = model(1);
    pageSize = model(10);

    select = output<Patient>();
    create = output<void>();
    retry = output<void>();

    readonly STATES = USER_STATES;
    readonly age = patientAge;
    readonly avatar = patientAvatar;
    readonly initials = patientInitials;
    readonly fullName = patientFullName;
    readonly document = patientDocument;

    /** Texto escrito en el buscador (se aplica al filtro con un pequeño retraso) */
    searchText = signal('');
    private searchTimer: ReturnType<typeof setTimeout> | null = null;

    constructor() {
        inject(DestroyRef).onDestroy(() => this.clearTimer());
    }

    onSearch(value: string): void {
        this.searchText.set(value);
        this.clearTimer();
        this.searchTimer = setTimeout(() => this.applyFilters({ search: value.trim() }), SEARCH_DEBOUNCE_MS);
    }

    onState(value: string): void {
        this.applyFilters({ state: value as PatientFilters['state'] });
    }

    private applyFilters(change: Partial<PatientFilters>): void {
        this.filters.update((f) => ({ ...f, ...change }));
        this.page.set(1);
    }

    private clearTimer(): void {
        if (this.searchTimer) clearTimeout(this.searchTimer);
        this.searchTimer = null;
    }

    itemClass(patient: Patient): string {
        const selected = patient.cod_patient === this.selectedId() && !this.creating();
        const inactive = patient.state !== USER_STATES.ACTIVO ? ' opacity-60' : '';
        return `${ITEM_BASE} ${selected ? ITEM_SELECTED : ITEM_IDLE}${inactive}`;
    }
}
