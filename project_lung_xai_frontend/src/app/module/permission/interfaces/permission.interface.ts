export interface PermissionRole {
    cod_role: number;
    name: string;
    description: string | null;
    /** 'ACT' | 'INA' */
    state: string;
    active_users: number;
    total_users: number;
}

export interface SaveRoleRequest {
    name: string;
    description: string | null;
}

export interface PermissionRoute {
    cod_route: number;
    route_name: string;
    route_path: string;
    description: string | null;
    cod_route_parent: number | null;
    icon_name: string | null;
    /** Pantalla de administracion: solo del Administrador y no se le puede quitar */
    admin_only: boolean;
}

export interface PermissionMatrix {
    roles: PermissionRole[];
    routes: PermissionRoute[];
    assignments: { cod_role: number; cod_route: number }[];
}
