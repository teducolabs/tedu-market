import { client } from '@tedu-market/api-client';
import { revalidatePath } from 'next/cache';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import {
  addCourseToCart,
  applyCartCoupon,
  removeCartCoupon,
  removeCourseFromCart,
} from './cart-actions';

vi.mock('next/cache', () => ({ revalidatePath: vi.fn() }));
vi.mock('../session/authorized-request', () => ({ getAuthorizedRequestOptions: vi.fn() }));

const CART = {
  items: [],
  couponCode: null,
  listTotal: 0,
  discountAmount: 0,
  finalPrice: 0,
  couponIssue: null,
};

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

function stubApi(response: Response) {
  const fetchMock = vi.fn<(request: Request) => Promise<Response>>(() => Promise.resolve(response));
  client.setConfig({ fetch: fetchMock as unknown as typeof fetch });
  return fetchMock;
}

describe('cart actions', () => {
  beforeEach(() => {
    vi.mocked(revalidatePath).mockClear();
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue({
      baseUrl: 'https://api.example.com',
      headers: { Authorization: 'Bearer token-1' },
    });
  });

  it('posts the course with the bearer token and refreshes pages when adding to cart', async () => {
    // Arrange
    const fetchMock = stubApi(jsonResponse({ ...CART, items: [{ courseId: 'k1' }] }));

    // Act
    const result = await addCourseToCart('k1');

    // Assert
    const request = fetchMock.mock.calls[0]?.[0];
    expect(request?.method).toBe('POST');
    expect(new URL(request?.url ?? '').pathname).toBe('/api/v1/cart/items');
    expect(request?.headers.get('Authorization')).toBe('Bearer token-1');
    expect(await request?.clone().json()).toEqual({ courseId: 'k1' });
    expect(result.isSuccess).toBe(true);
    expect(revalidatePath).toHaveBeenCalledWith('/', 'layout');
  });

  it('asks to sign in without calling the API when the visitor is a guest', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);
    const fetchMock = stubApi(jsonResponse(CART));

    // Act
    const result = await addCourseToCart('k1');

    // Assert
    expect(result).toMatchObject({ isSuccess: false, isSignInRequired: true });
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('flags an owned course with the Vietnamese message when the API answers COURSE_ALREADY_OWNED', async () => {
    // Arrange
    stubApi(jsonResponse({ errorCode: 'COURSE_ALREADY_OWNED' }, 400));

    // Act
    const result = await addCourseToCart('k1');

    // Assert
    expect(result).toEqual({
      isSuccess: false,
      message: 'Bạn đã sở hữu khóa này.',
      isSignInRequired: false,
      isCourseOwned: true,
    });
    expect(revalidatePath).not.toHaveBeenCalled();
  });

  it('asks to sign in when the API answers 401 because the session expired', async () => {
    // Arrange
    stubApi(jsonResponse({}, 401));

    // Act
    const result = await removeCourseFromCart('k1');

    // Assert
    expect(result).toMatchObject({ isSuccess: false, isSignInRequired: true });
  });

  it('shows a generic message without the status when the API fails with 500', async () => {
    // Arrange
    stubApi(jsonResponse({ errorCode: 'INTERNAL_ERROR' }, 500));

    // Act
    const result = await removeCartCoupon();

    // Assert
    expect(result).toMatchObject({
      isSuccess: false,
      message: 'Có sự cố xảy ra. Bạn thử lại sau ít phút.',
    });
  });

  it('returns the Coupon reason when applying an expired Coupon', async () => {
    // Arrange
    const fetchMock = stubApi(jsonResponse({ errorCode: 'COUPON_EXPIRED' }, 400));

    // Act
    const result = await applyCartCoupon('HETHAN');

    // Assert
    const request = fetchMock.mock.calls[0]?.[0];
    expect(request?.method).toBe('PUT');
    expect(await request?.clone().json()).toEqual({ code: 'HETHAN' });
    expect(result).toMatchObject({
      isSuccess: false,
      message: 'Coupon đã hết hạn. Bạn thử Coupon khác nhé.',
    });
  });

  it('calls DELETE on the course and on the Coupon', async () => {
    // Arrange
    const fetchMock = stubApi(jsonResponse(CART));

    // Act
    await removeCourseFromCart('k1');
    await removeCartCoupon();

    // Assert
    const calls = fetchMock.mock.calls.map(([request]) => [
      request.method,
      new URL(request.url).pathname,
    ]);
    expect(calls).toEqual([
      ['DELETE', '/api/v1/cart/items/k1'],
      ['DELETE', '/api/v1/cart/coupon'],
    ]);
  });

  it('explains that the account cannot use the cart when the API answers 403', async () => {
    // Arrange
    stubApi(jsonResponse({}, 403));

    // Act
    const result = await addCourseToCart('k1');

    // Assert
    expect(result).toMatchObject({
      isSuccess: false,
      message: 'Tài khoản này không dùng được Giỏ hàng.',
    });
  });
});
