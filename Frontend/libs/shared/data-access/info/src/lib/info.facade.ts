import { Injectable, signal } from '@angular/core';
import { InfoApiService } from './info-api.service';

const BUILD_METADATA_SEPARATOR = '+';

/**
 * Information about the running build, shown in the application shells.
 */
@Injectable({ providedIn: 'root' })
export class InfoFacade {
  /**
   * The release number of the running build, without the commit it was built from, or `null` until it is loaded.
   */
  public readonly version;

  private readonly _version = signal<string | null>(null);

  constructor(private readonly _infoApiService: InfoApiService) {
    this.version = this._version.asReadonly();
  }

  /**
   * Loads the version of the running build from the backend.
   *
   * @returns Resolves when the version is available.
   */
  public async load(): Promise<void> {
    const info = await this._infoApiService.getInfo();
    this._version.set(this._releaseNumber(info.version));
  }

  private _releaseNumber(version: string): string {
    return version.split(BUILD_METADATA_SEPARATOR)[0];
  }
}
