import {
  getApiV1CoursesByCourseIdLessonsByLessonIdVideo,
  type VideoDto,
} from '@tedu-market/api-client';
import { getApiRequestContext } from '../api-client';
import { toVideoProcessingStatus, type VideoProcessingStatus } from './video-status';

export type { VideoProcessingStatus } from './video-status';

export interface VideoItem {
  videoId: string;
  lessonId: string;
  videoProcessingStatus: VideoProcessingStatus;
  sizeBytes: number;
}

export type VideoLoadResult =
  { kind: 'Found'; video: VideoItem } | { kind: 'None' } | { kind: 'Error' };

export type UploadResult =
  | { kind: 'Success'; video: VideoItem }
  | { kind: 'Rejected'; message: string }
  | { kind: 'Interrupted' }
  | { kind: 'Cancelled' };

export const VIDEO_MAX_BYTES = 1024 * 1024 * 1024;
export const INVALID_VIDEO_MESSAGE = 'Chỉ nhận video mp4, tối đa 1 GB.';

const UPLOAD_REJECTED_MESSAGE = 'Không thể tải lên Video. Bạn thử lại sau ít phút.';

/** Kiểm tra ngay khi chọn file (FR-35): chỉ đuôi `.mp4` và ≤ 1 GB; trả thông báo lỗi hoặc `null` nếu hợp lệ. */
export function validateVideoFile(file: Pick<File, 'name' | 'size'>): string | null {
  const isMp4 = file.name.toLowerCase().endsWith('.mp4');
  return isMp4 && file.size <= VIDEO_MAX_BYTES ? null : INVALID_VIDEO_MESSAGE;
}

function toVideoItem(dto: VideoDto): VideoItem {
  return {
    videoId: dto.videoId,
    lessonId: dto.lessonId,
    videoProcessingStatus: toVideoProcessingStatus(dto.videoProcessingStatus),
    sizeBytes: Number(dto.sizeBytes),
  };
}

/** Gọi `GET /api/v1/courses/{courseId}/lessons/{lessonId}/video` (FR-35): 404 nghĩa là Bài học chưa có Video. */
export async function getVideo(courseId: string, lessonId: string): Promise<VideoLoadResult> {
  const { data, response } = await getApiV1CoursesByCourseIdLessonsByLessonIdVideo({
    path: { courseId, lessonId },
  });
  if (response?.status === 404) {
    return { kind: 'None' };
  }
  if (response?.ok !== true || data === undefined) {
    return { kind: 'Error' };
  }
  return { kind: 'Found', video: toVideoItem(data) };
}

export interface UploadOptions {
  onProgress: (percent: number) => void;
  signal: AbortSignal;
}

function parseVideo(text: string): VideoItem | null {
  try {
    const dto = JSON.parse(text) as Partial<VideoDto>;
    return typeof dto.videoId === 'string' ? toVideoItem(dto as VideoDto) : null;
  } catch {
    return null;
  }
}

/**
 * Gọi `PUT /api/v1/courses/{courseId}/lessons/{lessonId}/video?fileName=` (FR-35) với thân request là chính file mp4.
 * Dùng XHR vì client sinh bằng fetch không báo tiến độ upload; vẫn lấy địa chỉ API và token từ cấu hình chung.
 */
export async function uploadVideo(
  courseId: string,
  lessonId: string,
  file: File,
  { onProgress, signal }: UploadOptions,
): Promise<UploadResult> {
  const { baseUrl, token } = await getApiRequestContext();
  const url = `${baseUrl}/api/v1/courses/${encodeURIComponent(courseId)}/lessons/${encodeURIComponent(lessonId)}/video?fileName=${encodeURIComponent(file.name)}`;
  return new Promise<UploadResult>((resolve) => {
    if (signal.aborted) {
      resolve({ kind: 'Cancelled' });
      return;
    }
    const request = new XMLHttpRequest();
    request.open('PUT', url);
    if (token !== null) {
      request.setRequestHeader('Authorization', `Bearer ${token}`);
    }
    request.upload.onprogress = (event) => {
      if (event.lengthComputable && event.total > 0) {
        onProgress(Math.min(100, Math.floor((event.loaded / event.total) * 100)));
      }
    };
    request.onload = () => {
      const video =
        request.status >= 200 && request.status < 300 ? parseVideo(request.responseText) : null;
      if (video !== null) {
        resolve({ kind: 'Success', video });
      } else if (request.status === 400) {
        resolve({ kind: 'Rejected', message: INVALID_VIDEO_MESSAGE });
      } else if (request.status >= 500 || request.status === 0) {
        resolve({ kind: 'Interrupted' });
      } else {
        resolve({ kind: 'Rejected', message: UPLOAD_REJECTED_MESSAGE });
      }
    };
    request.onerror = () => {
      resolve({ kind: 'Interrupted' });
    };
    request.ontimeout = request.onerror;
    request.onabort = () => {
      resolve({ kind: 'Cancelled' });
    };
    signal.addEventListener('abort', () => {
      request.abort();
    });
    request.send(file);
  });
}
