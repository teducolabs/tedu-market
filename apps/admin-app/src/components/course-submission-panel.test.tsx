import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { CourseItem } from '../lib/courses/course-api';
import {
  listCourseRejections,
  resubmitCourse,
  submitCourse,
} from '../lib/courses/course-approval-api';
import { listLessons } from '../lib/lessons/lesson-api';
import {
  CourseSubmissionPanel,
  NO_LESSON_MESSAGE,
  UNSAVED_CHANGES_MESSAGE,
  WAITING_FOR_ADMIN_MESSAGE,
} from './course-submission-panel';

vi.mock('../lib/courses/course-approval-api', () => ({
  submitCourse: vi.fn(),
  resubmitCourse: vi.fn(),
  listCourseRejections: vi.fn(),
}));
vi.mock('../lib/lessons/lesson-api', () => ({ listLessons: vi.fn() }));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: vi.fn(),
  showErrorToast: vi.fn(),
}));

const course = (overrides: Partial<CourseItem> = {}): CourseItem => ({
  courseId: 'c1',
  instructorProfileId: 'p1',
  categoryId: 'cat1',
  title: 'C# cơ bản',
  description: '',
  price: 499000,
  status: 'Draft',
  thumbnailUrl: null,
  rejectionReason: null,
  ...overrides,
});
const lessons = (count: number) => ({
  isSuccess: true as const,
  value: Array.from({ length: count }, (_, index) => ({
    lessonId: `l${String(index)}`,
    courseId: 'c1',
    lessonTitle: `Bài ${String(index)}`,
    lessonOrder: index + 1,
    isPreview: false,
    videoProcessingStatus: null,
  })),
});

const renderPanel = (
  current: CourseItem,
  options: { role?: 'Admin' | 'Instructor'; isDirty?: boolean } = {},
) => {
  const onCourseChanged = vi.fn();
  const onStale = vi.fn();
  render(
    <CourseSubmissionPanel
      course={current}
      role={options.role ?? 'Instructor'}
      isDirty={options.isDirty ?? false}
      onCourseChanged={onCourseChanged}
      onStale={onStale}
    />,
  );
  return { onCourseChanged, onStale };
};

