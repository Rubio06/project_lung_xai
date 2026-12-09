import { RoleColors, roleColors } from '../../../core/constants/roles';
import { User } from '../interfaces/user.interface';

/** Funciones de presentacion compartidas por la lista y la ficha de usuarios. */

/** "Hace 5 min", "Hace 3 h", "Ayer", "Hace 4 días" o la fecha si es antiguo */
export function timeAgo(value: string | null): string {
    if (!value) return 'Nunca';
    const date = new Date(value);
    const minutes = Math.floor((Date.now() - date.getTime()) / 60000);
    if (minutes < 1) return 'Hace un momento';
    if (minutes < 60) return `Hace ${minutes} min`;
    const hours = Math.floor(minutes / 60);
    if (hours < 24) return `Hace ${hours} h`;
    const days = Math.floor(hours / 24);
    if (days === 1) return 'Ayer';
    if (days < 30) return `Hace ${days} días`;
    return date.toLocaleDateString('es-PE', { day: '2-digit', month: '2-digit', year: 'numeric' });
}

/** Colores del avatar segun el rol del usuario */
export function userAvatar(user: Pick<User, 'cod_role'>): RoleColors {
    return roleColors(user.cod_role);
}

/** Iniciales para el avatar: nombre + apellido */
export function userInitials(user: Pick<User, 'name' | 'first_name'>): string {
    return `${user.name.charAt(0)}${user.first_name.charAt(0)}`.toUpperCase();
}
