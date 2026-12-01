import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  INVALID_VIDEO_MESSAGE,
  getVideo,
  uploadVideo,
  type UploadOptions,
  type UploadResult,
  type VideoItem,
} from '../lib/videos/video-api';
import { LessonVideo, VIDEO_POLLING_INTERVAL_MS } from './lesson-video';

vi.mock('../lib/videos/video-api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../lib/videos/video-api')>()),
  getVideo: vi.fn(),
  uploadVideo: vi.fn(),
}));

const video = (status: VideoItem['videoProcessingStatus']): VideoItem => ({
  videoId: 'v1',
  lessonId: 'l1',
  videoProcessingStatus: status,
  sizeBytes: 10,
});
const found = (status: VideoItem['videoProcessingStatus']) => ({
  kind: 'Found' as const,
  video: video(status),
});

const renderVideo = (initialStatus: VideoItem['videoProcessingStatus'] | null = null) =>
  render(
    <LessonVideo courseId="c1" lessonId="l1" lessonTitle="Bài a" initialStatus={initialStatus} />,
  );
const chooser = () => screen.getByLabelText('Chọn Video cho Bài học Bài a');
const choose = (name: string, size = 10) => {
  const chosen = new File(['x'], name, { type: 'video/mp4' });
  Object.defineProperty(chosen, 'size', { value: size });
  fireEvent.change(chooser(), { target: { files: [chosen] } });
};

describe('LessonVideo', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('shows the format message before uploading when an avi file is chosen', async () => {
    renderVideo();
    expect(screen.getByText('Chưa có Video')).toBeInTheDocument();

    choose('bai.avi');

    expect(await screen.findByText(INVALID_VIDEO_MESSAGE)).toBeInTheDocument();
    expect(uploadVideo).not.toHaveBeenCalled();
  });

  it('shows the format message before uploading when the file is over 1 GB', async () => {
    renderVideo();
    expect(screen.getByText('Chưa có Video')).toBeInTheDocument();

    choose('bai.mp4', 1024 * 1024 * 1024 + 1);

    expect(await screen.findByText(INVALID_VIDEO_MESSAGE)).toBeInTheDocument();
    expect(uploadVideo).not.toHaveBeenCalled();
  });

  it('shows progress percent while uploading and the Đang xử lý badge afterwards', async () => {
    let options!: UploadOptions;
    let finish!: (result: UploadResult) => void;
    vi.mocked(uploadVideo).mockImplementation(
      (_c, _l, _f, opts) =>
        new Promise((resolve) => {
          options = opts;
          finish = resolve;
        }),
    );
    renderVideo();
    expect(screen.getByText('Chưa có Video')).toBeInTheDocument();

    choose('bai.mp4');
    await screen.findByRole('progressbar');
    act(() => {
      options.onProgress(42);
    });
    expect(screen.getByText('42%')).toBeInTheDocument();
    act(() => {
      finish({ kind: 'Success', video: video('Processing') });
    });

    expect(await screen.findByText('Đang xử lý')).toBeInTheDocument();
    expect(screen.queryByRole('progressbar')).not.toBeInTheDocument();
  });

  it('cancels the upload when Hủy is pressed', async () => {
    vi.mocked(uploadVideo).mockImplementation(
      (_c, _l, _f, opts) =>
        new Promise((resolve) => {
          opts.signal.addEventListener('abort', () => {
            resolve({ kind: 'Cancelled' });
          });
        }),
    );
    renderVideo();
    expect(screen.getByText('Chưa có Video')).toBeInTheDocument();
    choose('bai.mp4');

    await userEvent.click(await screen.findByRole('button', { name: 'Hủy tải lên Video: Bài a' }));

    await waitFor(() => {
      expect(screen.queryByRole('progressbar')).not.toBeInTheDocument();
    });
    expect(screen.getByText('Chưa có Video')).toBeInTheDocument();
  });

  it('shows Tải lên bị gián đoạn and retries the same file with Tải lại', async () => {
    vi.mocked(uploadVideo)
      .mockResolvedValueOnce({ kind: 'Interrupted' })
      .mockResolvedValueOnce({ kind: 'Success', video: video('Ready') });
    renderVideo();
    expect(screen.getByText('Chưa có Video')).toBeInTheDocument();

    choose('bai.mp4');
    expect(await screen.findByText('Tải lên bị gián đoạn')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Tải lại Video: Bài a' }));

    expect(await screen.findByText('Sẵn sàng')).toBeInTheDocument();
    expect(uploadVideo).toHaveBeenCalledTimes(2);
    const files = vi.mocked(uploadVideo).mock.calls.map((call) => call[2]);
    expect(files[1]).toBe(files[0]);
  });

  it('shows the server rejection message', async () => {
    vi.mocked(uploadVideo).mockResolvedValue({ kind: 'Rejected', message: INVALID_VIDEO_MESSAGE });
    renderVideo();
    expect(screen.getByText('Chưa có Video')).toBeInTheDocument();

    choose('bai.mp4');

    expect(await screen.findByText(INVALID_VIDEO_MESSAGE)).toBeInTheDocument();
  });

  it('shows the Lỗi badge for a failed video', async () => {
    renderVideo('Failed');

    expect(await screen.findByText('Lỗi')).toBeInTheDocument();
    expect(screen.getByText('Video này đang gặp sự cố. Bạn thử tải lên lại.')).toBeInTheDocument();
  });

  it('changes Đang xử lý to Sẵn sàng by polling', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    try {
      vi.mocked(getVideo).mockResolvedValue(found('Ready'));
      renderVideo('Processing');
      expect(await screen.findByText('Đang xử lý')).toBeInTheDocument();

      await act(async () => {
        await vi.advanceTimersByTimeAsync(VIDEO_POLLING_INTERVAL_MS);
      });

      expect(await screen.findByText('Sẵn sàng')).toBeInTheDocument();
    } finally {
      vi.useRealTimers();
    }
  });
});
