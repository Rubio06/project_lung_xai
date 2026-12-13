import { ChangeDetectionStrategy, Component, computed, DestroyRef, effect, inject, input, output, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable, Subscription } from 'rxjs';
import { PatientService } from '../../services/patient.service';
import { ApiResponse } from '../../../user/interfaces/user.interface';
import { CatalogItem, Patient, PatientCatalogs, SavePatientRequest, SEXES } from '../../interfaces/patient.interface';
import { USER_STATES } from '../../../../core/constants/roles';
import { AlertUtils } from '../../../../shared/utils/alerts.utils';
import {
    patientAge,
    patientAvatar,
    patientFullName,
    patientInitials,
    patientLocation,
    sexLabel,
    titleCase,
    todayIso,
} from '../../utils/patient-display.utils';

/** Fecha no futura y de hace menos de 120 años */
const birthDateValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
    const value = String(control.value ?? '');
    if (!value) return null;
    const today = todayIso();
    const [y, m, d] = today.split('-').map(Number);
    const min = `${y - 120}-${String(m).padStart(2, '0')}-${String(d).padStart(2, '0')}`;
    return value > today || value < min ? { birthDate: true } : null;
};

const NAME_PATTERN = /^[\p{L}][\p{L} '.-]*$/u;

/**
 * Ficha del paciente seleccionado (o formulario de nuevo paciente).
 * Los desplegables (tipo de documento, tabaquismo, departamento/provincia/distrito) vienen de
 * los catalogos de la base de datos. La regla del numero de documento tambien.
 * Cuando algo cambia en el backend emite (changed) con el paciente que debe quedar seleccionado.
 */
@Component({
    selector: 'app-patient-detail',
    imports: [ReactiveFormsModule, DatePipe],
    templateUrl: './patient-detail.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block min-w-0 flex-1 basis-[420px]' },
})
export class PatientDetailComponent {
    private fb = inject(FormBuilder);
    private patientService = inject(PatientService);
    private destroyRef = inject(DestroyRef);

    selectedPatient = input<Patient | null>(null);
    /** 'edit' = ficha del paciente seleccionado; 'create' = formulario de nuevo paciente */
    mode = input<'edit' | 'create'>('edit');
    isLoading = input(false);

    /** Algo cambio en el backend: recargar y dejar seleccionado este paciente */
    changed = output<number | null>();
    /** Se cancelo el formulario de nuevo paciente */
    cancelCreate = output<void>();

    readonly STATES = USER_STATES;
    readonly SEXES = SEXES;
    readonly today = todayIso();

    readonly age = patientAge;
    readonly avatar = patientAvatar;
    readonly initials = patientInitials;
    readonly fullName = patientFullName;
    readonly location = patientLocation;
    readonly sexLabel = sexLabel;
    readonly titleCase = titleCase;

    isSaving = signal(false);
    submitted = signal(false);

    // ------------------------------------------------------------------ catalogos
    catalogs = signal<PatientCatalogs>({ document_types: [], smoking_statuses: [], departments: [] });
    provinces = signal<CatalogItem[]>([]);
    districts = signal<CatalogItem[]>([]);
    loadingProvinces = signal(false);
    loadingDistricts = signal(false);
    private provincesRequest?: Subscription;
    private districtsRequest?: Subscription;

