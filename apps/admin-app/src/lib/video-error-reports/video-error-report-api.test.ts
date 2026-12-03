import * as apiClient from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { listVideoErrorReports } from './video-error-report-api';

vi.mock('@tedu-market/api-client', () => ({ getApiV1VideoErrorReports: vi.fn() }));

const asResult = (value: unknown) => value as never;

const dto = {
  videoErrorReportId: 'r1',
  lessonId: 'l1',
  lessonTitle: 'Bài 1',
  courseId: 'c1',
  courseTitle: 'React cơ bản',
  studentId: 's1',
  studentEmail: 'hv@example.com',
  videoProcessingStatus: 'Failed',
  createdAt: '2026-12-03T01:00:00Z',
};

describe('video-error-report-api', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('returns reports with numeric paging when listing succeeds', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1VideoErrorReports).mockResolvedValue(
      asResult({
        response: { ok: true, status: 200 },
        data: { items: [dto], pageNumber: '2', pageSize: '20', totalCount: '21' },
      }),
    );

    // Act
    const result = await listVideoErrorReports(2);

    // Assert
    expect(apiClient.getApiV1VideoErrorReports).toHaveBeenCalledWith({
      query: { pageNumber: 2, pageSize: 20 },
    });
    expect(result).toEqual({
      isSuccess: true,
      value: {
        items: [
          {
            videoErrorReportId: 'r1',
            lessonId: 'l1',
            lessonTitle: 'Bài 1',
            courseId: 'c1',
            courseTitle: 'React cơ bản',
            studentEmail: 'hv@example.com',
            videoProcessingStatus: 'Failed',
            createdAt: '2026-12-03T01:00:00Z',
          },
        ],
        pageNumber: 2,
        pageSize: 20,
        totalCount: 21,
      },
    });
  });

  it('maps an empty video status to null when the video was deleted', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1VideoErrorReports).mockResolvedValue(
      asResult({
        response: { ok: true, status: 200 },
        data: {
          items: [{ ...dto, videoProcessingStatus: '' }],
          pageNumber: 1,
          pageSize: 20,
          totalCount: 1,
        },
      }),
    );

    // Act
    const result = await listVideoErrorReports(1);

    // Assert
    expect(result.isSuccess && result.value.items[0]?.videoProcessingStatus).toBeNull();
  });

  it('returns failure when the response is not ok', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1VideoErrorReports).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 }, error: {} }),
    );

    // Act
    const result = await listVideoErrorReports(1);

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });
});
