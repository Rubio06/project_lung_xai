import { ChangeDetectionStrategy, Component, type OnInit } from '@angular/core';

@Component({
    selector: 'app-config',
    imports: [],
    templateUrl: './config.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfigComponent implements OnInit {
    ngOnInit(): void { }
}
