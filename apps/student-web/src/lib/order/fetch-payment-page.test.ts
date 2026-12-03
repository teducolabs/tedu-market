import { client } from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import { fetchPaymentPage, PaymentPageLoadError } from './fetch-payment-page';

vi.mock('../session/authorized-request', () => ({ getAuthorizedRequestOptions: vi.fn() }));

const ORDER = { orderId: 'don-1', orderCode: 'ABCD2345XY', status: 'New', items: [] };
const PAYMENT = { orderId: 'don-1', transferContent: 'ABCD2345XY', amount: 100000 };

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

function stubApi(...responses: Response[]) {
  const queue = [...responses];
  client.setConfig({
    fetch: () => Promise.resolve(queue.shift() ?? jsonResponse({}, 500)),
  });
}

describe('fetchPaymentPage', () => {
  beforeEach(() => {
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue({
      baseUrl: 'https://api.example.com',
      headers: { Authorization: 'Bearer token-1' },
    });
  });

  it('returns the order with its payment when the order is New', async () => {
    // Arrange
    stubApi(jsonResponse(ORDER), jsonResponse(PAYMENT));

    // Act
    const data = await fetchPaymentPage('don-1');

    // Assert
    expect(data).toMatchObject({ kind: 'Loaded', payment: { transferContent: 'ABCD2345XY' } });
  });

  it('skips the payment request when the order is not New', async () => {
    // Arrange
    stubApi(jsonResponse({ ...ORDER, status: 'Paid' }));

    // Act
    const data = await fetchPaymentPage('don-1');

    // Assert
    expect(data).toMatchObject({ kind: 'Loaded', payment: null, order: { status: 'Paid' } });
  });

  it('treats a New order that is not payable as Expired', async () => {
    // Arrange
    stubApi(jsonResponse(ORDER), jsonResponse({ errorCode: 'ORDER_NOT_PAYABLE' }, 400));

    // Act
    const data = await fetchPaymentPage('don-1');

    // Assert
    expect(data).toMatchObject({ kind: 'Loaded', payment: null, order: { status: 'Expired' } });
  });

  it('reports rate limiting when the payment request gets 429', async () => {
    // Arrange
    stubApi(jsonResponse(ORDER), jsonResponse({ errorCode: 'RATE_LIMITED' }, 429));

    // Act
    const data = await fetchPaymentPage('don-1');

    // Assert
    expect(data).toEqual({ kind: 'RateLimited' });
  });

  it('reports no order when the order belongs to someone else or does not exist', async () => {
    // Arrange
    stubApi(jsonResponse({}, 404));

    // Act
    const data = await fetchPaymentPage('don-1');

    // Assert
    expect(data).toEqual({ kind: 'NoOrder' });
  });

  it('requires sign in for guests', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);

    // Act
    const data = await fetchPaymentPage('don-1');

    // Assert
    expect(data).toEqual({ kind: 'SignInRequired' });
  });

  it('throws a generic error when the order request fails', async () => {
    // Arrange
    stubApi(jsonResponse({}, 500));

    // Act
    const act = fetchPaymentPage('don-1');

    // Assert
    await expect(act).rejects.toBeInstanceOf(PaymentPageLoadError);
  });
});
