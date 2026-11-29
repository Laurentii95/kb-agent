import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { ProfileApiService } from './profile-api.service';

const NO_CONTENT = { status: 204, statusText: 'No Content' };

const PROFILE = {
  email: 'mario@example.com',
  language: 'It',
  theme: 'Dark',
  twoFactorEnabled: true,
  recoveryCodesLeft: 9,
};

const RECOVERY_CODES = ['AB12C-DE34F', 'GH56I-JK78L'];

describe('ProfileApiService', () => {
  let profileApiService: ProfileApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    profileApiService = TestBed.inject(ProfileApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('returns the profile read from the profile endpoint', async () => {
    const profile = profileApiService.getProfile();
    http
      .expectOne({ method: 'GET', url: '/api/internal/profile' })
      .flush(PROFILE);

    await expect(profile).resolves.toEqual(PROFILE);
  });

  it('rejects a profile that does not match the contract', async () => {
    const profile = profileApiService.getProfile();
    http
      .expectOne('/api/internal/profile')
      .flush({ ...PROFILE, theme: 'Sepia' });

    await expect(profile).rejects.toBeInstanceOf(z.ZodError);
  });

  it('replaces the preferences of the profile', async () => {
    const update = profileApiService.updateProfile({
      language: 'De',
      theme: 'Light',
    });
    const request = http.expectOne({
      method: 'PUT',
      url: '/api/internal/profile',
    });
    request.flush(null, NO_CONTENT);

    await expect(update).resolves.toBeUndefined();
    expect(request.request.body).toEqual({ language: 'De', theme: 'Light' });
  });

  it('returns the new authenticator key', async () => {
    const setup = profileApiService.setUpTwoFactor();
    http
      .expectOne({
        method: 'POST',
        url: '/api/internal/profile/two-factor/setup',
      })
      .flush({ key: 'ABCDEFGH', authenticatorUri: 'otpauth://totp/x' });

    await expect(setup).resolves.toEqual({
      key: 'ABCDEFGH',
      authenticatorUri: 'otpauth://totp/x',
    });
  });

  it('sends the code that enables two-factor authentication and returns the recovery codes', async () => {
    const enable = profileApiService.enableTwoFactor({ code: '123456' });
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/profile/two-factor/enable',
    });
    request.flush({ recoveryCodes: RECOVERY_CODES });

    await expect(enable).resolves.toEqual({ recoveryCodes: RECOVERY_CODES });
    expect(request.request.body).toEqual({ code: '123456' });
  });

  it('sends the password that disables two-factor authentication', async () => {
    const disable = profileApiService.disableTwoFactor({
      password: 'Correct-horse-42',
    });
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/profile/two-factor/disable',
    });
    request.flush(null, NO_CONTENT);

    await expect(disable).resolves.toBeUndefined();
    expect(request.request.body).toEqual({ password: 'Correct-horse-42' });
  });

  it('returns the renewed recovery codes', async () => {
    const renew = profileApiService.renewRecoveryCodes({
      password: 'Correct-horse-42',
    });
    http
      .expectOne({
        method: 'POST',
        url: '/api/internal/profile/two-factor/renew-recovery-codes',
      })
      .flush({ recoveryCodes: RECOVERY_CODES });

    await expect(renew).resolves.toEqual({ recoveryCodes: RECOVERY_CODES });
  });
});
