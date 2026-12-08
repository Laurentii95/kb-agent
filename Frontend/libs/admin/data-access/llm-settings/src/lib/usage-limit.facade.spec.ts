import { TestBed } from '@angular/core/testing';
import { UsageLimitApiService } from './usage-limit-api.service';
import { UsageLimit, UsageLimitFacade } from './usage-limit.facade';

const NO_LIMIT: UsageLimit = {
  monthlyLimitUsd: null,
  month: '2026-12-01',
  spentUsd: 3.5,
};

const LIMITED: UsageLimit = { ...NO_LIMIT, monthlyLimitUsd: 50 };

type UsageLimitApi = Pick<
  UsageLimitApiService,
  'getUsageLimit' | 'updateUsageLimit'
>;

function fakeApi(usageLimits: UsageLimit[]) {
  return {
    getUsageLimit: vi.fn<UsageLimitApi['getUsageLimit']>(() =>
      Promise.resolve(usageLimits.shift() ?? NO_LIMIT),
    ),
    updateUsageLimit: vi.fn(() => Promise.resolve()),
  } satisfies UsageLimitApi;
}

function createFacade(api: UsageLimitApi): UsageLimitFacade {
  TestBed.configureTestingModule({
    providers: [{ provide: UsageLimitApiService, useValue: api }],
  });
  return TestBed.inject(UsageLimitFacade);
}

describe('UsageLimitFacade', () => {
  it('has no usage limit before loading', () => {
    const facade = createFacade(fakeApi([]));

    expect(facade.usageLimit()).toBeNull();
  });

  it('loads the usage limit', async () => {
    const facade = createFacade(fakeApi([LIMITED]));

    await facade.load();

    expect(facade.usageLimit()).toEqual(LIMITED);
  });

  it('saves the limit and reloads it', async () => {
    const api = fakeApi([NO_LIMIT, LIMITED]);
    const facade = createFacade(api);
    await facade.load();

    await facade.save(50);

    expect(api.updateUsageLimit).toHaveBeenCalledWith({ monthlyLimitUsd: 50 });
    expect(facade.usageLimit()).toEqual(LIMITED);
  });

  it('keeps the usage limit when saving fails', async () => {
    const api = fakeApi([LIMITED]);
    api.updateUsageLimit.mockRejectedValueOnce(new Error('invalid'));
    const facade = createFacade(api);
    await facade.load();

    await expect(facade.save(-1)).rejects.toThrow('invalid');

    expect(api.getUsageLimit).toHaveBeenCalledTimes(1);
    expect(facade.usageLimit()).toEqual(LIMITED);
  });
});
