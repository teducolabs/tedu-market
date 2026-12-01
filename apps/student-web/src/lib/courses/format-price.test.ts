import { describe, expect, it } from 'vitest';
import { formatPrice } from './format-price';

const NO_BREAK_SPACE = String.fromCodePoint(0xa0);

describe('formatPrice', () => {
  it.each([
    [1200000, '1.200.000 ₫'],
    ['350000', '350.000 ₫'],
    [0, '0 ₫'],
    ['abc', '0 ₫'],
  ])('formats %s as %s', (price, expected) => {
    // Arrange / Act
    const text = formatPrice(price).replaceAll(NO_BREAK_SPACE, ' ');

    // Assert
    expect(text).toBe(expected);
  });
});
