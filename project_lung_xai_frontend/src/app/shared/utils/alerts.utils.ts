import Swal, { SweetAlertIcon } from 'sweetalert2';

/**
 * Tono de una confirmacion segun lo que provoca la accion:
 * - danger:  quita acceso o deshace algo (desactivar, cerrar sesiones, restablecer MFA, salir). Guinda.
 * - success: devuelve acceso (activar, desbloquear). Verde.
 * - primary: accion normal sin riesgo (enviar enlace de contrasena). Azul marino del sistema.
 * - warning: avisos que el usuario debe leer pero no son destructivos (sesion expirada). Ambar.
 */
export type AlertTone = 'danger' | 'success' | 'primary' | 'warning';

/** Colores del sistema (los mismos de styles.css) */
const COLORS = {
    guinda: '#8b1e3f',
    verde: '#059669',
    marino: '#14284f',
    ambar: '#d97706',
    grafito: '#475569',
} as const;

const TONES: Record<AlertTone, { icon: SweetAlertIcon; color: string; button: string }> = {
    danger: { icon: 'warning', color: COLORS.guinda, button: 'swal-btn-danger' },
    success: { icon: 'question', color: COLORS.verde, button: 'swal-btn-success' },
    primary: { icon: 'question', color: COLORS.marino, button: 'swal-btn-primary' },
    warning: { icon: 'warning', color: COLORS.ambar, button: 'swal-btn-warning' },
};

type ToastType = 'success' | 'error' | 'warning' | 'info';

/** Titulo e icono (trazo SVG) de cada tipo de toast */
const TOASTS: Record<ToastType, { label: string; path: string }> = {
    success: { label: 'Listo', path: 'm5 12 5 5 9-10' },
    error: { label: 'No se pudo completar', path: 'M7 7l10 10M17 7 7 17' },
    warning: { label: 'Atención', path: 'M12 8v5m0 3.5h.01' },
    info: { label: 'Aviso', path: 'M12 11v5m0-8.5h.01' },
};

/** El mensaje puede venir del backend: se escapa antes de meterlo en el HTML */
function escapeHtml(text: string): string {
    return text
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}

const BASE_CLASSES = {
    popup: 'swal-popup-custom',
    title: 'swal-title-custom',
    htmlContainer: 'swal-text-custom',
    cancelButton: 'swal-cancel-btn',
};

export class AlertUtils {
    /** Pide confirmacion. Usa tone 'danger' cuando la accion quita acceso o no se puede deshacer facil. */
    static confirm(
        title: string,
        text: string,
        confirm: string,
        cancel: string,
        tone: AlertTone = 'primary',
    ): Promise<boolean> {
        const t = TONES[tone];
        return Swal.fire({
            title,
            text,
            icon: t.icon,
            iconColor: t.color,
            showCancelButton: true,
            confirmButtonText: confirm,
            cancelButtonText: cancel,
            reverseButtons: true,
            buttonsStyling: false,
            focusCancel: true,
            customClass: { ...BASE_CLASSES, confirmButton: `swal-confirm-btn ${t.button}` },
            showClass: { popup: 'swal-fade-in' },
            hideClass: { popup: 'swal-fade-out' },
        }).then((result) => result.isConfirmed);
    }

    /** Aviso pequeno en la esquina que se cierra solo (se pausa al pasar el mouse) */
    static toast(type: ToastType, message: string): void {
        const t = TOASTS[type];
        Swal.fire({
            toast: true,
            position: 'top-end',
            html: `
                <div class="lx-toast-body">
                    <span class="lx-toast-icon">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path pathLength="1" d="${t.path}" /></svg>
                    </span>
                    <div class="lx-toast-text">
                        <p class="lx-toast-title">${t.label}</p>
                        <p class="lx-toast-msg">${escapeHtml(message)}</p>
                    </div>
                </div>`,
            showConfirmButton: false,
            showCloseButton: true,
            timer: type === 'error' ? 5000 : 3500, // los errores se dejan mas tiempo para leerlos
            timerProgressBar: true,
            customClass: {
                popup: `lx-toast lx-toast--${type}`,
                htmlContainer: 'lx-toast-html',
                closeButton: 'lx-toast-close',
                timerProgressBar: 'lx-toast-progress',
            },
            showClass: { popup: 'lx-toast-in' },
            hideClass: { popup: 'lx-toast-out' },
            didOpen: (el) => {
                el.addEventListener('mouseenter', Swal.stopTimer);
                el.addEventListener('mouseleave', Swal.resumeTimer);
            },
        });
    }

    static sessionExpired(): Promise<boolean> {
        const t = TONES.warning;
        return Swal.fire({
            title: 'Sesión expirada',
            text: 'Tu sesión ha finalizado por seguridad. Por favor, inicia sesión nuevamente.',
            icon: t.icon,
            iconColor: t.color,
            confirmButtonText: 'Entendido',
            buttonsStyling: false,
            allowOutsideClick: false,
            customClass: { ...BASE_CLASSES, confirmButton: `swal-confirm-btn ${t.button}` },
        }).then((result) => result.isConfirmed);
    }
}
