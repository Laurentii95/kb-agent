import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AppVersionComponent } from '#kb-agent/shared/feature/version';

@Component({
  selector: 'kb-root',
  imports: [RouterOutlet, AppVersionComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss',
})
export class AppComponent {}
