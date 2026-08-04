import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { environment } from '@environments/environment.development';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  protected readonly title = signal('project_lung_xai_frontend');
}