    /** El numero debe cumplir el patron del tipo de documento elegido (catalogo DOCUMENT_TYPE) */
    private documentValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
        const type = this.catalogs().document_types.find((d) => d.cod_document_type === group.get('cod_document_type')?.value);
        const number = String(group.get('document_number')?.value ?? '').replace(/\s+/g, '').toUpperCase();
        if (!type || !number) return null; // "required" ya lo marca
        try {
            return new RegExp(type.validation_pattern).test(number) ? null : { documentFormat: true };
        } catch {
            return null; // patron invalido en la BD: lo valida el backend
        }
    };

    patientForm = this.fb.nonNullable.group(
        {
            cod_document_type: ['DNI', [Validators.required]],
            document_number: ['', [Validators.required, Validators.maxLength(20)]],
            clinical_record: ['', [Validators.maxLength(30), Validators.pattern(/^[A-Za-z0-9-]*$/)]],
            names: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100), Validators.pattern(NAME_PATTERN)]],
            paternal_last_name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(75), Validators.pattern(NAME_PATTERN)]],
            maternal_last_name: ['', [Validators.minLength(2), Validators.maxLength(75), Validators.pattern(NAME_PATTERN)]],
            birth_date: ['', [Validators.required, birthDateValidator]],
            sex: ['', [Validators.required]],
            phone: ['', [Validators.pattern(/^\+?[0-9 ]{6,20}$/)]],
            email: ['', [Validators.email, Validators.maxLength(150)]],
            cod_department: [''],
            cod_province: [''],
            cod_district: [''],
            address: ['', [Validators.maxLength(250)]],
            cod_smoking_status: [''],
            treating_physician: ['', [Validators.maxLength(150)]],
            notes: ['', [Validators.maxLength(500)]],
        },
        { validators: this.documentValidator },
    );

    /** Ayuda del numero de documento segun el tipo elegido (ej. "8 dígitos") */
    documentHint = signal('');
    /** Edad calculada en vivo mientras se escribe la fecha */
    formAge = signal<number | null>(null);
    notesLength = signal(0);

    hasPatient = computed(() => this.mode() === 'create' || !!this.selectedPatient());

    constructor() {
        const c = this.patientForm.controls;

        this.patientService
            .getCatalogs()
            .pipe(takeUntilDestroyed())
            .subscribe({
                next: (catalogs) => {
                    this.catalogs.set(catalogs);
                    this.updateDocumentHint(c.cod_document_type.value);
                    this.patientForm.updateValueAndValidity(); // ya se conoce el patron de cada documento
                },
                error: () => AlertUtils.toast('error', 'No se pudieron cargar las listas del formulario.'),
            });

        // Al cambiar de paciente (o al recargarlo) o al pasar a "nuevo paciente", se rellena el formulario
        effect(() => {
            const mode = this.mode();
            const patient = this.selectedPatient();
            untracked(() => {
                if (mode === 'create') this.prepareCreate();
                else if (patient) this.fillForm(patient);
            });
        });

        c.cod_document_type.valueChanges.pipe(takeUntilDestroyed()).subscribe((type) => this.updateDocumentHint(type));
        c.birth_date.valueChanges.pipe(takeUntilDestroyed()).subscribe((value) =>
            this.formAge.set(birthDateValidator(c.birth_date) ? null : patientAge(value)),
        );
        c.notes.valueChanges.pipe(takeUntilDestroyed()).subscribe((value) => this.notesLength.set(value?.length ?? 0));

        // Ubigeo encadenado: al elegir departamento se cargan sus provincias, y al elegir provincia sus distritos
        c.cod_department.valueChanges.pipe(takeUntilDestroyed()).subscribe((dep) => {
            c.cod_province.setValue('', { emitEvent: false });
            c.cod_district.setValue('', { emitEvent: false });
            this.districts.set([]);
            this.loadProvinces(dep);
        });
        c.cod_province.valueChanges.pipe(takeUntilDestroyed()).subscribe((prov) => {
            c.cod_district.setValue('', { emitEvent: false });
            this.loadDistricts(prov);
        });

        this.destroyRef.onDestroy(() => {
            this.provincesRequest?.unsubscribe();
            this.districtsRequest?.unsubscribe();
        });
    }

    private updateDocumentHint(type: string): void {
        this.documentHint.set(this.catalogs().document_types.find((d) => d.cod_document_type === type)?.validation_hint ?? '');
    }

    private loadProvinces(dep: string, then?: () => void): void {
        this.provincesRequest?.unsubscribe();
        this.provinces.set([]);
        if (!dep) return;
        this.loadingProvinces.set(true);
        this.provincesRequest = this.patientService.getProvinces(dep).subscribe({
            next: (items) => {
                this.provinces.set(items);
                this.loadingProvinces.set(false);
                then?.();
            },
            error: () => this.loadingProvinces.set(false),
        });
    }

    private loadDistricts(prov: string, then?: () => void): void {
        this.districtsRequest?.unsubscribe();
        this.districts.set([]);
        if (!prov) return;
        this.loadingDistricts.set(true);
        this.districtsRequest = this.patientService.getDistricts(prov).subscribe({
            next: (items) => {
                this.districts.set(items);
                this.loadingDistricts.set(false);
                then?.();
            },
            error: () => this.loadingDistricts.set(false),
        });
    }

    private fillForm(p: Patient): void {
        this.submitted.set(false);
        this.patientForm.reset(
            {
                cod_document_type: p.cod_document_type,
                document_number: p.document_number,
                clinical_record: p.clinical_record ?? '',
                names: p.names,
                paternal_last_name: p.paternal_last_name,
                maternal_last_name: p.maternal_last_name ?? '',
                birth_date: p.birth_date.slice(0, 10),
                sex: p.sex,
                phone: p.phone ?? '',
                email: p.email ?? '',
                cod_department: p.cod_department ?? '',
                cod_province: p.cod_province ?? '',
                cod_district: p.cod_district ?? '',
                address: p.address ?? '',
                cod_smoking_status: p.cod_smoking_status ?? '',
                treating_physician: p.treating_physician ?? '',
                notes: p.notes ?? '',
            },
            { emitEvent: false }, // no dispara la cascada: las listas se cargan aqui abajo
        );
        this.updateDocumentHint(p.cod_document_type);
        this.formAge.set(patientAge(p.birth_date));
        this.notesLength.set(p.notes?.length ?? 0);

        // Listas del ubigeo del paciente (si tiene)
        this.provinces.set([]);
        this.districts.set([]);
        if (p.cod_department) this.loadProvinces(p.cod_department);
        if (p.cod_province) this.loadDistricts(p.cod_province);
    }

    private prepareCreate(): void {
        this.submitted.set(false);
        this.patientForm.reset(undefined, { emitEvent: false });
        this.updateDocumentHint(this.patientForm.controls.cod_document_type.value);
        this.formAge.set(null);
        this.notesLength.set(0);
        this.provinces.set([]);
        this.districts.set([]);
    }

    /** Descarta los cambios: vuelve a los datos guardados o sale de "nuevo paciente". */
    discard(): void {
        if (this.mode() === 'create') {
            this.cancelCreate.emit();
            return;
        }
        const patient = this.selectedPatient();
        if (patient) this.fillForm(patient);
    }

    isInvalid(control: string): boolean {
        const c = this.patientForm.get(control);
        return !!c && c.invalid && (this.submitted() || c.touched);
    }

    isDocumentInvalid(): boolean {
        const c = this.patientForm.controls.document_number;
        const show = this.submitted() || c.touched;
        return show && (c.invalid || this.patientForm.hasError('documentFormat'));
    }

    /** Si eligio departamento pero no llego al distrito, se avisa (solo se guarda el distrito) */
    isLocationIncomplete(): boolean {
        const v = this.patientForm.getRawValue();
        return !!v.cod_department && !v.cod_district;
    }

    save(): void {
        this.submitted.set(true);
        if (this.patientForm.invalid || this.isLocationIncomplete() || this.isSaving()) {
            this.patientForm.markAllAsTouched();
            return;
        }

        const v = this.patientForm.getRawValue();
        const optional = (value: string) => value.trim() || null;
        const data: SavePatientRequest = {
            cod_document_type: v.cod_document_type,
            document_number: v.document_number.replace(/\s+/g, '').toUpperCase(),
            clinical_record: optional(v.clinical_record)?.toUpperCase() ?? null,
            names: v.names.trim(),
            paternal_last_name: v.paternal_last_name.trim(),
            maternal_last_name: optional(v.maternal_last_name),
            birth_date: v.birth_date,
            sex: v.sex as SavePatientRequest['sex'],
            phone: optional(v.phone),
            email: optional(v.email),
            cod_district: v.cod_district || null,
            address: optional(v.address),
            cod_smoking_status: v.cod_smoking_status || null,
            treating_physician: optional(v.treating_physician),
            notes: optional(v.notes),
        };

        const creating = this.mode() === 'create';
        const editingId = this.selectedPatient()?.cod_patient ?? null;

        const request$: Observable<ApiResponse<unknown>> = creating
            ? this.patientService.createPatient(data)
            : this.patientService.updatePatient(editingId!, data);

        this.isSaving.set(true);
        request$.subscribe({
            next: (resp) => {
                this.isSaving.set(false);
                AlertUtils.toast('success', resp.message);
                const newId = (resp.data as { cod_patient?: number } | undefined)?.cod_patient ?? null;
                this.changed.emit(creating ? newId : editingId);
            },
            error: (err: HttpErrorResponse) => {
                this.isSaving.set(false);
                AlertUtils.toast('error', this.errorMessage(err));
            },
        });
    }

    async toggleState(patient: Patient): Promise<void> {
        const activate = patient.state !== USER_STATES.ACTIVO;
        const name = patientFullName(patient);

        const confirmed = await AlertUtils.confirm(
            activate ? '¿Activar paciente?' : '¿Desactivar paciente?',
            activate
                ? `${name} volverá a aparecer como paciente activo.`
                : `${name} quedará como inactivo. Sus datos y casos se conservan y puedes reactivarlo cuando quieras.`,
            activate ? 'Sí, activar' : 'Sí, desactivar',
            'Cancelar',
            activate ? 'success' : 'danger',
        );
        if (!confirmed) return;

        this.patientService.changeState(patient.cod_patient, activate).subscribe({
            next: (resp) => {
                AlertUtils.toast('success', resp.message);
                this.changed.emit(patient.cod_patient);
            },
            error: (err: HttpErrorResponse) => AlertUtils.toast('error', this.errorMessage(err)),
        });
    }

    private errorMessage(err: HttpErrorResponse): string {
        if (err.status === 0) return 'No se pudo conectar con el servidor.';
        if (err.status === 403) return 'No tienes permiso para gestionar pacientes.';
        // Errores de validacion del modelo ([ApiController]): toma el primer mensaje
        const errors = err.error?.errors as Record<string, string[]> | undefined;
        const first = errors ? Object.values(errors).flat()[0] : null;
        return err.error?.message ?? first ?? 'No se pudo completar la operación.';
    }
}
