import { describe, expect, it } from 'vitest';
import { formatDateTime, formatPrice, groupPriceDigits, toPriceDigits } from './course-format';

describe('course-format', () => {
  it.each([
    [0, '0 ₫'],
    [999, '999 ₫'],
    [1200000, '1.200.000 ₫'],
  ])('formats price %i as %s', (price, expected) => {
    // Act / Assert
    expect(formatPrice(price).replaceAll(' ', ' ')).toBe(expected);
  });

  it('formats a UTC instant as dd/MM/yyyy HH:mm in GMT+7', () => {
    // Act / Assert
    expect(formatDateTime('2026-11-30T17:05:00Z')).toBe('01/12/2026 00:05');
  });

  it.each([
    ['', ''],
    ['abc', ''],
    ['1.200.000 ₫', '1200000'],
    ['007', '7'],
    ['0', '0'],
    ['-5', '5'],
    ['1234567890123456789', '123456789012345678'],
  ])('keeps only digits of %j', (text, expected) => {
    // Act / Assert
    expect(toPriceDigits(text)).toBe(expected);
  });

  it.each([
    ['', ''],
    ['5', '5'],
    ['1000', '1.000'],
    ['1200000', '1.200.000'],
  ])('groups digits %j with thousand separators', (digits, expected) => {
    // Act / Assert
    expect(groupPriceDigits(digits)).toBe(expected);
  });
});
