import { render, screen } from '@testing-library/angular';
import { encode } from 'uqr';
import { QrCodeComponent } from './qr-code.component';

const VALUE = 'otpauth://totp/kb-agent:mario%40example.com?secret=ABCD';
const LABEL = 'QR code of the account';

async function renderQrCode(value: string): Promise<HTMLElement> {
  await render(QrCodeComponent, { inputs: { value, label: LABEL } });
  return screen.getByRole('img', { name: LABEL });
}

describe('QrCodeComponent', () => {
  it('is an image labelled for assistive technologies', async () => {
    expect(await renderQrCode(VALUE)).toBeTruthy();
  });

  it('draws one square for every dark module of the code', async () => {
    const svg = await renderQrCode(VALUE);
    const darkModules = encode(VALUE)
      .data.flat()
      .filter((dark) => dark).length;

    const path = svg.querySelector('path')?.getAttribute('d') ?? '';

    expect(path.match(/M/g)?.length).toBe(darkModules);
  });

  it('fits the whole matrix of the code in its view box', async () => {
    const size = encode(VALUE).data.length;

    expect((await renderQrCode(VALUE)).getAttribute('viewBox')).toBe(
      `0 0 ${size} ${size}`,
    );
  });
});
