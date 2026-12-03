import * as apiClient from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { listManagedOrders, resolveOrder } from './order-api';

vi.mock('@tedu-market/api-client', () => ({
  getApiV1ManagedOrders: vi.fn(),
  postApiV1OrdersByOrderIdResolution: vi.fn(),
}));

const ok = { ok: true, status: 200 };
const asResult = (value: unknown) => value as never;

const dto = {
  orderId: 'o1',
  orderCode: 'DH-1',
  status: 'OnHold',
  studentId: 's1',
  studentEmail: 'hv@example.com',
  transferContent: 'DH-1',
  items: [{ courseId: 'k1', courseTitle: 'React', price: '500000', finalPrice: '400000' }],
  couponCode: 'SALE',
  listTotal: '500000',
  discountAmount: '100000',
  finalPrice: '400000',
  createdAt: '2026-12-01T01:00:00Z',
  expiresAt: '2026-12-01T01:15:00Z',
  amountDiscrepancies: [
    {
      expectedAmount: '400000',
      receivedAmount: '300000',
      amount: '-100000',
      recordedAt: '2026-12-01T01:05:00Z',
    },
  ],
};

describe('order-api', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('returns orders with numeric money when listing succeeds', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1ManagedOrders).mockResolvedValue(
      asResult({
        response: ok,
        data: { items: [dto], pageNumber: '1', pageSize: '20', totalCount: '1' },
      }),
    );

    // Act
    const result = await listManagedOrders(1, 'OnHold');

    // Assert
    expect(apiClient.getApiV1ManagedOrders).toHaveBeenCalledWith({
      query: { pageNumber: 1, pageSize: 20, status: 'OnHold' },
    });
    expect(result).toEqual({
      isSuccess: true,
      value: {
        items: [
          {
            orderId: 'o1',
            orderCode: 'DH-1',
            status: 'OnHold',
            studentEmail: 'hv@example.com',
            transferContent: 'DH-1',
            items: [{ courseId: 'k1', courseTitle: 'React', price: 500000, finalPrice: 400000 }],
            couponCode: 'SALE',
            listTotal: 500000,
            discountAmount: 100000,
            finalPrice: 400000,
            createdAt: '2026-12-01T01:00:00Z',
            expiresAt: '2026-12-01T01:15:00Z',
            amountDiscrepancies: [
              {
                expectedAmount: 400000,
                receivedAmount: 300000,
                amount: -100000,
                recordedAt: '2026-12-01T01:05:00Z',
              },
            ],
          },
        ],
        pageNumber: 1,
        pageSize: 20,
        totalCount: 1,
      },
    });
  });

  it('omits the status filter when listing every status', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1ManagedOrders).mockResolvedValue(
      asResult({ response: ok, data: { items: [], pageNumber: 2, pageSize: 20, totalCount: 0 } }),
    );

    // Act
    await listManagedOrders(2, null);

    // Assert
    expect(apiClient.getApiV1ManagedOrders).toHaveBeenCalledWith({
      query: { pageNumber: 2, pageSize: 20 },
    });
  });

  it('returns failure when listing fails', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1ManagedOrders).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    // Act
    const result = await listManagedOrders(1, null);

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });

  it('posts the target status when resolving an order', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1OrdersByOrderIdResolution).mockResolvedValue(
      asResult({ response: ok }),
    );

    // Act
    const result = await resolveOrder('o1', 'Paid');

    // Assert
    expect(apiClient.postApiV1OrdersByOrderIdResolution).toHaveBeenCalledWith({
      path: { orderId: 'o1' },
      body: { status: 'Paid' },
    });
    expect(result).toEqual({ isSuccess: true });
  });

  it.each(['ORDER_STATUS_CHANGED', 'ORDER_STATUS_UNCHANGED'])(
    'returns Changed when the API answers 400 %s',
    async (errorCode) => {
      // Arrange
      vi.mocked(apiClient.postApiV1OrdersByOrderIdResolution).mockResolvedValue(
        asResult({ response: { ok: false, status: 400 }, error: { errorCode } }),
      );

      // Act
      const result = await resolveOrder('o1', 'Cancelled');

      // Assert
      expect(result).toEqual({ isSuccess: false, failure: 'Changed' });
    },
  );

  it('returns Other when resolving fails for another reason', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1OrdersByOrderIdResolution).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    // Act
    const result = await resolveOrder('o1', 'Paid');

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'Other' });
  });
});
