import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { MemoryRouter, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  listManagedCourses,
  type CourseListItem,
  type CoursePage,
} from '../lib/courses/course-api';
import { approveCourse, rejectCourse } from '../lib/courses/course-approval-api';
import { ALREADY_HANDLED_MESSAGE } from '../components/course-review-actions';
import { CourseApprovalsPage } from './course-approvals-page';

vi.mock('../lib/courses/course-api', () => ({ listManagedCourses: vi.fn() }));
vi.mock('../lib/courses/course-approval-api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../lib/courses/course-approval-api')>()),
  approveCourse: vi.fn(),
  rejectCourse: vi.fn(),
}));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: vi.fn(),
  showErrorToast: vi.fn(),
}));

const course = (id: string, title: string): CourseListItem => ({
  courseId: id,
  title,
  slug: id,
  price: 1200000,
  status: 'PendingApproval',
  thumbnailUrl: null,
  categoryId: 'cat1',
  categoryName: 'Lập trình',
  instructorProfileId: 'p1',
  instructorDisplayName: 'Cô Lan',
  updatedAt: '2026-11-30T17:05:00Z',
});
const pageOf = (items: CourseListItem[]): CoursePage => ({
  items,
  pageNumber: 1,
  pageSize: 20,
  totalCount: items.length,
});
const succeed = (items: CourseListItem[]) => ({ isSuccess: true as const, value: pageOf(items) });

const renderPage = () =>
  render(
    <MemoryRouter initialEntries={['/course-approvals']}>
      <Routes>
        <Route path="/course-approvals" element={<CourseApprovalsPage />} />
        <Route path="/course-approvals/:courseId" element={<p>Trang chi tiết</p>} />
      </Routes>
    </MemoryRouter>,
  );

describe('CourseApprovalsPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('lists only courses waiting for approval and links each title to its detail', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed([course('c1', 'C# cơ bản')]));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByRole('link', { name: 'C# cơ bản' })).toHaveAttribute(
      'href',
      '/course-approvals/c1',
    );
    expect(listManagedCourses).toHaveBeenCalledWith(
      expect.objectContaining({
        status: 'PendingApproval',
        sort: { column: 'updatedAt', direction: 'asc' },
      }),
    );
    expect(screen.getByText('Cô Lan')).toBeInTheDocument();
  });

  it('shows the empty state when no course is waiting', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed([]));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Không có khóa nào đang chờ duyệt')).toBeInTheDocument();
  });

  it('shows an error banner with a retry button when loading fails', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValueOnce({ isSuccess: false });
    vi.mocked(listManagedCourses).mockResolvedValueOnce(succeed([course('c1', 'C# cơ bản')]));
    renderPage();

    // Act
    await userEvent.click(await screen.findByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByRole('link', { name: 'C# cơ bản' })).toBeInTheDocument();
  });

  it('approves a course, toasts and removes the row', async () => {
    // Arrange
    vi.mocked(listManagedCourses)
      .mockResolvedValueOnce(succeed([course('c1', 'C# cơ bản')]))
      .mockResolvedValueOnce(succeed([]));
    vi.mocked(approveCourse).mockResolvedValue({
      isSuccess: true,
      course: {} as never,
    });
    renderPage();

    // Act
    await userEvent.click(await screen.findByRole('button', { name: 'Duyệt Khóa học C# cơ bản' }));

    // Assert
    expect(approveCourse).toHaveBeenCalledWith('c1');
    expect(showSuccessToast).toHaveBeenCalledWith('Đã duyệt khóa học');
    expect(await screen.findByText('Không có khóa nào đang chờ duyệt')).toBeInTheDocument();
  });

  it('shows an error under the field and keeps the modal open when the Lý do từ chối is blank', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed([course('c1', 'C# cơ bản')]));
    renderPage();
    await userEvent.click(
      await screen.findByRole('button', { name: 'Từ chối Khóa học C# cơ bản' }),
    );
    const dialog = await screen.findByRole('dialog', { name: 'Từ chối khóa học này?' });

    // Act
    await userEvent.type(within(dialog).getByLabelText(/Lý do từ chối/), '   ');
    await userEvent.click(within(dialog).getByRole('button', { name: 'Từ chối khóa' }));

    // Assert
    expect(within(dialog).getByText('Bạn cần nhập Lý do từ chối')).toBeInTheDocument();
    expect(screen.getByRole('dialog', { name: 'Từ chối khóa học này?' })).toBeInTheDocument();
    expect(rejectCourse).not.toHaveBeenCalled();
  });

  it('rejects with the reason, closes the modal, toasts and refreshes the queue', async () => {
    // Arrange
    vi.mocked(listManagedCourses)
      .mockResolvedValueOnce(succeed([course('c1', 'C# cơ bản')]))
      .mockResolvedValueOnce(succeed([]));
    vi.mocked(rejectCourse).mockResolvedValue({ isSuccess: true, course: {} as never });
    renderPage();
    await userEvent.click(
      await screen.findByRole('button', { name: 'Từ chối Khóa học C# cơ bản' }),
    );
    const dialog = await screen.findByRole('dialog');

    // Act
    await userEvent.type(within(dialog).getByLabelText(/Lý do từ chối/), ' Thiếu mô tả ');
    await userEvent.click(within(dialog).getByRole('button', { name: 'Từ chối khóa' }));

    // Assert
    expect(rejectCourse).toHaveBeenCalledWith('c1', 'Thiếu mô tả');
    expect(showSuccessToast).toHaveBeenCalledWith('Đã từ chối khóa học');
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    });
    expect(await screen.findByText('Không có khóa nào đang chờ duyệt')).toBeInTheDocument();
  });

  it('toasts an error and refreshes the row when another Admin already handled the course', async () => {
    // Arrange
    vi.mocked(listManagedCourses)
      .mockResolvedValueOnce(succeed([course('c1', 'C# cơ bản')]))
      .mockResolvedValueOnce(succeed([]));
    vi.mocked(approveCourse).mockResolvedValue({ isSuccess: false, failure: 'InvalidStatus' });
    renderPage();

    // Act
    await userEvent.click(await screen.findByRole('button', { name: 'Duyệt Khóa học C# cơ bản' }));

    // Assert
    expect(showErrorToast).toHaveBeenCalledWith(ALREADY_HANDLED_MESSAGE);
    expect(await screen.findByText('Không có khóa nào đang chờ duyệt')).toBeInTheDocument();
    expect(listManagedCourses).toHaveBeenCalledTimes(2);
  });

  it('toasts an error and refreshes the queue when rejecting a course another Admin already handled', async () => {
    // Arrange
    vi.mocked(listManagedCourses)
      .mockResolvedValueOnce(succeed([course('c1', 'C# cơ bản')]))
      .mockResolvedValueOnce(succeed([]));
    vi.mocked(rejectCourse).mockResolvedValue({
      isSuccess: false,
      failure: 'InvalidStatus',
      rejectionReasonError: undefined,
    });
    renderPage();
    await userEvent.click(
      await screen.findByRole('button', { name: 'Từ chối Khóa học C# cơ bản' }),
    );
    const dialog = await screen.findByRole('dialog');

    // Act
    await userEvent.type(within(dialog).getByLabelText(/Lý do từ chối/), 'Thiếu mô tả');
    await userEvent.click(within(dialog).getByRole('button', { name: 'Từ chối khóa' }));

    // Assert
    expect(showErrorToast).toHaveBeenCalledWith(ALREADY_HANDLED_MESSAGE);
    expect(await screen.findByText('Không có khóa nào đang chờ duyệt')).toBeInTheDocument();
  });
});
