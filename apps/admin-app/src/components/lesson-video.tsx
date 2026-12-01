import { Badge, Button } from '@tedu-market/ui';
import { useEffect, useRef, useState, type ChangeEvent } from 'react';
import { getVideo, uploadVideo, validateVideoFile } from '../lib/videos/video-api';
import type { VideoProcessingStatus } from '../lib/videos/video-status';

export const VIDEO_POLLING_INTERVAL_MS = 5000;
export const UPLOAD_INTERRUPTED_MESSAGE = 'Tải lên bị gián đoạn';

type Upload =
  | { kind: 'Idle' }
  | { kind: 'Uploading'; file: File; percent: number }
  | { kind: 'Interrupted'; file: File }
  | { kind: 'Failed'; message: string };

export interface LessonVideoProps {
  courseId: string;
  lessonId: string;
  lessonTitle: string;
  /** Trạng thái lúc nạp danh sách Bài học (`null` nếu chưa có Video); sau đó component tự giữ trạng thái. */
  initialStatus: VideoProcessingStatus | null;
}

/** Video của một Bài học (FR-35): chọn mp4 (kiểm tra ngay), tiến độ %, Hủy, Tải lại và badge Trạng thái xử lý video. */
export function LessonVideo({ courseId, lessonId, lessonTitle, initialStatus }: LessonVideoProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const abortRef = useRef<AbortController | null>(null);
  const [status, setStatus] = useState<VideoProcessingStatus | null>(initialStatus);
  const [upload, setUpload] = useState<Upload>({ kind: 'Idle' });
  const [fileError, setFileError] = useState<string | undefined>(undefined);

  useEffect(() => {
    return () => {
      abortRef.current?.abort();
    };
  }, []);

  const isProcessing = status === 'Processing' && upload.kind !== 'Uploading';
  useEffect(() => {
    if (!isProcessing) {
      return;
    }
    const timer = setInterval(() => {
      void getVideo(courseId, lessonId).then((result) => {
        if (result.kind === 'Found') {
          setStatus(result.video.videoProcessingStatus);
        }
      });
    }, VIDEO_POLLING_INTERVAL_MS);
    return () => {
      clearInterval(timer);
    };
  }, [isProcessing, courseId, lessonId]);

  const start = async (file: File) => {
    const controller = new AbortController();
    abortRef.current = controller;
    setUpload({ kind: 'Uploading', file, percent: 0 });
    const result = await uploadVideo(courseId, lessonId, file, {
      signal: controller.signal,
      onProgress: (percent) => {
        setUpload({ kind: 'Uploading', file, percent });
      },
    });
    switch (result.kind) {
      case 'Success':
        setStatus(result.video.videoProcessingStatus);
        setUpload({ kind: 'Idle' });
        break;
      case 'Rejected':
        setUpload({ kind: 'Failed', message: result.message });
        break;
      case 'Interrupted':
        setUpload({ kind: 'Interrupted', file });
        break;
      case 'Cancelled':
        setUpload({ kind: 'Idle' });
        break;
    }
  };

  const onFileChosen = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    event.target.value = '';
    if (file === undefined) {
      return;
    }
    const error = validateVideoFile(file);
    setFileError(error ?? undefined);
    if (error === null) {
      void start(file);
    }
  };

  const isUploading = upload.kind === 'Uploading';
  const statusBadge =
    status === null ? null : status === 'Ready' ? (
      <Badge tone="success">Sẵn sàng</Badge>
    ) : status === 'Failed' ? (
      <Badge tone="error">Lỗi</Badge>
    ) : (
      <Badge tone="warning" isBusy>
        Đang xử lý
      </Badge>
    );

  return (
    <div className="flex w-full flex-col gap-2 pl-14">
      <div className="flex flex-wrap items-center gap-3">
        {statusBadge}
        {status === null && !isUploading ? (
          <span className="text-sm text-text-muted">Chưa có Video</span>
        ) : null}
        <input
          ref={inputRef}
          type="file"
          accept=".mp4,video/mp4"
          className="sr-only"
          tabIndex={-1}
          aria-label={`Chọn Video cho Bài học ${lessonTitle}`}
          onChange={onFileChosen}
        />
        <Button
          tone="secondary"
          disabled={isUploading}
          aria-label={`${status === null ? 'Tải lên' : 'Thay'} Video: ${lessonTitle}`}
          onClick={() => inputRef.current?.click()}
        >
          {status === null ? 'Tải lên Video' : 'Thay Video'}
        </Button>
      </div>
      {upload.kind === 'Uploading' ? (
        <div className="flex items-center gap-3">
          <progress
            className="h-2 w-64"
            max={100}
            value={upload.percent}
            aria-label={`Tiến độ tải lên Video: ${lessonTitle}`}
          />
          <span className="text-sm text-text">{upload.percent}%</span>
          <Button
            tone="secondary"
            aria-label={`Hủy tải lên Video: ${lessonTitle}`}
            onClick={() => abortRef.current?.abort()}
          >
            Hủy
          </Button>
        </div>
      ) : null}
      {upload.kind === 'Interrupted' ? (
        <div role="alert" className="flex items-center gap-3 text-sm text-error-strong">
          <span>{UPLOAD_INTERRUPTED_MESSAGE}</span>
          <Button
            tone="secondary"
            aria-label={`Tải lại Video: ${lessonTitle}`}
            onClick={() => void start(upload.file)}
          >
            Tải lại
          </Button>
        </div>
      ) : null}
      {upload.kind === 'Failed' ? (
        <p role="alert" className="text-sm text-error-strong">
          {upload.message}
        </p>
      ) : null}
      {fileError !== undefined ? (
        <p role="alert" className="text-sm text-error-strong">
          {fileError}
        </p>
      ) : null}
      {status === 'Failed' ? (
        <p className="text-sm text-text-muted">Video này đang gặp sự cố. Bạn thử tải lên lại.</p>
      ) : null}
      {status === 'Processing' && !isUploading ? (
        <p className="text-sm text-text-muted">Video đang được xử lý, trạng thái tự cập nhật.</p>
      ) : null}
    </div>
  );
}
