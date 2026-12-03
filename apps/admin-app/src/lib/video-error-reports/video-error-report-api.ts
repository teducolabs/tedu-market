import { getApiV1VideoErrorReports, type VideoErrorReportDto } from '@tedu-market/api-client';

export const VIDEO_ERROR_REPORTS_PAGE_SIZE = 20;

export type VideoProcessingStatus = 'Processing' | 'Ready' | 'Failed';

export interface VideoErrorReport {
  videoErrorReportId: string;
  lessonId: string;
  lessonTitle: string;
  courseId: string;
  courseTitle: string;
  studentEmail: string | null;
  videoProcessingStatus: VideoProcessingStatus | null;
  createdAt: string;
}

export interface VideoErrorReportPage {
  items: VideoErrorReport[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export type LoadResult<T> = { isSuccess: true; value: T } | { isSuccess: false };

function toVideoErrorReport(dto: VideoErrorReportDto): VideoErrorReport {
  return {
    videoErrorReportId: dto.videoErrorReportId,
    lessonId: dto.lessonId,
    lessonTitle: dto.lessonTitle,
    courseId: dto.courseId,
    courseTitle: dto.courseTitle,
    studentEmail: dto.studentEmail,
    // Chuỗi rỗng: Video đã bị xóa sau khi Học viên báo lỗi.
    videoProcessingStatus:
      dto.videoProcessingStatus === ''
        ? null
        : (dto.videoProcessingStatus as VideoProcessingStatus),
    createdAt: dto.createdAt,
  };
}

/** Gọi `GET /api/v1/video-error-reports` (Admin, FR-50): Báo lỗi video kèm Bài học, mới nhất trước. */
export async function listVideoErrorReports(
  pageNumber: number,
): Promise<LoadResult<VideoErrorReportPage>> {
  const { data, response } = await getApiV1VideoErrorReports({
    query: { pageNumber, pageSize: VIDEO_ERROR_REPORTS_PAGE_SIZE },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return {
    isSuccess: true,
    value: {
      items: data.items.map(toVideoErrorReport),
      pageNumber: Number(data.pageNumber),
      pageSize: Number(data.pageSize),
      totalCount: Number(data.totalCount),
    },
  };
}
