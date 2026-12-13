import { ResponseRoute } from './home.interface';

/**
 * Grupos del menu lateral.
 * Cada modulo se ubica en su grupo segun su route_path (columna de ROUTE_SYSTEM).
 * El orden de "paths" es el orden en que aparecen dentro del grupo.
 * Los grupos sin opciones para el rol del usuario no se muestran.
 */
export const MENU_GROUPS: { label: string; paths: string[] }[] = [
    { label: 'General', paths: ['dashboard', 'worklist'] },
    { label: 'Diagnóstico', paths: ['patients', 'cases', 'reports'] },
    { label: 'Análisis', paths: ['statistics'] },
    { label: 'Administración', paths: ['users', 'permissions', 'audit'] },
    { label: 'Cuenta', paths: ['account'] },
];

export interface MenuGroup {
    label: string;
    items: ResponseRoute[];
}

/** Reparte las rutas raiz en sus grupos. Las que no tienen grupo van a "Otros". */
export function groupMenu(routes: ResponseRoute[]): MenuGroup[] {
    const used = new Set<number>();

    const groups: MenuGroup[] = MENU_GROUPS.map((group) => {
        const items = group.paths
            .map((path) => routes.find((r) => r.route_path === path))
            .filter((r): r is ResponseRoute => !!r);
        items.forEach((r) => used.add(r.cod_route));
        return { label: group.label, items };
    }).filter((group) => group.items.length > 0);

    const others = routes.filter((r) => !used.has(r.cod_route));
    if (others.length > 0) {
        groups.push({ label: 'Otros', items: others });
    }

    return groups;
}
