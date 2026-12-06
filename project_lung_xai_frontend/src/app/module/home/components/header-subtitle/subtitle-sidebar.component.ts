import { ChangeDetectionStrategy, Component, computed, input, type OnInit } from '@angular/core';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';
import { UserResponse } from '../../../auth/interfaces/auth-response.interface';
import { environment } from '@environments/environment.development';

@Component({
    selector: 'app-subtitle-sidebar',
    imports: [IconsComponent],
    templateUrl: './subtitle-sidebar.component.html',
    styleUrls: ['./subtitle-sidebar.component.css'],
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SubtitleSidebarComponent {
    public user = input<UserResponse | null>();
    private env = environment.baseUrl;

    fotoUrl = computed(() => {
        const photoUrl = this.user()?.photo_url;
        return photoUrl ? `${this.env}${photoUrl}` : null;
    });
}
