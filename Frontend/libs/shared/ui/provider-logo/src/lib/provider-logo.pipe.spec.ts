import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';
import { ProviderLogoPipe } from './provider-logo.pipe';

function createPipe(): ProviderLogoPipe {
  return TestBed.runInInjectionContext(
    () => new ProviderLogoPipe(inject(MatIconRegistry), inject(DomSanitizer)),
  );
}

describe('ProviderLogoPipe', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
  });

  it('names the logo of a provider', () => {
    expect(createPipe().transform('OpenAI')).toBe('llm-provider:OpenAI');
  });

  it('loads the logo of a provider from the served logos', () => {
    createPipe();

    TestBed.inject(MatIconRegistry)
      .getNamedSvgIcon('Anthropic', 'llm-provider')
      .subscribe();

    TestBed.inject(HttpTestingController).expectOne(
      'provider-logos/claude-color.svg',
    );
  });
});
