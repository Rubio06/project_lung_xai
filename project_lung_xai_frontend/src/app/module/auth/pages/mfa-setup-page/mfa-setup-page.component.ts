import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, OnInit, PLATFORM_ID, signal, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../services/auth.service';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';
import { CarruselComponent } from '../../layout/carrusel/carrusel.component';
import { LoginIconComponent } from '../../layout/login-icon/login-icon.component';
import { AlertUtils } from '../../../../shared/utils/alerts.utils';

/**
 * Configurar la verificacion en dos pasos (obligatoria para los roles que la exigen):
 *  1) escanear el QR con la app de autenticacion,
 *  2) confirmar con un codigo de 6 digitos,
 *  3) guardar los codigos de recuperacion (solo se muestran esta vez).
 * Hasta terminar, el backend no deja usar nada mas (403 con success 6).
 */
@Component({
    selector: 'app-mfa-setup-page',
    imports: [IconsComponent, CarruselComponent, LoginIconComponent],
    templateUrl: './mfa-setup-page.component.html',
    styleUrl: '../login-page/login-page.component.css',
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MfaSetupPageComponent implements OnInit {
    private router = inject(Router);
    private authService = inject(AuthService);
    private isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

    step = signal<'scan' | 'codes'>('scan');
    loadingQr = signal(true);
    qrError = signal('');
    qrDataUrl = signal('');
    secret = signal('');
    showSecret = signal(false);

    code = signal('');
    codeError = signal('');
    isSaving = signal(false);

    recoveryCodes = signal<string[]>([]);
    savedCodes = signal(false);

    userName = computed(() => this.authService.user()?.name ?? '');
    /** Clave en grupos de 4 para copiarla a mano */
    secretGroups = computed(() => this.secret().match(/.{1,4}/g)?.join(' ') ?? '');

    private codeInput = viewChild<ElementRef<HTMLInputElement>>('codeInput');

    ngOnInit(): void {
        if (this.isBrowser) this.loadQr();
    }

    loadQr(): void {
        this.loadingQr.set(true);
        this.qrError.set('');
        this.authService.mfaSetup().subscribe({
            next: async (resp) => {
                this.secret.set(resp.data.secret);
                // El QR se dibuja en el navegador: el secreto no sale a ningun servicio externo
                // qrcode es CommonJS: segun el empaquetador las funciones quedan en el modulo o en .default
                const mod = await import('qrcode');
                const toDataURL = (mod.toDataURL ?? (mod as unknown as { default: typeof mod }).default.toDataURL);
                const dataUrl = await toDataURL(resp.data.uri, {
                    width: 440, // se muestra a 220 px: nitido en pantallas de alta densidad
                    margin: 1,
                    errorCorrectionLevel: 'M',
                    color: { dark: '#0f1e3d', light: '#ffffff' },
                });
                this.qrDataUrl.set(dataUrl);
                this.loadingQr.set(false);
            },
            error: (err: HttpErrorResponse) => {
                this.loadingQr.set(false);
                this.qrError.set(err.error?.message || 'No se pudo generar el código QR.');
            },
        });
    }

    onCodeInput(event: Event): void {
        const input = event.target as HTMLInputElement;
        const value = input.value.replace(/\D/g, '').slice(0, 6);
        input.value = value;
        this.code.set(value);
        this.codeError.set('');
        if (value.length === 6) this.activate();
    }

    activate(): void {
        if (this.code().length !== 6) {
            this.codeError.set('Escribe los 6 dígitos que muestra tu app.');
            return;
        }
        if (this.isSaving()) return;

        this.isSaving.set(true);
        this.authService.mfaEnable(this.code()).subscribe({
            next: (resp) => {
                this.isSaving.set(false);
                this.recoveryCodes.set(resp.data.recoveryCodes ?? []);
                this.step.set('codes');
            },
            error: (err: HttpErrorResponse) => {
                this.isSaving.set(false);
                this.codeError.set(err.error?.message || 'No se pudo activar la verificación.');
                this.code.set('');
                const input = this.codeInput()?.nativeElement;
                if (input) {
                    input.value = '';
                    input.focus();
                }
            },
        });
    }

    async copy(text: string, what: string): Promise<void> {
        try {
            await navigator.clipboard.writeText(text);
            AlertUtils.toast('success', `${what} copiado`);
        } catch {
            AlertUtils.toast('error', 'No se pudo copiar. Selecciónalo y cópialo a mano.');
        }
    }

    copyCodes(): void {
        this.copy(this.recoveryCodes().join('\n'), 'Códigos');
    }

    downloadCodes(): void {
        const user = this.authService.user()?.username ?? '';
        const text = [
            'Lung XAI - Códigos de recuperación',
            `Usuario: ${user}`,
            `Generados: ${new Date().toLocaleString('es-PE')}`,
            '',
            'Cada código sirve UNA sola vez para entrar si no tienes tu celular.',
            'Guárdalos en un lugar seguro y no los compartas.',
            '',
            ...this.recoveryCodes(),
        ].join('\r\n');
        const url = URL.createObjectURL(new Blob([text], { type: 'text/plain;charset=utf-8' }));
        const a = document.createElement('a');
        a.href = url;
        a.download = `lung-xai-codigos-recuperacion-${user}.txt`;
        a.click();
        URL.revokeObjectURL(url);
    }

    finish(): void {
        AlertUtils.toast('success', 'Verificación en dos pasos activada');
        this.router.navigateByUrl('/system');
    }

    logout(): void {
        this.authService.signOut().subscribe(() => this.router.navigateByUrl('/auth/login'));
    }
}
