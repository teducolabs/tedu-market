import { act, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { attachHls } from '../../lib/learning/attach-hls';
import { requestPlayback, sendVideoErrorReport } from '../../lib/learning/learning-actions';
import {
  LessonPlayer,
  REPORT_SENT_MESSAGE,
  SLOW_START_MS,
  VIDEO_FAILED_MESSAGE,
  VIDEO_PROCESSING_MESSAGE,
  VIDEO_UNAVAILABLE_MESSAGE,
} from './lesson-player';

vi.mock('../../lib/learning/learning-actions', () => ({
  requestPlayback: vi.fn(),
  sendVideoErrorReport: vi.fn(),
}));
vi.mock('../../lib/learning/attach-hls', () => ({ attachHls: vi.fn() }));
const toastMock = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: toastMock.success,
  showErrorToast: toastMock.error,
}));

function renderPlayer(status: string | null, canSendReport = true, hasReportedVideoError = false) {
  return render(
    <LessonPlayer
      courseId="k1"
      lessonId="b1"
      videoProcessingStatus={status}
      canSendReport={canSendReport}
      hasReportedVideoError={hasReportedVideoError}
    />,
  );
}

describe('LessonPlayer', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(requestPlayback).mockResolvedValue({
      status: 'Ready',
      playlistUrl: 'https://a/p.m3u8',
    });
    vi.mocked(attachHls).mockResolvedValue(() => undefined);
  });

  it('tells the student the video is still processing without asking for a token', () => {
    // Arrange / Act
    renderPlayer('Processing');

    // Assert
    expect(screen.getByText(VIDEO_PROCESSING_MESSAGE)).toBeInTheDocument();
    expect(requestPlayback).not.toHaveBeenCalled();
  });

  it('shows the failure message with Gửi báo lỗi and turns the button into Đã gửi báo lỗi', async () => {
    // Arrange
    vi.mocked(sendVideoErrorReport).mockResolvedValue({ isSuccess: true });
    renderPlayer('Failed');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Gửi báo lỗi' }));

    // Assert
    expect(screen.getByText(VIDEO_FAILED_MESSAGE)).toBeInTheDocument();
    expect(sendVideoErrorReport).toHaveBeenCalledWith('k1', 'b1');
    const sent = await screen.findByRole('button', { name: 'Đã gửi báo lỗi' });
    expect(sent).toBeDisabled();
    expect(toastMock.success).toHaveBeenCalledWith(REPORT_SENT_MESSAGE);
  });

  it('keeps the button available and shows an error toast when sending fails', async () => {
    // Arrange
    vi.mocked(sendVideoErrorReport).mockResolvedValue({ isSuccess: false });
    renderPlayer('Failed');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Gửi báo lỗi' }));

    // Assert
    await waitFor(() => {
      expect(toastMock.error).toHaveBeenCalled();
    });
    expect(screen.getByRole('button', { name: 'Gửi báo lỗi' })).toBeEnabled();
  });

  it('shows Đã gửi báo lỗi right away when the student already reported this lesson', () => {
    // Arrange / Act
    renderPlayer('Failed', true, true);

    // Assert
    expect(screen.getByRole('button', { name: 'Đã gửi báo lỗi' })).toBeDisabled();
  });

  it('hides the report button from people without an Enrollment', () => {
    // Arrange / Act
    renderPlayer('Failed', false);

    // Assert
    expect(screen.getByText(VIDEO_FAILED_MESSAGE)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Gửi báo lỗi' })).not.toBeInTheDocument();
  });

  it('shows a notice when the lesson has no video', () => {
    // Arrange / Act
    renderPlayer(null);

    // Assert
    expect(screen.getByText('Bài học này chưa có video.')).toBeInTheDocument();
  });

  it('requests a playback token and attaches the playlist to a keyboard-operable video', async () => {
    // Arrange / Act
    renderPlayer('Ready');

    // Assert
    await waitFor(() => {
      expect(attachHls).toHaveBeenCalledWith(
        screen.getByLabelText('Video bài học'),
        'https://a/p.m3u8',
        expect.any(Function),
      );
    });
    expect(requestPlayback).toHaveBeenCalledWith('k1', 'b1');
    expect(screen.getByLabelText('Video bài học')).toHaveAttribute('controls');
  });

  it('shows a spinner on the frame when the video has not started after 3 seconds', async () => {
    // Arrange
    vi.useFakeTimers();
    vi.mocked(requestPlayback).mockReturnValue(new Promise(() => undefined));
    renderPlayer('Ready');

    // Act
    await act(async () => {
      await vi.advanceTimersByTimeAsync(SLOW_START_MS + 1);
    });

    // Assert
    expect(screen.getByRole('status')).toBeInTheDocument();
    vi.useRealTimers();
  });

  it('shows an unavailable message when the API refuses the playback token', async () => {
    // Arrange
    vi.mocked(requestPlayback).mockResolvedValue({ status: 'Forbidden' });

    // Act
    renderPlayer('Ready');

    // Assert
    expect(await screen.findByText(VIDEO_UNAVAILABLE_MESSAGE)).toBeInTheDocument();
  });

  it('asks for a new token once after a fatal player error, then gives up', async () => {
    // Arrange
    vi.mocked(attachHls).mockImplementation((_video, _url, onFatalError) => {
      onFatalError();
      return Promise.resolve(() => undefined);
    });

    // Act
    renderPlayer('Ready');

    // Assert
    expect(await screen.findByText(VIDEO_UNAVAILABLE_MESSAGE)).toBeInTheDocument();
    expect(requestPlayback).toHaveBeenCalledTimes(2);
  });
});
