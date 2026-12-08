import { ChangeDetectionStrategy, Component, inject, input, type OnInit } from '@angular/core';
import { AuthService } from '../../../auth/services/auth.service';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';
import { Router, RouterLinkWithHref } from '@angular/router';
import { AlertUtils } from '../../../../shared/utils/alerts.utils';
import { LoadingService } from '../../../../core/services/loading.service';

@Component({
    selector: 'app-logout',
    imports: [IconsComponent],
    templateUrl: './logout.component.html',
})
export class LogoutComponent {
    public authService = inject(AuthService);
    public router = inject(Router);
    public loadingService = inject(LoadingService);

    public alertUtils = AlertUtils;

    async confirmLogout(): Promise<void> {
        const confirmed = await this.alertUtils.confirm(
            '¿Cerrar sesión?',
            '¿Está seguro de que desea cerrar sesión?',
            'Sí, cerrar sesión',
            'Cancelar'
        );

        if (!confirmed) {
            return;
        }

        this.authService.signOut().subscribe(() => this.router.navigate(['/auth/login']));
    }
}
