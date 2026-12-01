import { client } from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import { CartLoadError, fetchCart, fetchCartCount } from './fetch-cart';

vi.mock('../session/authorized-request', () => ({ getAuthorizedRequestOptions: vi.fn() }));

const AUTHORIZED = {
  baseUrl: 'https://api.example.com',
  headers: { Authorization: 'Bearer token-1' },
};
const CART = {
  items: [{ courseId: 'k1' }, { courseId: 'k2' }],
  couponCode: null,
  listTotal: 300000,
  discountAmount: 0,
  finalPrice: 300000,
  couponIssue: null,
};

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

describe('fetchCart', () => {
  beforeEach(() => {
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(AUTHORIZED);
  });

  it('calls the API with the bearer token and returns the cart when signed in', async () => {
    // Arrange
    const fetchMock = vi.fn<(request: Request) => Promise<Response>>(() =>
      Promise.resolve(jsonResponse(CART)),
    );
    client.setConfig({ fetch: fetchMock as unknown as typeof fetch });

    // Act
    const cart = await fetchCart();

    // Assert
    const request = fetchMock.mock.calls[0]?.[0];
    expect(request?.url).toBe('https://api.example.com/api/v1/cart');
    expect(request?.headers.get('Authorization')).toBe('Bearer token-1');
    expect(cart?.items).toHaveLength(2);
  });

  it('returns null without calling the API when the visitor is a guest', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);
    const fetchMock = vi.fn();
    client.setConfig({ fetch: fetchMock });

    // Act
    const cart = await fetchCart();

    // Assert
    expect(cart).toBeNull();
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('returns null when the API answers 403 for an account without a cart', async () => {
    // Arrange
    client.setConfig({ fetch: () => Promise.resolve(jsonResponse({}, 403)) });

    // Act / Assert
    await expect(fetchCart()).resolves.toBeNull();
  });

  it('throws CartLoadError when the API answers 500', async () => {
    // Arrange
    client.setConfig({ fetch: () => Promise.resolve(jsonResponse({ title: 'x' }, 500)) });

    // Act / Assert
    await expect(fetchCart()).rejects.toBeInstanceOf(CartLoadError);
  });
});

describe('fetchCartCount', () => {
  beforeEach(() => {
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(AUTHORIZED);
  });

  it('returns the number of courses in the cart', async () => {
    // Arrange
    client.setConfig({ fetch: () => Promise.resolve(jsonResponse(CART)) });

    // Act / Assert
    await expect(fetchCartCount()).resolves.toBe(2);
  });

  it('returns 0 instead of failing the page when the cart cannot be loaded', async () => {
    // Arrange
    client.setConfig({ fetch: () => Promise.resolve(jsonResponse({}, 500)) });

    // Act / Assert
    await expect(fetchCartCount()).resolves.toBe(0);
  });
});
