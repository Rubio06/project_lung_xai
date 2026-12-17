import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Subscription } from 'rxjs';
import { RiskAnswer, RiskAnswerValue, RiskFactor } from '../../interfaces/patient.interface';
import { PatientService } from '../../services/patient.service';
import { AlertUtils } from '../../../../shared/utils/alerts.utils';

const EMPTY_DETAIL = {
    smoking_status: null,
    detail: null,
    occupation: null,
    years: null,
    event_year: null,
    cigarettes_per_day: null,
};

/** Solo la respuesta, sin los textos del catalogo */
const toAnswer = (f: RiskFactor): RiskAnswer => ({
    cod_factor: f.cod_factor,
    answer: f.answer,
    smoking_status: f.smoking_status,
    detail: f.detail?.trim() || null,
    occupation: f.occupation?.trim() || null,
    years: f.years,
    event_year: f.event_year,
    cigarettes_per_day: f.cigarettes_per_day,
});

/**
 * Factores de riesgo del paciente. El catalogo (que se pregunta y que detalle se pide) viene de la base de datos.
 * Son contexto para el patologo: no calculan un riesgo ni entran al modelo de IA.
 */
@Component({
    selector: 'app-patient-risk',
    templateUrl: './patient-risk.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block' },
})
export class PatientRiskComponent {
    private patientService = inject(PatientService);

    codPatient = input.required<number>();
    canEdit = input(false);

    readonly ANSWERS: { value: RiskAnswerValue; label: string }[] = [
        { value: 'S', label: 'Sí' },
        { value: 'N', label: 'No' },
        { value: 'X', label: 'No se sabe' },
    ];
    readonly SMOKING = [
        { value: 'ACT', label: 'Fumador actual' },
        { value: 'EXF', label: 'Exfumador' },
    ];

    factors = signal<RiskFactor[]>([]);
    private saved = signal<RiskFactor[]>([]);
    isLoading = signal(true);
    loadError = signal(false);
    isSaving = signal(false);

    answered = computed(() => this.factors().filter((f) => f.answer).length);
    hasChanges = computed(() => JSON.stringify(this.factors().map(toAnswer)) !== JSON.stringify(this.saved().map(toAnswer)));

    constructor() {
        effect((onCleanup) => {
            const codPatient = this.codPatient();
            // Al cambiar de paciente se cancela la peticion anterior: nunca se mezclan datos de dos personas
            const request = untracked(() => this.load(codPatient));
            onCleanup(() => request.unsubscribe());
        });
    }

    load(codPatient = this.codPatient()): Subscription {
        this.setFactors([]);
        this.isLoading.set(true);
        this.loadError.set(false);

        return this.patientService.getRiskFactors(codPatient).subscribe({
            next: (factors) => {
                this.setFactors(factors);
                this.isLoading.set(false);
            },
            error: () => {
                this.loadError.set(true);
                this.isLoading.set(false);
            },
        });
    }

    private setFactors(factors: RiskFactor[]): void {
        this.factors.set(factors);
        this.saved.set(factors);
    }

    update(factor: RiskFactor, change: Partial<RiskAnswer>): void {
        this.factors.update((list) => list.map((f) => (f.cod_factor === factor.cod_factor ? { ...f, ...change } : f)));
    }

    /** Al cambiar de respuesta se borra el detalle: solo tiene sentido con un "si" */
    answer(factor: RiskFactor, value: RiskAnswerValue): void {
        if (factor.answer !== value) this.update(factor, { ...EMPTY_DETAIL, answer: value });
    }

    toNumber(value: string): number | null {
        return value.trim() === '' ? null : Math.trunc(Number(value));
    }

    /** (cigarrillos por dia / 20) x años fumando */
    packYears(f: RiskFactor): string | null {
        if (!f.is_smoking || !f.cigarettes_per_day || !f.years) return null;
        return String(Math.round((f.cigarettes_per_day / 20) * f.years * 10) / 10);
    }

    discard(): void {
        this.factors.set(this.saved());
    }

    save(): void {
        if (this.isSaving()) return;
        const codPatient = this.codPatient();
        const factors = this.factors();

        this.isSaving.set(true);
        this.patientService.saveRiskFactors(codPatient, factors.map(toAnswer)).subscribe({
            next: (resp) => {
                this.isSaving.set(false);
                if (this.codPatient() === codPatient) this.saved.set(factors);
                AlertUtils.toast('success', resp.message);
            },
            error: (err: HttpErrorResponse) => {
                this.isSaving.set(false);
                const message = err.status === 0 ? 'No se pudo conectar con el servidor.' : err.error?.message;
                AlertUtils.toast('error', message ?? 'No se pudieron guardar los factores de riesgo. Revisa los datos.');
            },
        });
    }
}
