import { describe, expect, it } from 'vitest';
import {
  formatDiscountPercent,
  isCouponExpired,
  toDateTimeLocalValue,
  toExpiresAtIso,
} from './coupon-format';

describe('coupon-format', () => {
  it('converts a GMT+7 local value to UTC ISO', () => {
    // Arrange / Act
    const iso = toExpiresAtIso('2026-12-31T23:59');

    // Assert
    expect(iso).toBe('2026-12-31T16:59:00.000Z');
  });

  it('returns null when the local value is blank or malformed', () => {
    // Arrange / Act / Assert
    expect(toExpiresAtIso('')).toBeNull();
    expect(toExpiresAtIso('31/12/2026')).toBeNull();
    expect(toExpiresAtIso('2026-13-45T99:99')).toBeNull();
  });

  it('converts a UTC ISO back to the GMT+7 local value', () => {
    // Arrange / Act
    const value = toDateTimeLocalValue('2026-12-31T16:59:00.000Z');

    // Assert
    expect(value).toBe('2026-12-31T23:59');
  });

  it('round-trips a local value through ISO', () => {
    // Arrange
    const local = '2027-01-01T00:00';

    // Act
    const roundTrip = toDateTimeLocalValue(toExpiresAtIso(local) ?? '');

    // Assert
    expect(roundTrip).toBe(local);
  });

  it('treats the expiry instant itself as expired', () => {
    // Arrange
    const expiresAt = '2026-12-01T10:00:00Z';

    // Act / Assert
    expect(isCouponExpired(expiresAt, new Date('2026-12-01T09:59:59Z'))).toBe(false);
    expect(isCouponExpired(expiresAt, new Date('2026-12-01T10:00:00Z'))).toBe(true);
    expect(isCouponExpired(expiresAt, new Date('2026-12-02T00:00:00Z'))).toBe(true);
  });

  it('formats the discount percent', () => {
    // Arrange / Act / Assert
    expect(formatDiscountPercent(20)).toBe('20%');
  });
});
