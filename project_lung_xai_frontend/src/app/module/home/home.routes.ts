import { Routes } from "@angular/router";
import { HomeComponent } from "./pages/home.component";
import { DasboardComponent } from "../dasboard/dasboard.component";
import { HomeGuard } from "../../core/guards/Home.guard";
import { HistoricComponent } from "../historic/historic.component";
import { PredictionComponent } from "../prediction/prediction.component";
import { PatientComponent } from "../patient/patient.component";
import { StadisticComponent } from "../stadistic/stadistic.component";
import { UserComponent } from "../user/user.component";
import { AdminGuard } from "../../core/guards/admin.guard";
import { AuditComponent } from "../audit/audit.component";
import { PermissionComponent } from "../permission/permission.component";
import { RoleRouteGuard } from "../../core/guards/role-route.guard";


export const homeRoutes: Routes = [
    {
        path: '',
        component: HomeComponent,
        children: [
            {
                // RoleRouteGuard: solo si el rol tiene la pantalla en "Roles y permisos"
                path: 'dashboard',
                component: DasboardComponent,
                canMatch: [RoleRouteGuard],
            },

            {
                path: 'prediction',
                canMatch: [RoleRouteGuard],
                children: [
                    {
                        path: 'new',
                        component: PredictionComponent,  // <-- vuelve a agregar esto
                        canMatch: [RoleRouteGuard],
                        children: [
                            { path: 'type', component: StadisticComponent },
                            { path: 'anty', component: StadisticComponent },
                        ]
                    },
                    { path: 'result', component: PatientComponent, canMatch: [RoleRouteGuard] }
                ]
            },
            {
                path: 'history',
                component: HistoricComponent,
                canMatch: [RoleRouteGuard],
            },
            {
                // Solo Administrador (el backend lo vuelve a comprobar en cada peticion)
                path: 'users',
                component: UserComponent,
                canMatch: [AdminGuard],
            },
            {
                // Solo Administrador: que pantallas ve cada rol
                path: 'permissions',
                component: PermissionComponent,
                canMatch: [AdminGuard],
            },
            {
                // Solo Administrador, solo lectura
                path: 'audit',
                component: AuditComponent,
                canMatch: [AdminGuard],
            },
            // {
            //     path: '',
            //     redirectTo: 'dashboard',
            //     pathMatch: 'full',
            // }
        ]
    },


]
export default homeRoutes;
