'use client';

import { Button, Skeleton, showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { Loader2 } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { attachHls } from '../../lib/learning/attach-hls';
import { requestPlayback, sendVideoErrorReport } from '../../lib/learning/learning-actions';

export const VIDEO_PROCESSING_MESSAGE = 'Video đang được xử lý, bạn quay lại sau nhé';
export const VIDEO_FAILED_MESSAGE = 'Video này đang gặp sự cố';
export const VIDEO_UNAVAILABLE_MESSAGE = 'Không phát được video. Bạn thử lại sau ít phút.';
export const REPORT_SENT_MESSAGE = 'Đã gửi báo lỗi cho Admin';
/** Quá ngưỡng này mà Video chưa bắt đầu thì hiện spinner trên khung (NFR-20, ux.md luồng Học). */
export const SLOW_START_MS = 3000;

export interface LessonPlayerProps {
  courseId: string;
  lessonId: string;
  /** `Processing`, `Ready`, `Failed`; `null` khi Bài học chưa có Video. */
  videoProcessingStatus: string | null;
  /** Chỉ Học viên có Enrollment gửi được Báo lỗi video (FR-50). */
  canSendReport: boolean;
  /** Học viên đã gửi Báo lỗi video cho Bài học này: nút hiện sẵn "Đã gửi báo lỗi" (khóa). */
  hasReportedVideoError: boolean;
}

function MessageFrame({ children }: { children: React.ReactNode }) {
  return (
    <div className="flex aspect-video w-full flex-col items-center justify-center gap-4 rounded-lg bg-secondary-tint p-4 text-center text-text">
      {children}
    </div>
  );
}

function ErrorReport({
  courseId,
  lessonId,
  hasReported,
}: {
  courseId: string;
  lessonId: string;
  hasReported: boolean;
}) {
  const [isSending, setIsSending] = useState(false);
  const [isSent, setIsSent] = useState(hasReported);

  const send = async () => {
    setIsSending(true);
    const result = await sendVideoErrorReport(courseId, lessonId);
    setIsSending(false);
    if (result.isSuccess) {
      setIsSent(true);
      showSuccessToast(REPORT_SENT_MESSAGE);
      return;
    }
    showErrorToast('Không gửi được báo lỗi. Bạn thử lại sau ít phút.');
  };

  return (
    <Button
      tone="secondary"
      isLoading={isSending}
      disabled={isSent}
      onClick={() => {
        void send();
      }}
    >
      {isSent ? 'Đã gửi báo lỗi' : 'Gửi báo lỗi'}
    </Button>
  );
}

function HlsPlayer({ courseId, lessonId }: { courseId: string; lessonId: string }) {
  const videoRef = useRef<HTMLVideoElement>(null);
  const [phase, setPhase] = useState<'Loading' | 'Playing' | 'Unavailable'>('Loading');
  const [isSlow, setIsSlow] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const run = { isCancelled: false, hasFailed: false };
    // Hàm đọc để TypeScript không giữ kết quả thu hẹp kiểu cũ sau các `await`.
    const isCancelled = () => run.isCancelled;
    let detach: (() => void) | undefined;
    const slowTimer = setTimeout(() => {
      setIsSlow(true);
    }, SLOW_START_MS);

    void (async () => {
      const playback = await requestPlayback(courseId, lessonId);
      const video = videoRef.current;
      if (run.isCancelled || video === null) {
        return;
      }
      if (playback.status !== 'Ready') {
        setPhase('Unavailable');
        return;
      }
      // Token phát hết hạn giữa chừng thì player lỗi: xin token mới đúng một lần rồi mới báo lỗi.
      const handleFatalError = () => {
        if (run.isCancelled) {
          return;
        }
        run.hasFailed = true;
        if (attempt === 0) {
          setAttempt(1);
        } else {
          setPhase('Unavailable');
        }
      };
      detach = await attachHls(video, playback.playlistUrl, handleFatalError);
      if (isCancelled()) {
        detach();
        return;
      }
      if (!run.hasFailed) {
        setPhase('Playing');
      }
    })();

    return () => {
      run.isCancelled = true;
      clearTimeout(slowTimer);
      detach?.();
    };
  }, [courseId, lessonId, attempt]);

  const handlePlaying = useCallback(() => {
    setIsSlow(false);
  }, []);

  if (phase === 'Unavailable') {
    return <MessageFrame>{VIDEO_UNAVAILABLE_MESSAGE}</MessageFrame>;
  }
  return (
    <div className="relative aspect-video w-full overflow-hidden rounded-lg bg-black">
      {phase === 'Loading' ? <Skeleton className="absolute inset-0 rounded-none" /> : null}
      {phase === 'Loading' && isSlow ? (
        <div role="status" className="absolute inset-0 flex items-center justify-center">
          <Loader2 aria-hidden className="size-8 animate-spin text-primary" />
          <span className="sr-only">Đang tải video</span>
        </div>
      ) : null}
      {/* Bài học chưa có phụ đề: ngoài phạm vi các FR hiện có. */}
      {/* eslint-disable-next-line jsx-a11y/media-has-caption */}
      <video
        ref={videoRef}
        controls
        playsInline
        preload="metadata"
        aria-label="Video bài học"
        onPlaying={handlePlaying}
        className="size-full"
      />
    </div>
  );
}

/** Khung Video của Trang học theo Trạng thái xử lý video (FR-16, FR-34, FR-35, FR-50); `controls` gốc điều khiển được bằng bàn phím (ux.md mục 6). */
export function LessonPlayer({
  courseId,
  lessonId,
  videoProcessingStatus,
  canSendReport,
  hasReportedVideoError,
}: LessonPlayerProps) {
  if (videoProcessingStatus === 'Processing') {
    return <MessageFrame>{VIDEO_PROCESSING_MESSAGE}</MessageFrame>;
  }
  if (videoProcessingStatus === 'Failed') {
    return (
      <MessageFrame>
        <p role="alert" className="text-lg font-semibold text-error">
          {VIDEO_FAILED_MESSAGE}
        </p>
        {canSendReport ? (
          <ErrorReport
            courseId={courseId}
            lessonId={lessonId}
            hasReported={hasReportedVideoError}
          />
        ) : null}
      </MessageFrame>
    );
  }
  if (videoProcessingStatus !== 'Ready') {
    return <MessageFrame>Bài học này chưa có video.</MessageFrame>;
  }
  return <HlsPlayer key={lessonId} courseId={courseId} lessonId={lessonId} />;
}
