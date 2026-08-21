import { ChangeDetectionStrategy, Component, type OnInit } from '@angular/core';

@Component({
    selector: 'app-prediction',
    imports: [],
    templateUrl: './prediction.component.html',
    styles: [`
    :host {
      display: block;
    }
  `],
})
export class PredictionComponent implements OnInit {
    ngOnInit(): void { }
}
