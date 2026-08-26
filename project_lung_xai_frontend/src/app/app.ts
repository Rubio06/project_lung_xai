import { Component, inject, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { environment } from '@environments/environment.development';
import { LoadingService } from './core/services/loading.service';
import { GlobalLoaderComponent } from './shared/components/global-loader/global-loader.component';

@Component({
    selector: 'app-root',
    imports: [RouterOutlet, GlobalLoaderComponent],
    templateUrl: './app.html',
    styleUrl: './app.css',
})
export class App {
    protected readonly title = signal('project_lung_xai_frontend');
    protected readonly loadingService = inject(LoadingService);
    protected readonly router = inject(Router);
}
