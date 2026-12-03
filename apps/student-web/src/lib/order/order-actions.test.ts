import { client } from '@tedu-market/api-client';
import { revalidatePath } from 'next/cache';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import { areCoursesEnrolled, checkoutCart, getOrderStatus } from './order-actions';
import { RATE_LIMITED_MESSAGE } from './order-error-messages';

vi.mock('next/cache', () => ({ revalidatePath: vi.fn() }));
vi.mock('../session/authorized-request', () => ({ getAuthorizedRequestOptions: vi.fn() }));

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

function stubApi(...responses: Response[]) {
  const queue = [...responses];
  const fetchMock = vi.fn<(request: Request) => Promise<Response>>(() =>
    Promise.resolve(queue.shift() ?? jsonResponse({}, 500)),
  );
  client.setConfig({ fetch: fetchMock as unknown as typeof fetch });
  return fetchMock;
}

describe('order actions', () => {
  beforeEach(() => {
    vi.mocked(revalidatePath).mockClear();
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue({
      baseUrl: 'https://api.example.com',
      headers: { Authorization: 'Bearer token-1' },
    });
  });

  it('posts the Idempotency-Key with the bearer token and refreshes pages when checking out', async () => {
    // Arrange
    const fetchMock = stubApi(jsonResponse({ orderId: 'don-1' }));

    // Act
    const result = await checkoutCart('key-1');

    // Assert
    const request = fetchMock.mock.calls[0]?.[0];
    expect(request?.method).toBe('POST');
    expect(new URL(request?.url ?? '').pathname).toBe('/api/v1/orders');
    expect(request?.headers.get('Idempotency-Key')).toBe('key-1');
    expect(request?.headers.get('Authorization')).toBe('Bearer token-1');
    expect(result).toEqual({ isSuccess: true, orderId: 'don-1' });
    expect(revalidatePath).toHaveBeenCalledWith('/', 'layout');
  });

  it('retries once with the same key when a parallel request wins with 409', async () => {
    // Arrange
    const fetchMock = stubApi(
      jsonResponse({ errorCode: 'CONFLICT' }, 409),
      jsonResponse({ orderId: 'don-1' }),
    );

    // Act
    const result = await checkoutCart('key-1');

    // Assert
    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(fetchMock.mock.calls[1]?.[0].headers.get('Idempotency-Key')).toBe('key-1');
    expect(result).toEqual({ isSuccess: true, orderId: 'don-1' });
  });

  it('returns the rate limit message when checkout gets 429', async () => {
    // Arrange
    stubApi(jsonResponse({ errorCode: 'RATE_LIMITED' }, 429));

    // Act
    const result = await checkoutCart('key-1');

    // Assert
    expect(result).toEqual({
      isSuccess: false,
      message: RATE_LIMITED_MESSAGE,
      isSignInRequired: false,
    });
    expect(revalidatePath).not.toHaveBeenCalled();
  });

  it('returns a Vietnamese message without the error code when the cart has an unavailable course', async () => {
    // Arrange
    stubApi(jsonResponse({ errorCode: 'COURSE_NOT_AVAILABLE' }, 400));

    // Act
    const result = await checkoutCart('key-1');

    // Assert
    expect(result.isSuccess).toBe(false);
    expect(result).toMatchObject({
      message: expect.stringContaining('không còn được bán') as unknown,
    });
  });

  it('asks for sign in when the session is missing', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);

    // Act
    const result = await checkoutCart('key-1');

    // Assert
    expect(result).toMatchObject({ isSuccess: false, isSignInRequired: true });
  });

  it('returns the status of the order when polling', async () => {
    // Arrange
    stubApi(jsonResponse({ orderId: 'don-1', status: 'Paid' }));

    // Act
    const result = await getOrderStatus('don-1');

    // Assert
    expect(result).toEqual({ isSuccess: true, status: 'Paid' });
  });

  it('reports failure when polling gets an error', async () => {
    // Arrange
    stubApi(jsonResponse({}, 500));

    // Act
    const result = await getOrderStatus('don-1');

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });

  it('is true only when every course of the order has an Enrollment', async () => {
    // Arrange
    stubApi(
      jsonResponse([{ courseId: 'k1' }]),
      jsonResponse([{ courseId: 'k1' }, { courseId: 'k2' }]),
    );

    // Act
    const isPartiallyEnrolled = await areCoursesEnrolled(['k1', 'k2']);
    const isFullyEnrolled = await areCoursesEnrolled(['k1', 'k2']);

    // Assert
    expect(isPartiallyEnrolled).toBe(false);
    expect(isFullyEnrolled).toBe(true);
  });
});
