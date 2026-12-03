import { client } from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import {
  fetchOrderHistory,
  OrderHistoryLoadError,
  parseOrderHistoryPage,
} from './fetch-order-history';

vi.mock('../session/authorized-request', () => ({ getAuthorizedRequestOptions: vi.fn() }));

const AUTHORIZED = {
  baseUrl: 'https://api.example.com',
  headers: { Authorization: 'Bearer token-1' },
};

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

describe('fetchOrderHistory', () => {
  beforeEach(() => {
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(AUTHORIZED);
  });

  it('requests the page with the bearer token and returns the orders', async () => {
    // Arrange
    const fetchMock = vi.fn<(request: Request) => Promise<Response>>(() =>
      Promise.resolve(
        jsonResponse({ items: [{ orderId: 'd1' }], pageNumber: 2, pageSize: 20, totalCount: 21 }),
      ),
    );
    client.setConfig({ fetch: fetchMock as unknown as typeof fetch });

    // Act
    const data = await fetchOrderHistory(2);

    // Assert
    const request = fetchMock.mock.calls[0]?.[0];
    expect(request?.url).toBe('https://api.example.com/api/v1/orders?pageNumber=2&pageSize=20');
    expect(request?.headers.get('Authorization')).toBe('Bearer token-1');
    expect(data).toEqual({ orders: [{ orderId: 'd1' }], totalCount: 21, pageNumber: 2 });
  });

  it('returns null without calling the API when the visitor is a guest', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);
    const fetchMock = vi.fn();
    client.setConfig({ fetch: fetchMock });

    // Act
    const data = await fetchOrderHistory(1);

    // Assert
    expect(data).toBeNull();
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('returns null when the API answers 401', async () => {
    // Arrange
    client.setConfig({
      fetch: () => Promise.resolve(new Response(null, { status: 401 })),
    });

    // Act
    const data = await fetchOrderHistory(1);

    // Assert
    expect(data).toBeNull();
  });

  it('throws OrderHistoryLoadError when the API fails', async () => {
    // Arrange
    client.setConfig({
      fetch: () => Promise.resolve(new Response(null, { status: 500 })),
    });

    // Act / Assert
    await expect(fetchOrderHistory(1)).rejects.toBeInstanceOf(OrderHistoryLoadError);
  });
});

describe('parseOrderHistoryPage', () => {
  it.each([
    [undefined, 1],
    ['3', 3],
    [['4', '5'], 4],
    ['0', 1],
    ['abc', 1],
  ])('maps %j to page %i', (value, expected) => {
    // Arrange / Act / Assert
    expect(parseOrderHistoryPage(value)).toBe(expected);
  });
});
