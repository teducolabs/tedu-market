import { describe, expect, it } from 'vitest';
import {
  GENERIC_ERROR_MESSAGE,
  getCartErrorMessage,
  readProblemDetails,
} from './cart-error-messages';

describe('getCartErrorMessage', () => {
  it('returns the specific Vietnamese message when errorCode is a known Coupon error', () => {
    // Arrange / Act
    const message = getCartErrorMessage('COUPON_EXPIRED');

    // Assert
    expect(message).toBe('Coupon đã hết hạn. Bạn thử Coupon khác nhé.');
  });

  it('returns the generic message without leaking the code when errorCode is unknown', () => {
    // Arrange / Act
    const message = getCartErrorMessage('SOMETHING_NEW');

    // Assert
    expect(message).toBe(GENERIC_ERROR_MESSAGE);
    expect(message).not.toContain('SOMETHING_NEW');
  });

  it('returns the generic message when errorCode is missing', () => {
    // Arrange / Act / Assert
    expect(getCartErrorMessage(undefined)).toBe(GENERIC_ERROR_MESSAGE);
  });
});

describe('readProblemDetails', () => {
  it('reads errorCode and field errors when the body is ProblemDetails', () => {
    // Arrange / Act
    const problem = readProblemDetails({ errorCode: 'INVALID_REQUEST', errors: { code: ['x'] } });

    // Assert
    expect(problem).toEqual({ errorCode: 'INVALID_REQUEST', errors: { code: ['x'] } });
  });

  it('returns an empty object when the body is not an object', () => {
    // Arrange / Act / Assert
    expect(readProblemDetails('lỗi')).toEqual({});
    expect(readProblemDetails(undefined)).toEqual({});
  });
});
