import { Injectable } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { map, Observable, of, Subject, switchMap } from 'rxjs';

const PRODUCT_NAME = 'kb-agent';
const TITLE_SEPARATOR = ' · ';

/**
 * Sets the browser tab title from the `title` of the current route, a translation key, and translates it again when
 * the language changes.
 */
@Injectable()
export class TranslatedTitleStrategy extends TitleStrategy {
  private readonly _titleKeys = new Subject<string | undefined>();

  constructor(
    private readonly _title: Title,
    private readonly _translateService: TranslateService,
  ) {
    super();
    this._titleKeys
      .pipe(switchMap((key) => this._titleOf(key)))
      .subscribe((title) => this._title.setTitle(title));
  }

  public override updateTitle(snapshot: RouterStateSnapshot): void {
    this._titleKeys.next(this.buildTitle(snapshot));
  }

  private _titleOf(key: string | undefined): Observable<string> {
    return key === undefined
      ? of(PRODUCT_NAME)
      : this._translateService
          .stream(key)
          .pipe(
            map((title) => `${String(title)}${TITLE_SEPARATOR}${PRODUCT_NAME}`),
          );
  }
}
