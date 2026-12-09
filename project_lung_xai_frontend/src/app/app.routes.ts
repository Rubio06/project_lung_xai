import { Routes } from '@angular/router';
import { HomeComponent } from './module/home/pages/home.component';
import { LoginPageComponent } from './module/auth/pages/login-page/login-page.component';
import { NotAuthenticatedGuardGuard } from './core/guards/not-authenticated.guard';
import { HomeGuard } from './core/guards/Home.guard';
import { ChangePasswordGuard } from './core/guards/change-password.guard';
import { MfaSetupGuard } from './core/guards/mfa-setup.guard';
import { DasboardComponent } from './module/dasboard/dasboard.component';

export const routes: Routes = [
    {
        path: 'login',
        component: LoginPageComponent,
    },
    {
        path: 'auth',
        loadChildren: () => import('./module/auth/auth.routes'),
        canMatch: [
            NotAuthenticatedGuardGuard
        ]
    },
    {
        path: 'system',
        loadChildren: () => import('./module/home/home.routes'),
        canMatch: [
            HomeGuard
        ],

    },

    {
        // Cambio obligatorio de contrasena en el primer ingreso (contrasena puesta por un administrador)
        path: 'change-password',
        loadComponent: () =>
            import('./module/auth/pages/change-password-page/change-password-page.component').then((m) => m.ChangePasswordPageComponent),
        canMatch: [ChangePasswordGuard],
    },
    {
        // Configurar la verificacion en dos pasos (obligatoria si el rol la exige)
        path: 'mfa-setup',
        loadComponent: () =>
            import('./module/auth/pages/mfa-setup-page/mfa-setup-page.component').then((m) => m.MfaSetupPageComponent),
        canMatch: [MfaSetupGuard],
    },
    {
        path: '**',
        redirectTo: 'auth/login',
    }
];
