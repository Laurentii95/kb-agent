import { Injectable, signal } from '@angular/core';
import { InfoApiService } from './info-api.service';

const SHORT_COMMIT_LENGTH = 7;
const BUILD_METADATA_SEPARATOR = '+';

/**
 * Information about the running build, shown in the application shells.
 */
@Injectable({ providedIn: 'root' })
export class InfoFacade {
  /**
   * The version of the running build with its commit shortened, or `null` until it is loaded.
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
    this._version.set(this._shortenCommit(info.version));
  }

  private _shortenCommit(version: string): string {
    const [release, commit] = version.split(BUILD_METADATA_SEPARATOR);
    return commit === undefined
      ? version
      : `${release}${BUILD_METADATA_SEPARATOR}${commit.slice(0, SHORT_COMMIT_LENGTH)}`;
  }
}