describe('CourseSubmissionPanel', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(listCourseRejections).mockResolvedValue({ isSuccess: true, value: [] });
  });

  it('explains why a Draft course without lessons cannot be submitted and disables Gửi duyệt', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValue(lessons(0));

    // Act
    renderPanel(course());

    // Assert
    expect(await screen.findByText(NO_LESSON_MESSAGE)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Gửi duyệt' })).toBeDisabled();
  });

  it('submits a Draft course with lessons and reports the new status', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValue(lessons(2));
    const pending = course({ status: 'PendingApproval' });
    vi.mocked(submitCourse).mockResolvedValue({ isSuccess: true, course: pending });
    const { onCourseChanged } = renderPanel(course());
    const button = screen.getByRole('button', { name: 'Gửi duyệt' });
    await waitFor(() => {
      expect(button).toBeEnabled();
    });

    // Act
    await userEvent.click(button);

    // Assert
    expect(submitCourse).toHaveBeenCalledWith('c1');
    expect(showSuccessToast).toHaveBeenCalledWith('Đã gửi duyệt');
    expect(onCourseChanged).toHaveBeenCalledWith(pending);
  });

  it('tells an Admin the course was published straight away', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValue(lessons(1));
    vi.mocked(submitCourse).mockResolvedValue({
      isSuccess: true,
      course: course({ status: 'Published' }),
    });
    renderPanel(course(), { role: 'Admin' });
    const button = screen.getByRole('button', { name: 'Gửi duyệt' });
    await waitFor(() => {
      expect(button).toBeEnabled();
    });

    // Act
    await userEvent.click(button);

    // Assert
    expect(showSuccessToast).toHaveBeenCalledWith('Đã đăng khóa học');
  });

  it('disables Gửi duyệt while the form has unsaved changes', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValue(lessons(1));

    // Act
    renderPanel(course(), { isDirty: true });

    // Assert
    expect(await screen.findByText(UNSAVED_CHANGES_MESSAGE)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Gửi duyệt' })).toBeDisabled();
  });

  it('shows the no-lesson reason when the server rejects with COURSE_HAS_NO_LESSON', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValue(lessons(1));
    vi.mocked(submitCourse).mockResolvedValue({ isSuccess: false, failure: 'NoLesson' });
    renderPanel(course());
    const button = screen.getByRole('button', { name: 'Gửi duyệt' });
    await waitFor(() => {
      expect(button).toBeEnabled();
    });

    // Act
    await userEvent.click(button);

    // Assert
    expect(showErrorToast).toHaveBeenCalledWith(NO_LESSON_MESSAGE);
    expect(await screen.findByText(NO_LESSON_MESSAGE, { selector: 'li' })).toBeInTheDocument();
  });

  it('reloads the course when its status changed elsewhere', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValue(lessons(1));
    vi.mocked(submitCourse).mockResolvedValue({ isSuccess: false, failure: 'InvalidStatus' });
    const { onStale } = renderPanel(course());
    const button = screen.getByRole('button', { name: 'Gửi duyệt' });
    await waitFor(() => {
      expect(button).toBeEnabled();
    });

    // Act
    await userEvent.click(button);

    // Assert
    expect(showErrorToast).toHaveBeenCalled();
    expect(onStale).toHaveBeenCalled();
  });

  it('shows the Rejected banner with the Lý do từ chối and a Gửi lại button', async () => {
    // Arrange
    const pending = course({ status: 'PendingApproval' });
    vi.mocked(resubmitCourse).mockResolvedValue({ isSuccess: true, course: pending });
    const { onCourseChanged } = renderPanel(
      course({ status: 'Rejected', rejectionReason: 'Thiếu mô tả' }),
    );

    // Act
    expect(screen.getByRole('alert')).toHaveTextContent('Lý do từ chối: Thiếu mô tả');
    await userEvent.click(screen.getByRole('button', { name: 'Gửi lại' }));

    // Assert
    expect(resubmitCourse).toHaveBeenCalledWith('c1');
    expect(showSuccessToast).toHaveBeenCalledWith('Đã gửi lại');
    expect(onCourseChanged).toHaveBeenCalledWith(pending);
    expect(listLessons).not.toHaveBeenCalled();
  });

  it('tells an Instructor with a PendingApproval course that nothing more is needed', () => {
    // Arrange / Act
    renderPanel(course({ status: 'PendingApproval' }));

    // Assert
    expect(screen.getByRole('status')).toHaveTextContent(WAITING_FOR_ADMIN_MESSAGE);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });

  it('shows only the badge for a Published course', () => {
    // Arrange / Act
    renderPanel(course({ status: 'Published' }));

    // Assert
    expect(screen.getByText('Đã đăng')).toBeInTheDocument();
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });

  it('lists earlier rejections with their reasons, newest first', async () => {
    // Arrange
    vi.mocked(listCourseRejections).mockResolvedValue({
      isSuccess: true,
      value: [
        {
          courseRejectionId: 'r2',
          rejectionReason: 'Thiếu video',
          rejectedAt: '2026-11-30T10:00:00Z',
        },
        {
          courseRejectionId: 'r1',
          rejectionReason: 'Thiếu mô tả',
          rejectedAt: '2026-11-29T10:00:00Z',
        },
      ],
    });

    // Act
    renderPanel(course({ status: 'PendingApproval' }));

    // Assert
    const items = await screen.findAllByRole('listitem');
    expect(items[0]).toHaveTextContent('Thiếu video');
    expect(items[1]).toHaveTextContent('Thiếu mô tả');
    expect(listCourseRejections).toHaveBeenCalledWith('c1');
  });

  it('hides the history when there is no rejection or it cannot be loaded', async () => {
    // Arrange
    vi.mocked(listCourseRejections).mockResolvedValue({ isSuccess: false });

    // Act
    renderPanel(course({ status: 'Published' }));

    // Assert
    await waitFor(() => {
      expect(listCourseRejections).toHaveBeenCalled();
    });
    expect(screen.queryByText('Lịch sử từ chối')).not.toBeInTheDocument();
  });
});
