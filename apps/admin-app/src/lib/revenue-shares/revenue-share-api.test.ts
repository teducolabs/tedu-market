import * as apiClient from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { approveRevenueShare, listPendingShares } from './revenue-share-api';

vi.mock('@tedu-market/api-client', () => ({
  getApiV1RevenueSharesPending: vi.fn(),
  postApiV1RevenueSharesByRevenueShareIdApproval: vi.fn(),
}));

const asResult = (value: unknown) => value as never;

const dto = {
  revenueShareId: 's1',
  orderCode: 'TM123',
  courseId: 'c1',
  courseTitle: 'React cơ bản',
  instructorProfileId: 'p1',
  instructorDisplayName: 'Lan',
  amount: '70000',
  shareRate: 70,
  createdAt: '2026-12-04T01:00:00Z',
};

describe('revenue-share-api', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('returns pending shares with numeric amounts and paging when listing succeeds', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1RevenueSharesPending).mockResolvedValue(
      asResult({
        response: { ok: true, status: 200 },
        data: { items: [dto], pageNumber: '2', pageSize: '20', totalCount: '21' },
      }),
    );

    // Act
    const result = await listPendingShares(2);

    // Assert
    expect(apiClient.getApiV1RevenueSharesPending).toHaveBeenCalledWith({
      query: { pageNumber: 2, pageSize: 20 },
    });
    expect(result).toEqual({
      isSuccess: true,
      value: {
        items: [
          {
            revenueShareId: 's1',
            orderCode: 'TM123',
            courseTitle: 'React cơ bản',
            instructorDisplayName: 'Lan',
            amount: 70000,
            shareRate: 70,
            createdAt: '2026-12-04T01:00:00Z',
          },
        ],
        pageNumber: 2,
        pageSize: 20,
        totalCount: 21,
      },
    });
  });

  it('returns failure when listing responds with an error status', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1RevenueSharesPending).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 }, error: {} }),
    );

    // Act
    const result = await listPendingShares(1);

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });

  it('returns the new balance when approving succeeds', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1RevenueSharesByRevenueShareIdApproval).mockResolvedValue(
      asResult({ response: { ok: true, status: 200 }, data: { balance: '170000' } }),
    );

    // Act
    const result = await approveRevenueShare('s1');

    // Assert
    expect(apiClient.postApiV1RevenueSharesByRevenueShareIdApproval).toHaveBeenCalledWith({
      path: { revenueShareId: 's1' },
    });
    expect(result).toEqual({ isSuccess: true, balance: 170000 });
  });

  it('returns AlreadyApproved when the share was approved before', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1RevenueSharesByRevenueShareIdApproval).mockResolvedValue(
      asResult({
        response: { ok: false, status: 400 },
        error: { errorCode: 'REVENUE_SHARE_ALREADY_APPROVED' },
      }),
    );

    // Act
    const result = await approveRevenueShare('s1');

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'AlreadyApproved' });
  });

  it('returns AlreadyApproved when the share no longer exists', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1RevenueSharesByRevenueShareIdApproval).mockResolvedValue(
      asResult({ response: { ok: false, status: 404 }, error: {} }),
    );

    // Act
    const result = await approveRevenueShare('s1');

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'AlreadyApproved' });
  });

  it('returns Other when approving fails for another reason', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1RevenueSharesByRevenueShareIdApproval).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 }, error: undefined }),
    );

    // Act
    const result = await approveRevenueShare('s1');

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'Other' });
  });
});
