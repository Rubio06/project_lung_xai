import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, output, signal, untracked } from '@angular/core';
import { Subscription } from 'rxjs';
import { PatientCase } from '../../interfaces/patient.interface';
import { PatientService } from '../../services/patient.service';

/** Orden del flujo de un caso (CASE_STATUS.sort_order, sin ANU) */
const STEPS = ['REG', 'IMG', 'ANA', 'REV', 'VAL', 'ENT'];

/**
 * Historial de casos de un paciente (solo lectura).
 * El backend decide que casos ve cada usuario y cuando se muestra el diagnostico.
 */
@Component({
    selector: 'app-patient-cases',
    imports: [DatePipe],
    templateUrl: './patient-cases.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block' },
})
export class PatientCasesComponent {
    private patientService = inject(PatientService);

    codPatient = input.required<number>();
    /** Casos cargados (null mientras carga): la ficha los usa para el contador y la identidad protegida */
    loaded = output<PatientCase[] | null>();

    readonly STEPS = STEPS;

    cases = signal<PatientCase[]>([]);
    isLoading = signal(true);
    loadError = signal(false);

    constructor() {
        effect((onCleanup) => {
            const codPatient = this.codPatient();
            // Al cambiar de paciente se cancela la peticion anterior: nunca se mezclan casos de dos personas
            const request = untracked(() => this.load(codPatient));
            onCleanup(() => request.unsubscribe());
        });
    }

    load(codPatient = this.codPatient()): Subscription {
        this.cases.set([]);
        this.loaded.emit(null);
        this.isLoading.set(true);
        this.loadError.set(false);

        return this.patientService.getCases(codPatient).subscribe({
            next: (cases) => {
                this.cases.set(cases);
                this.loaded.emit(cases);
                this.isLoading.set(false);
            },
            error: () => {
                this.loadError.set(true);
                this.isLoading.set(false);
            },
        });
    }

    /** Paso actual (1 a 6), o 0 si el caso esta anulado */
    step(item: PatientCase): number {
        return STEPS.indexOf(item.cod_status) + 1;
    }

    statusClass(item: PatientCase): string {
        if (item.cod_status === 'ENT') return 'bg-green-100 text-green-800';
        if (item.cod_status === 'ANU') return 'bg-slate-200 text-slate-700';
        return 'bg-[#e0e9f5] text-[#14284f]';
    }
}
