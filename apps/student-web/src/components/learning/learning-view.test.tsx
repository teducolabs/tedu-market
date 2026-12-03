import type { LearningCourseDto } from '@tedu-market/api-client';
import { render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { LearningView } from './learning-view';

vi.mock('./lesson-player', () => ({
  LessonPlayer: ({
    lessonId,
    canSendReport,
    hasReportedVideoError,
  }: {
    lessonId: string;
    canSendReport: boolean;
    hasReportedVideoError: boolean;
  }) => (
    <div data-testid="player">{`${lessonId}:${String(canSendReport)}:${String(hasReportedVideoError)}`}</div>
  ),
}));
vi.mock('./auto-refresh', () => ({
  AutoRefresh: ({ intervalMs }: { intervalMs: number }) => (
    <div data-testid="auto-refresh">{intervalMs}</div>
  ),
}));

const COURSE: LearningCourseDto = {
  courseId: 'k1',
  title: 'Lập trình React',
  slug: 'lap-trinh-react',
  hasEnrollment: true,
  lessons: [
    {
      lessonId: 'b1',
      lessonTitle: 'Giới thiệu',
      lessonOrder: 1,
      isPreview: true,
      videoProcessingStatus: 'Ready',
      hasReportedVideoError: false,
    },
    {
      lessonId: 'b2',
      lessonTitle: 'Hook',
      lessonOrder: 2,
      isPreview: false,
      videoProcessingStatus: 'Processing',
      hasReportedVideoError: false,
    },
    {
      lessonId: 'b3',
      lessonTitle: 'Router',
      lessonOrder: 3,
      isPreview: false,
      videoProcessingStatus: 'Failed',
      hasReportedVideoError: true,
    },
  ],
};

describe('LearningView', () => {
  it('plays the first lesson by default and lists every lesson with Xem thử and status badges', () => {
    // Arrange / Act
    render(<LearningView course={COURSE} lessonId={undefined} isSignedIn />);

    // Assert
    expect(screen.getByTestId('player')).toHaveTextContent('b1:true:false');
    expect(screen.getByRole('link', { name: /Hook/ })).toHaveAttribute(
      'href',
      '/learn/k1?lesson=b2',
    );
    expect(screen.getByText('Xem thử')).toBeInTheDocument();
    expect(screen.getByText('Đang xử lý')).toBeInTheDocument();
    expect(screen.getByText('Lỗi')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Giới thiệu/ })).toHaveAttribute(
      'aria-current',
      'true',
    );
  });

  it('passes whether the student already reported the failed video to the player', () => {
    // Arrange / Act
    render(<LearningView course={COURSE} lessonId="b3" isSignedIn />);

    // Assert
    expect(screen.getByTestId('player')).toHaveTextContent('b3:true:true');
  });

  it('refreshes periodically while a video is still processing and stops when none is', () => {
    // Arrange
    const { rerender } = render(<LearningView course={COURSE} lessonId="b1" isSignedIn />);
    const isRefreshing = screen.queryByTestId('auto-refresh') !== null;
    const done = {
      ...COURSE,
      lessons: COURSE.lessons.map((lesson) => ({ ...lesson, videoProcessingStatus: 'Ready' })),
    };

    // Act
    rerender(<LearningView course={done} lessonId="b1" isSignedIn />);

    // Assert
    expect(isRefreshing).toBe(true);
    expect(screen.queryByTestId('auto-refresh')).not.toBeInTheDocument();
  });

  it('plays the lesson named in the URL', () => {
    // Arrange / Act
    render(<LearningView course={COURSE} lessonId="b3" isSignedIn />);

    // Assert
    expect(screen.getByTestId('player')).toHaveTextContent('b3');
  });

  it('shows no banner for an enrolled student (course hidden or pending re-approval)', () => {
    // Arrange / Act
    render(<LearningView course={COURSE} lessonId="b2" isSignedIn />);

    // Assert
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(screen.queryByText(/mua khóa học/)).not.toBeInTheDocument();
  });

  it('lets a guest play a preview lesson but invites sign-in on others', () => {
    // Arrange
    const course = { ...COURSE, hasEnrollment: false };

    // Act
    const { rerender } = render(<LearningView course={course} lessonId="b1" isSignedIn={false} />);
    const isPreviewPlayed = screen.queryByTestId('player') !== null;
    rerender(<LearningView course={course} lessonId="b2" isSignedIn={false} />);

    // Assert
    expect(isPreviewPlayed).toBe(true);
    expect(screen.queryByTestId('player')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Đăng nhập bằng Google' })).toBeInTheDocument();
  });

  it('asks a signed-in student without an Enrollment to buy and links to the course detail', () => {
    // Arrange / Act
    render(<LearningView course={{ ...COURSE, hasEnrollment: false }} lessonId="b2" isSignedIn />);

    // Assert
    expect(screen.getByText('Bạn cần mua khóa học này để xem bài học')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Xem khóa học' })).toHaveAttribute(
      'href',
      '/courses/lap-trinh-react',
    );
  });

  it('shows an empty notice for a course without lessons', () => {
    // Arrange / Act
    render(<LearningView course={{ ...COURSE, lessons: [] }} lessonId={undefined} isSignedIn />);

    // Assert
    expect(screen.getByText('Khóa học chưa có bài học.')).toBeInTheDocument();
  });
});
