import { ChangeDetectionStrategy, Component, effect, inject, input, signal, untracked } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { PermissionService } from '../../services/permission.service';
import { PermissionRole } from '../../interfaces/permission.interface';
import { PermissionStore } from '../../state/permission.store';
import { AlertUtils } from '../../../../shared/utils/alerts.utils';

/**
 * Formulario del rol: nombre, descripcion y si exige verificacion en dos pasos.
 * Sin [role] crea un rol nuevo; con [role] edita ese rol.
 */
@Component({
    selector: 'app-role-form',
    imports: [ReactiveFormsModule],
    templateUrl: './role-form.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoleFormComponent {
    private fb = inject(FormBuilder);
    private permissionService = inject(PermissionService);
    readonly store = inject(PermissionStore);

    /** Rol a editar; null = nuevo rol */
    role = input<PermissionRole | null>(null);

    submitted = signal(false);
    isSaving = signal(false);

    roleForm = this.fb.nonNullable.group({
        name: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(50)]],
        description: ['', [Validators.maxLength(200)]],
        mfa_required: [false],
    });

    constructor() {
        effect(() => {
            const role = this.role();
            untracked(() => {
                this.submitted.set(false);
                this.roleForm.reset(
                    role
                        ? { name: role.name, description: role.description ?? '', mfa_required: role.mfa_required }
                        : { name: '', description: '', mfa_required: false },
                );
            });
        });
    }

    isInvalid(field: 'name' | 'description'): boolean {
        const control = this.roleForm.controls[field];
        return control.invalid && (control.touched || this.submitted());
    }

    save(): void {
        this.submitted.set(true);
        if (this.roleForm.invalid || this.isSaving()) {
            this.roleForm.markAllAsTouched();
            return;
        }

        const { name, description, mfa_required } = this.roleForm.getRawValue();
        const body = { name: name.trim(), description: description.trim() || null, mfa_required };
        const editingId = this.role()?.cod_role ?? null;

        this.isSaving.set(true);
        const request = editingId !== null
            ? this.permissionService.updateRole(editingId, body)
            : this.permissionService.createRole(body);

        request.subscribe({
            next: (resp) => {
                this.isSaving.set(false);
                AlertUtils.toast('success', resp.message);
                const newId = (resp.data as { cod_role?: number } | undefined)?.cod_role ?? editingId;
                this.store.roleSaved(newId);
            },
            error: (err: HttpErrorResponse) => {
                this.isSaving.set(false);
                AlertUtils.toast('error', err.error?.message ?? 'No se pudo guardar el rol.');
            },
        });
    }
}
