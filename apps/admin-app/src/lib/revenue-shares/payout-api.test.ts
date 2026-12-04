import * as apiClient from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createPayout, listInstructorBalances, listPayouts } from './payout-api';

vi.mock('@tedu-market/api-client', () => ({
  getApiV1InstructorBalances: vi.fn(),
  getApiV1Payouts: vi.fn(),
  postApiV1Payouts: vi.fn(),
}));

const asResult = (value: unknown) => value as never;

describe('payout-api', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('returns instructors with numeric balances when listing balances succeeds', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1InstructorBalances).mockResolvedValue(
      asResult({
        response: { ok: true, status: 200 },
        data: [
          { instructorProfileId: 'p1', instructorDisplayName: 'Lan', balance: '1200000' },
          { instructorProfileId: 'p2', instructorDisplayName: null, balance: 0 },
        ],
      }),
    );

    // Act
    const result = await listInstructorBalances();

    // Assert
    expect(result).toEqual({
      isSuccess: true,
      value: [
        { instructorProfileId: 'p1', instructorDisplayName: 'Lan', balance: 1200000 },
        { instructorProfileId: 'p2', instructorDisplayName: null, balance: 0 },
      ],
    });
  });

  it('returns failure when listing balances responds with an error status', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1InstructorBalances).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 }, error: {} }),
    );

    // Act
    const result = await listInstructorBalances();

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });

  it('returns payouts with numeric amounts and paging when listing succeeds', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1Payouts).mockResolvedValue(
      asResult({
        response: { ok: true, status: 200 },
        data: {
          items: [
            {
              payoutId: 'o1',
              instructorProfileId: 'p1',
              instructorDisplayName: 'Lan',
              amount: '50000',
              createdByUserId: 'u1',
              createdAt: '2026-12-04T01:00:00Z',
            },
          ],
          pageNumber: '2',
          pageSize: '20',
          totalCount: '21',
        },
      }),
    );

    // Act
    const result = await listPayouts(2);

    // Assert
    expect(apiClient.getApiV1Payouts).toHaveBeenCalledWith({
      query: { pageNumber: 2, pageSize: 20 },
    });
    expect(result).toEqual({
      isSuccess: true,
      value: {
        items: [
          {
            payoutId: 'o1',
            instructorDisplayName: 'Lan',
            amount: 50000,
            createdAt: '2026-12-04T01:00:00Z',
          },
        ],
        pageNumber: 2,
        pageSize: 20,
        totalCount: 21,
      },
    });
  });

  it('returns failure when listing payouts responds with an error status', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1Payouts).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 }, error: {} }),
    );

    // Act
    const result = await listPayouts(1);

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });

  it('returns the new balance when creating a payout succeeds', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1Payouts).mockResolvedValue(
      asResult({ response: { ok: true, status: 200 }, data: { balance: '40000' } }),
    );

    // Act
    const result = await createPayout('p1', 30000);

    // Assert
    expect(apiClient.postApiV1Payouts).toHaveBeenCalledWith({
      body: { instructorProfileId: 'p1', amount: 30000 },
    });
    expect(result).toEqual({ isSuccess: true, balance: 40000 });
  });

  it('returns ExceedsBalance when the server rejects an amount over the balance', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1Payouts).mockResolvedValue(
      asResult({
        response: { ok: false, status: 400 },
        error: { errorCode: 'PAYOUT_EXCEEDS_BALANCE' },
      }),
    );

    // Act
    const result = await createPayout('p1', 30000);

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'ExceedsBalance' });
  });

  it('returns NotFound when the instructor no longer exists', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1Payouts).mockResolvedValue(
      asResult({ response: { ok: false, status: 404 }, error: {} }),
    );

    // Act
    const result = await createPayout('p1', 30000);

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'NotFound' });
  });

  it('returns Other when creating fails for another reason', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1Payouts).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 }, error: undefined }),
    );

    // Act
    const result = await createPayout('p1', 30000);

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'Other' });
  });
});
