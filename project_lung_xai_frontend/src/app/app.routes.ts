import { Routes } from '@angular/router';
import { HomeComponent } from './module/home/pages/home.component';
import { LoginPageComponent } from './module/auth/pages/login-page/login-page.component';
import { NotAuthenticatedGuardGuard } from './core/guards/not-authenticated.guard';
import { HomeGuard } from './core/guards/Home.guard';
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
        path: '**',
        redirectTo: 'auth/login',
    }
];
