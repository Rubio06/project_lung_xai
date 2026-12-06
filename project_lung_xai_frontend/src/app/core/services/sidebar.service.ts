import { Injectable, PLATFORM_ID, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

const STORAGE_KEY = 'lx-sidebar-collapsed';

/**
 * Estado del sidebar (abierto / colapsado a solo iconos).
 * Se guarda en localStorage para recordar la eleccion del usuario.
 */
@Injectable({ providedIn: 'root' })
export class SidebarService {
    private isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

    readonly collapsed = signal<boolean>(this.isBrowser && localStorage.getItem(STORAGE_KEY) === '1');

    toggle(): void {
        this.setCollapsed(!this.collapsed());
    }

    expand(): void {
        this.setCollapsed(false);
    }

    private setCollapsed(value: boolean): void {
        this.collapsed.set(value);
        if (this.isBrowser) {
            localStorage.setItem(STORAGE_KEY, value ? '1' : '0');
        }
    }
}
