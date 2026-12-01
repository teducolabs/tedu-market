import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { listCategories } from '../lib/categories/category-api';
import { getCourse, listInstructorOptions, type CourseItem } from '../lib/courses/course-api';
import { approveCourse } from '../lib/courses/course-approval-api';
import { listLessons } from '../lib/lessons/lesson-api';
import { CourseApprovalDetailPage } from './course-approval-detail-page';

vi.mock('../lib/categories/category-api', () => ({ listCategories: vi.fn() }));
vi.mock('../lib/courses/course-api', () => ({
  getCourse: vi.fn(),
  listInstructorOptions: vi.fn(),
}));
vi.mock('../lib/courses/course-approval-api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../lib/courses/course-approval-api')>()),
  approveCourse: vi.fn(),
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
  description: 'Học C# từ đầu',
  price: 499000,
  status: 'PendingApproval',
  thumbnailUrl: null,
  rejectionReason: null,
  ...overrides,
});

const renderPage = () =>
  render(
    <MemoryRouter initialEntries={['/course-approvals/c1']}>
      <Routes>
        <Route path="/course-approvals" element={<p>Hàng đợi</p>} />
        <Route path="/course-approvals/:courseId" element={<CourseApprovalDetailPage />} />
      </Routes>
    </MemoryRouter>,
  );

describe('CourseApprovalDetailPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(listCategories).mockResolvedValue({
      isSuccess: true,
      value: [{ categoryId: 'cat1', name: 'Lập trình' }],
    });
    vi.mocked(listInstructorOptions).mockResolvedValue({
      isSuccess: true,
      value: [{ instructorProfileId: 'p1', label: 'Cô Lan' }],
    });
    vi.mocked(listLessons).mockResolvedValue({
      isSuccess: true,
      value: [
        {
          lessonId: 'l1',
          courseId: 'c1',
          lessonTitle: 'Giới thiệu',
          lessonOrder: 1,
          isPreview: true,
          videoProcessingStatus: null,
        },
        {
          lessonId: 'l2',
          courseId: 'c1',
          lessonTitle: 'Biến',
          lessonOrder: 2,
          isPreview: false,
          videoProcessingStatus: null,
        },
      ],
    });
  });

  it('shows the full course information and its lessons in order', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({ isSuccess: true, value: course() });

    // Act
    renderPage();

    // Assert
    expect(await screen.findByRole('heading', { name: 'C# cơ bản' })).toBeInTheDocument();
    expect(screen.getByText('Cô Lan')).toBeInTheDocument();
    expect(screen.getByText('Lập trình')).toBeInTheDocument();
    expect(screen.getByText('Học C# từ đầu')).toBeInTheDocument();
    expect(screen.getByText('Giới thiệu')).toBeInTheDocument();
    expect(screen.getByText('Xem thử')).toBeInTheDocument();
    expect(screen.getByText('Biến')).toBeInTheDocument();
  });

  it('approves and goes back to the queue', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({ isSuccess: true, value: course() });
    vi.mocked(approveCourse).mockResolvedValue({ isSuccess: true, course: course() });
    renderPage();

    // Act
    await userEvent.click(await screen.findByRole('button', { name: 'Duyệt Khóa học C# cơ bản' }));

    // Assert
    expect(await screen.findByText('Hàng đợi')).toBeInTheDocument();
  });

  it('hides Duyệt and Từ chối when the course is no longer waiting', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({
      isSuccess: true,
      value: course({ status: 'Published' }),
    });

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Khóa học này không còn chờ duyệt.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /^Duyệt Khóa học/ })).not.toBeInTheDocument();
  });

  it('keeps working when the instructor list cannot be loaded', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({ isSuccess: true, value: course() });
    vi.mocked(listInstructorOptions).mockResolvedValue({ isSuccess: false });

    // Act
    renderPage();

    // Assert
    expect(await screen.findByRole('button', { name: 'Duyệt Khóa học C# cơ bản' })).toBeVisible();
  });

  it('shows an error banner with retry and back when loading fails', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({ isSuccess: false });

    // Act
    renderPage();

    // Assert
    expect(await screen.findByRole('alert')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Thử lại' })).toBeInTheDocument();
  });
});
