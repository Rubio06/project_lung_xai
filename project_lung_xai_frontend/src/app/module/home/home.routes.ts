import { Routes } from "@angular/router";
import { HomeComponent } from "./pages/home.component";
import { PatientComponent } from "../patient/patient.component";
import { UserComponent } from "../user/user.component";
import { AdminGuard } from "../../core/guards/admin.guard";
import { AuditComponent } from "../audit/audit.component";
import { PermissionComponent } from "../permission/permission.component";
import { RoleRouteGuard } from "../../core/guards/role-route.guard";
import { ComingSoonComponent } from "../../shared/components/coming-soon/coming-soon.component";

/**
 * Pantallas del sistema. Cada "path" es el route_path de ROUTE_SYSTEM.
 * RoleRouteGuard: solo entra si el rol tiene la pantalla en "Roles y permisos"
 * (el backend lo vuelve a comprobar con [RequireRoute] en cada controlador).
 * Los modulos aun no construidos muestran ComingSoonComponent con el texto de "data".
 */
export const homeRoutes: Routes = [
    {
        path: '',
        component: HomeComponent,
        children: [
            // ---------------- General
            {
                path: 'dashboard',
                component: ComingSoonComponent,
                canMatch: [RoleRouteGuard],
                data: { section: 'General', title: 'Inicio', description: 'Resumen del día según tu rol: casos pendientes y avisos.' },
            },
            {
                path: 'worklist',
                component: ComingSoonComponent,
                canMatch: [RoleRouteGuard],
                data: { section: 'General', title: 'Bandeja de trabajo', description: 'Los casos que te tocan: cargar imágenes, revisar o dar segunda opinión.' },
            },

            // ---------------- Diagnostico
            {
                path: 'patients',
                component: PatientComponent,
                canMatch: [RoleRouteGuard],
            },
            {
                path: 'cases',
                component: ComingSoonComponent,
                canMatch: [RoleRouteGuard],
                data: { section: 'Diagnóstico', title: 'Casos', description: 'Muestras, imágenes, análisis con IA y diagnóstico del patólogo.' },
            },
            {
                path: 'reports',
                component: ComingSoonComponent,
                canMatch: [RoleRouteGuard],
                data: { section: 'Diagnóstico', title: 'Informes', description: 'Informes anatomopatológicos firmados.' },
            },

            // ---------------- Analisis
            {
                path: 'statistics',
                component: ComingSoonComponent,
                canMatch: [RoleRouteGuard],
                data: { section: 'Análisis', title: 'Estadísticas', description: 'Indicadores del servicio y del modelo de IA.' },
            },

            // ---------------- Administracion (solo Administrador; el backend lo vuelve a comprobar)
            {
                path: 'users',
                component: UserComponent,
                canMatch: [AdminGuard],
            },
            {
                path: 'permissions',
                component: PermissionComponent,
                canMatch: [AdminGuard],
            },
            {
                // Solo lectura
                path: 'audit',
                component: AuditComponent,
                canMatch: [AdminGuard],
            },

            // ---------------- Cuenta
            {
                path: 'account',
                component: ComingSoonComponent,
                canMatch: [RoleRouteGuard],
                data: { section: 'Cuenta', title: 'Mi cuenta', description: 'Tus datos, tu contraseña y tu verificación en dos pasos.' },
            },
        ]
    },
]
export default homeRoutes;
