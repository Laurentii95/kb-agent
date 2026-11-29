import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { RecoveryCodesComponent } from './recovery-codes.component';

const CODES = ['AB12C-DE34F', 'GH56I-JK78L'];

describe('RecoveryCodesComponent', () => {
  it('lists every code and tells when the user saved them', async () => {
    const saved = vi.fn();
    await render(RecoveryCodesComponent, {
      providers: [provideTranslateService()],
      inputs: { codes: CODES },
      on: { saved },
    });

    expect(
      screen.getAllByRole('listitem').map((item) => item.textContent),
    ).toEqual(CODES);
    fireEvent.click(
      screen.getByRole('button', { name: 'auth.profile.recoveryCodes.saved' }),
    );
    expect(saved).toHaveBeenCalledOnce();
  });
});
