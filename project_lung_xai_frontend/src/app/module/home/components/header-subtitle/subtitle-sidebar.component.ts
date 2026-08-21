import { ChangeDetectionStrategy, Component, type OnInit } from '@angular/core';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';

@Component({
    selector: 'app-subtitle-sidebar',
    imports: [IconsComponent],
    templateUrl: './subtitle-sidebar.component.html',
    styleUrls: ['./subtitle-sidebar.component.css'],
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SubtitleSidebarComponent implements OnInit {
    ngOnInit(): void { }
}
