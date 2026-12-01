export type VideoProcessingStatus = 'Processing' | 'Ready' | 'Failed';

/** Đổi chuỗi trạng thái từ API sang giá trị đã biết; giá trị lạ coi là đang xử lý. */
export function toVideoProcessingStatus(value: string): VideoProcessingStatus {
  return value === 'Ready' || value === 'Failed' ? value : 'Processing';
}
