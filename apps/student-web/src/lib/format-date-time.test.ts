import { describe, expect, it } from 'vitest';
import { formatDateTime } from './format-date-time';

describe('formatDateTime', () => {
  it('formats as dd/MM/yyyy HH:mm in GMT+7', () => {
    // Arrange / Act
    const text = formatDateTime('2026-12-01T17:30:00Z');

    // Assert
    expect(text).toBe('02/12/2026 00:30');
  });

  it('returns an empty string for an invalid value', () => {
    // Arrange / Act / Assert
    expect(formatDateTime('khong-phai-ngay')).toBe('');
  });
});
