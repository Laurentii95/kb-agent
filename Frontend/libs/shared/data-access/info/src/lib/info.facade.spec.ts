import { TestBed } from '@angular/core/testing';
import { InfoApiService } from './info-api.service';
import { InfoFacade } from './info.facade';

function createFacade(version: string): InfoFacade {
  const infoApiService: Pick<InfoApiService, 'getInfo'> = {
    getInfo: () => Promise.resolve({ version }),
  };
  TestBed.configureTestingModule({
    providers: [{ provide: InfoApiService, useValue: infoApiService }],
  });
  return TestBed.inject(InfoFacade);
}

describe('InfoFacade', () => {
  it('has no version before loading', () => {
    const facade = createFacade(
      '1.4.0+3f9a2c1b8e0d4f6a9c7b5e3d1f0a2b4c6d8e9f01',
    );

    expect(facade.version()).toBeNull();
  });

  it('keeps only the release number of the loaded version', async () => {
    const facade = createFacade(
      '1.4.0+3f9a2c1b8e0d4f6a9c7b5e3d1f0a2b4c6d8e9f01',
    );

    await facade.load();

    expect(facade.version()).toBe('1.4.0');
  });

  it('keeps a version without build metadata unchanged', async () => {
    const facade = createFacade('1.4.0');

    await facade.load();

    expect(facade.version()).toBe('1.4.0');
  });
});
