import { ChangeDetectionStrategy, Component, input, type OnInit } from '@angular/core';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';
import { UserResponse } from '../../../auth/interfaces/auth-response.interface';

@Component({
    selector: 'app-subtitle-sidebar',
    imports: [IconsComponent],
    templateUrl: './subtitle-sidebar.component.html',
    styleUrls: ['./subtitle-sidebar.component.css'],
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SubtitleSidebarComponent {
    public user = input<UserResponse | null>();
}
