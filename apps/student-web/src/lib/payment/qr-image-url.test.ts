import { describe, expect, it } from 'vitest';
import { buildQrImageUrl } from './qr-image-url';

const INPUT = {
  bankBin: '970436',
  accountNumber: '0011223344',
  accountName: 'TEDU MARKET',
  amount: 1200000,
  transferContent: 'ABCD2345XY',
};

describe('buildQrImageUrl', () => {
  it('puts bank, account, name, amount and transfer content in order when building the url', () => {
    // Arrange / Act
    const url = buildQrImageUrl(INPUT);

    // Assert
    expect(url).toBe(
      'https://vietqr.co/api/generate/vcb/0011223344/TEDU%20MARKET/1200000/ABCD2345XY?style=2&logo=1&isMask=0',
    );
  });

  it('falls back to the BIN when the bank has no short code', () => {
    // Arrange / Act
    const url = buildQrImageUrl({ ...INPUT, bankBin: '999999' });

    // Assert
    expect(url).toContain('/generate/999999/');
  });

  it('accepts a decimal string amount and rounds it down when the api sends numbers as strings', () => {
    // Arrange / Act
    const url = buildQrImageUrl({ ...INPUT, amount: '250000.00' });

    // Assert
    expect(url).toContain('/250000/');
  });

  it('encodes reserved characters in the account name when building the url', () => {
    // Arrange / Act
    const url = buildQrImageUrl({ ...INPUT, accountName: 'A/B?C' });

    // Assert
    expect(url).toContain('/A%2FB%3FC/');
  });
});
