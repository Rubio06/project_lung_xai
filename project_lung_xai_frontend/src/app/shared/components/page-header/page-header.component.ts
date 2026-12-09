import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * Encabezado de pagina reutilizable: icono, ruta, titulo, descripcion y datos rapidos.
 *
 * Uso:
 *   <app-page-header heading="Usuarios" description="Crea usuarios y controla su acceso.">
 *       <svg pageIcon class="h-7 w-7" viewBox="0 0 24 24" ...>...</svg>
 *
 *       <!-- Lo demas va a la derecha (etiquetas, botones) -->
 *       <span class="rounded-full bg-[#e0e9f5] px-3 py-1.5 text-xs font-semibold">{{ total() }} usuarios</span>
 *   </app-page-header>
 *
 * - section:     primera parte de la ruta ("Administración" por defecto).
 * - heading:     titulo de la pagina; tambien es la ultima parte de la ruta.
 * - description: texto corto debajo del titulo (opcional).
 * - [pageIcon]:  el icono de la seccion (un <svg> con el atributo pageIcon).
 */
@Component({
    selector: 'app-page-header',
    templateUrl: './page-header.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block w-full' },
})
export class PageHeaderComponent {
    section = input('Administración');
    heading = input.required<string>();
    description = input('');
}
