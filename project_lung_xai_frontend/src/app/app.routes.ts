import { Routes } from '@angular/router';
import { HomeComponent } from './module/home/home.component';
import { LoginPageComponent } from './module/auth/pages/login-page/login-page.component';

export const routes: Routes = [
    {
        path: 'login',
        component: LoginPageComponent,
    },
    {
        path: 'auth',
        loadChildren: () => import('./module/auth/auth.routes'),
    },
    {
        path: 'system',
        component: HomeComponent,
    },

    {
        path: '**',
        redirectTo: 'auth/login',
    }
];
