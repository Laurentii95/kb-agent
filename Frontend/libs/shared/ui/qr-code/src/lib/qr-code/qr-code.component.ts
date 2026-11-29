import { Component, input, linkedSignal } from '@angular/core';
import { encode } from 'uqr';

const MODULE_PATH = 'h1v1h-1z';

interface QrCodeImage {
  viewBox: string;
  modules: string;
}

function drawQrCode(value: string): QrCodeImage {
  const matrix = encode(value).data;
  const modules = matrix
    .flatMap((row, y) =>
      row.map((dark, x) => (dark ? `M${x} ${y}${MODULE_PATH}` : '')),
    )
    .join('');
  return { viewBox: `0 0 ${matrix.length} ${matrix.length}`, modules };
}

/**
 * A QR code of a text, drawn as an SVG image of dark modules on a light background, so any camera can read it in both
 * themes.
 */
@Component({
  selector: 'kb-qr-code',
  templateUrl: './qr-code.component.html',
  styleUrl: './qr-code.component.scss',
})
export class QrCodeComponent {
  /**
   * The text encoded in the QR code.
   */
  public readonly value = input.required<string>();

  /**
   * The text that describes the image to assistive technologies.
   */
  public readonly label = input.required<string>();

  protected readonly image = linkedSignal({
    source: this.value,
    computation: drawQrCode,
  });
}
