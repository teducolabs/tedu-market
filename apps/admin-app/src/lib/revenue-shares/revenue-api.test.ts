import * as apiClient from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getRevenueDashboard, startOfDay, startOfNextDay } from './revenue-api';

vi.mock('@tedu-market/api-client', () => ({ getApiV1Revenue: vi.fn() }));

const asResult = (value: unknown) => value as never;

describe('revenue-api', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('computes day boundaries in GMT+7 including month and year rollover', () => {
    // Act / Assert
    expect(startOfDay('2026-12-01')).toBe('2026-12-01T00:00:00+07:00');
    expect(startOfNextDay('2026-12-31')).toBe('2027-01-01T00:00:00+07:00');
    expect(startOfNextDay('2028-02-28')).toBe('2028-02-29T00:00:00+07:00');
  });

  it('sends no range when both dates are empty', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1Revenue).mockResolvedValue(
      asResult({ response: { ok: true }, data: { items: [], totalRevenue: 0 } }),
    );

    // Act
    await getRevenueDashboard('', '');

    // Assert
    expect(apiClient.getApiV1Revenue).toHaveBeenCalledWith({ query: {} });
  });

  it('sends the start of the from day and the start of the day after the to day', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1Revenue).mockResolvedValue(
      asResult({ response: { ok: true }, data: { items: [], totalRevenue: 0 } }),
    );

    // Act
    await getRevenueDashboard('2026-12-01', '2026-12-07');

    // Assert
    expect(apiClient.getApiV1Revenue).toHaveBeenCalledWith({
      query: { from: '2026-12-01T00:00:00+07:00', to: '2026-12-08T00:00:00+07:00' },
    });
  });

  it('returns rows with numeric values and the total when the call succeeds', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1Revenue).mockResolvedValue(
      asResult({
        response: { ok: true },
        data: {
          items: [
            {
              instructorProfileId: 'p1',
              instructorDisplayName: null,
              revenue: '100000',
              orderCount: '2',
              shareAmount: 70000,
              balance: '50000',
            },
          ],
          totalRevenue: '100000',
        },
      }),
    );

    // Act
    const result = await getRevenueDashboard('', '');

    // Assert
    expect(result).toEqual({
      isSuccess: true,
      value: {
        items: [
          {
            instructorProfileId: 'p1',
            instructorDisplayName: null,
            revenue: 100000,
            orderCount: 2,
            shareAmount: 70000,
            balance: 50000,
          },
        ],
        totalRevenue: 100000,
      },
    });
  });

  it('returns failure when the response is an error status', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1Revenue).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 }, error: {} }),
    );

    // Act
    const result = await getRevenueDashboard('', '');

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });
});
