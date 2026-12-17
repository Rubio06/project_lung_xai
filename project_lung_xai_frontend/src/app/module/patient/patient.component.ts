import { ChangeDetectionStrategy, Component, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { Subscription } from 'rxjs';
import { PatientService } from './services/patient.service';
import { Patient, PatientFilters, PatientPermissions } from './interfaces/patient.interface';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { PatientListComponent } from './components/patient-list/patient-list.component';
import { PatientDetailComponent } from './components/patient-detail/patient-detail.component';
import { AlertUtils } from '../../shared/utils/alerts.utils';

/**
 * Pacientes con diseño "lista + detalle" (igual que Usuarios):
 * a la izquierda la lista con busqueda y paginacion en el servidor (PatientListComponent),
 * a la derecha la ficha del paciente seleccionado o el formulario de nuevo paciente (PatientDetailComponent).
 */
@Component({
    selector: 'app-patient',
    imports: [PageHeaderComponent, PatientListComponent, PatientDetailComponent],
    templateUrl: './patient.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block' },
})
export class PatientComponent {
    private patientService = inject(PatientService);

    patients = signal<Patient[]>([]);
    total = signal(0);
    isLoading = signal(true);
    loadError = signal<string | null>(null);

    filters = signal<PatientFilters>({ search: '', state: 'ACT' });
    page = signal(1);
    pageSize = signal(10);

    /** 'edit' = ficha del paciente seleccionado; 'create' = formulario de nuevo paciente */
    mode = signal<'edit' | 'create'>('edit');
    selectedPatient = signal<Patient | null>(null);

    /** Hasta que responde el servidor, solo consulta */
    permissions = signal<PatientPermissions>({ edit: false, risk: false, manage: false });

    private listRequest?: Subscription;

    constructor() {
        this.patientService
            .getPermissions()
            .pipe(takeUntilDestroyed())
            .subscribe({
                next: (permissions) => this.permissions.set(permissions),
                error: () => AlertUtils.toast('error', 'No se pudieron cargar tus permisos: solo podrás consultar.'),
            });

        // Cada cambio de filtros o de pagina vuelve a pedir la lista al servidor
        effect(() => {
            const filters = this.filters();
            const page = this.page();
            const pageSize = this.pageSize();
            untracked(() => this.loadPage(filters, page, pageSize));
        });
    }

    loadPage(filters = this.filters(), page = this.page(), pageSize = this.pageSize()): void {
        this.listRequest?.unsubscribe(); // si el usuario sigue escribiendo, se descarta la peticion anterior
        this.isLoading.set(true);
        this.loadError.set(null);

        this.listRequest = this.patientService.getPatients(filters, page, pageSize).subscribe({
            next: (result) => {
                this.patients.set(result.items);
                this.total.set(result.total);
                this.isLoading.set(false);

                // Si no hay nadie seleccionado, se abre el primero de la pagina
                if (this.mode() === 'edit' && !this.selectedPatient()) {
                    this.selectedPatient.set(result.items[0] ?? null);
                }
            },
            error: (err: HttpErrorResponse) => {
                this.isLoading.set(false);
                this.loadError.set(
                    err.status === 403
                        ? 'No tienes permiso para ver pacientes.'
                        : 'No se pudieron cargar los pacientes. Inténtalo nuevamente.',
                );
            },
        });
    }

    onSelect(patient: Patient): void {
        this.mode.set('edit');
        this.selectedPatient.set(patient);
    }

    onCreate(): void {
        this.mode.set('create');
        this.selectedPatient.set(null);
    }

    onCancelCreate(): void {
        this.mode.set('edit');
        this.selectedPatient.set(this.patients()[0] ?? null);
    }

    /** La ficha guardo o cambio algo: recargar la lista y la ficha de ese paciente */
    onChanged(codPatient: number | null): void {
        this.mode.set('edit');
        this.loadPage();
        if (codPatient === null) return;

        this.patientService.getPatient(codPatient).subscribe({
            next: (patient) => this.selectedPatient.set(patient),
            error: () => AlertUtils.toast('error', 'No se pudo recargar la ficha del paciente.'),
        });
    }
}
