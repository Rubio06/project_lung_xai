import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { IconsComponent } from '../../../../shared/components/icons/icons.component';

@Component({
    selector: 'app-nav-bar',
    imports: [IconsComponent],
    templateUrl: './nav-bar.component.html',
    styleUrl: './nav-bar.component.css',
})
export class NavBarComponent {

    
}
