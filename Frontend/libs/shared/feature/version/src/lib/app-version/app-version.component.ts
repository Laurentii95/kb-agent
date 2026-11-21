import { Component, OnInit } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { InfoFacade } from '#kb-agent/shared/data-access/info';

/**
 * Shows the version of the running build, loaded from the backend.
 */
@Component({
  imports: [TranslatePipe],
  selector: 'kb-app-version',
  styleUrl: './app-version.component.scss',
  templateUrl: './app-version.component.html',
})
export class AppVersionComponent implements OnInit {
  protected readonly version = this._infoFacade.version;

  constructor(private readonly _infoFacade: InfoFacade) {}

  public ngOnInit(): void {
    void this._infoFacade.load();
  }
}
