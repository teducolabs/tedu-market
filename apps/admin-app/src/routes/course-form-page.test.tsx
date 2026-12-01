import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { Outlet, RouterProvider, createMemoryRouter } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { listCategories } from '../lib/categories/category-api';
import {
  createCourse,
  getCourse,
  listInstructorOptions,
  updateCourse,
  uploadThumbnail,
  type CourseItem,
} from '../lib/courses/course-api';
import {
  listCourseRejections,
  resubmitCourse,
  submitCourse,
} from '../lib/courses/course-approval-api';
import { listLessons } from '../lib/lessons/lesson-api';
import type { AdminAppRole } from '../lib/sidebar-items';
import { CourseFormPage } from './course-form-page';

vi.mock('../lib/categories/category-api', () => ({ listCategories: vi.fn() }));
vi.mock('../lib/courses/course-api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../lib/courses/course-api')>()),
  createCourse: vi.fn(),
  getCourse: vi.fn(),
  updateCourse: vi.fn(),
  uploadThumbnail: vi.fn(),
  listInstructorOptions: vi.fn(),
}));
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

// Test đầu file gánh cả thời gian nạp module (jsdom, Radix, react-router) nên chậm khi cả bộ test chạy song song.
vi.setConfig({ testTimeout: 15_000 });

const savedCourse: CourseItem = {
  courseId: 'c1',
  instructorProfileId: 'p1',
  categoryId: 'cat1',
  title: 'C# cơ bản',
  description: 'Mô tả cũ',
  price: 499000,
  status: 'Draft',
  thumbnailUrl: null,
  rejectionReason: null,
};

const renderPage = (path: string, role: AdminAppRole = 'Instructor') =>
  render(
    <RouterProvider
      router={createMemoryRouter(
        [
          {
            element: <Outlet context={{ role }} />,
            children: [
              { path: '/courses', element: <p>Danh sách</p> },
              { path: '/courses/new', element: <CourseFormPage /> },
              { path: '/courses/:courseId', element: <CourseFormPage /> },
            ],
          },
        ],
        { initialEntries: [path] },
      )}
    />,
  );

const fillRequired = async () => {
  // Không chờ giữa các phím: gõ từng ký tự có độ trễ làm test quá 5 giây khi cả bộ test chạy song song.
  const user = userEvent.setup({ delay: null });
  await user.type(await screen.findByLabelText(/Tiêu đề khóa học/), 'C# cơ bản');
  await user.selectOptions(screen.getByLabelText(/Category/), 'cat1');
  await user.type(screen.getByLabelText(/Giá/), '1200000');
};

describe('CourseFormPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(listLessons).mockResolvedValue({ isSuccess: true, value: [] });
    vi.mocked(listCourseRejections).mockResolvedValue({ isSuccess: true, value: [] });
    vi.mocked(listCategories).mockResolvedValue({
      isSuccess: true,
      value: [
        { categoryId: 'cat1', name: 'Lập trình' },
        { categoryId: 'cat2', name: 'Thiết kế' },
      ],
    });
    vi.mocked(listInstructorOptions).mockResolvedValue({
      isSuccess: true,
      value: [{ instructorProfileId: 'p1', label: 'Cô Lan' }],
    });
  });

  it('creates a course as Instructor without choosing an owner, then returns to the list', async () => {
    // Arrange
    vi.mocked(createCourse).mockResolvedValue({ isSuccess: true, course: savedCourse });
    renderPage('/courses/new');
    await fillRequired();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(createCourse).toHaveBeenCalledWith(
        { categoryId: 'cat1', title: 'C# cơ bản', description: '', price: 1200000 },
        null,
      );
    });
    expect(listInstructorOptions).not.toHaveBeenCalled();
    expect(await screen.findByText('Danh sách')).toBeInTheDocument();
    expect(showSuccessToast).toHaveBeenCalledWith('Đã lưu');
  });

  it('requires Admin to choose the Instructor owner of a new course', async () => {
    // Arrange
    vi.mocked(createCourse).mockResolvedValue({ isSuccess: true, course: savedCourse });
    renderPage('/courses/new', 'Admin');
    await fillRequired();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText('Bạn cần chọn Instructor')).toBeInTheDocument();
    expect(createCourse).not.toHaveBeenCalled();
    await userEvent.selectOptions(screen.getByLabelText(/Instructor/), 'p1');
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));
    await waitFor(() => {
      expect(createCourse).toHaveBeenCalledWith(expect.anything(), 'p1');
    });
  });

  it('shows required errors under the fields, focuses the first one and does not call the api', async () => {
    // Arrange
    renderPage('/courses/new');
    await screen.findByLabelText(/Tiêu đề khóa học/);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText('Bạn cần nhập Tiêu đề khóa học')).toBeInTheDocument();
    expect(screen.getByText('Bạn cần chọn Category')).toBeInTheDocument();
    expect(screen.getByText('Bạn cần nhập Giá')).toBeInTheDocument();
    await waitFor(() => {
      expect(screen.getByLabelText(/Tiêu đề khóa học/)).toHaveFocus();
    });
    expect(createCourse).not.toHaveBeenCalled();
  });

  it('accepts only digits in the price and shows thousand separators', async () => {
    // Arrange
    renderPage('/courses/new');
    const price = await screen.findByLabelText(/Giá/);

    // Act
    await userEvent.type(price, '12a3.4b5678');

    // Assert
    expect(price).toHaveValue('12.345.678');
  });

  it('puts server field errors under the matching fields', async () => {
    // Arrange
    vi.mocked(createCourse).mockResolvedValue({
      isSuccess: false,
      fieldErrors: { title: 'Tiêu đề quá dài' },
      message: null,
    });
    renderPage('/courses/new');
    await fillRequired();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText('Tiêu đề quá dài')).toBeInTheDocument();
    expect(screen.queryByText('Danh sách')).not.toBeInTheDocument();
    expect(showErrorToast).not.toHaveBeenCalled();
  });

  it('shows a toast for errors that belong to no field', async () => {
    // Arrange
    vi.mocked(createCourse).mockResolvedValue({
      isSuccess: false,
      fieldErrors: {},
      message: 'Có sự cố khi lưu Khóa học. Bạn thử lại sau ít phút.',
    });
    renderPage('/courses/new');
    await fillRequired();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith(
        'Có sự cố khi lưu Khóa học. Bạn thử lại sau ít phút.',
      );
    });
  });

  it('uploads the chosen thumbnail for the saved course', async () => {
    // Arrange
    vi.mocked(createCourse).mockResolvedValue({ isSuccess: true, course: savedCourse });
    vi.mocked(uploadThumbnail).mockResolvedValue({ isSuccess: true, course: savedCourse });
    renderPage('/courses/new');
    await fillRequired();
    const file = new File(['x'], 'a.png', { type: 'image/png' });
    await userEvent.upload(screen.getByLabelText(/Ảnh thumbnail/), file);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(uploadThumbnail).toHaveBeenCalledWith('c1', file);
    });
    expect(await screen.findByText('Danh sách')).toBeInTheDocument();
  });

  it('rejects a wrong thumbnail file at once, before any upload', async () => {
    // Arrange
    renderPage('/courses/new');
    const input = await screen.findByLabelText(/Ảnh thumbnail/);

    // Act
    await userEvent.upload(input, new File(['x'], 'a.gif', { type: 'image/gif' }), {
      applyAccept: false,
    });

    // Assert
    expect(
      await screen.findByText('Chỉ nhận ảnh JPEG, PNG hoặc WebP, tối đa 2 MB.'),
    ).toBeInTheDocument();
    expect(uploadThumbnail).not.toHaveBeenCalled();
  });

  it('keeps the saved course open for retry when only the thumbnail upload fails', async () => {
    // Arrange
    vi.mocked(createCourse).mockResolvedValue({ isSuccess: true, course: savedCourse });
    vi.mocked(uploadThumbnail).mockResolvedValue({
      isSuccess: false,
      message: 'Không thể tải ảnh lên.',
    });
    vi.mocked(getCourse).mockResolvedValue({ isSuccess: true, value: savedCourse });
    renderPage('/courses/new');
    await fillRequired();
    await userEvent.upload(
      screen.getByLabelText(/Ảnh thumbnail/),
      new File(['x'], 'a.png', { type: 'image/png' }),
    );

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith(
        expect.stringContaining('Đã lưu Khóa học nhưng chưa tải được ảnh'),
      );
    });
    expect(await screen.findByRole('heading', { name: 'Sửa khóa học' })).toBeInTheDocument();
  });

  it('loads an existing Draft course into the form and saves without a confirmation modal', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({ isSuccess: true, value: savedCourse });
    vi.mocked(updateCourse).mockResolvedValue({ isSuccess: true, course: savedCourse });
    renderPage('/courses/c1');

    // Act
    expect(await screen.findByDisplayValue('C# cơ bản')).toBeInTheDocument();
    expect(screen.getByDisplayValue('499.000')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(updateCourse).toHaveBeenCalledWith('c1', {
        categoryId: 'cat1',
        title: 'C# cơ bản',
        description: 'Mô tả cũ',
        price: 499000,
      });
    });
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('warns Instructor of the consequences before saving a Published course', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({
      isSuccess: true,
      value: { ...savedCourse, status: 'Published' },
    });
    vi.mocked(updateCourse).mockResolvedValue({ isSuccess: true, course: savedCourse });
    renderPage('/courses/c1');
    await screen.findByDisplayValue('C# cơ bản');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    const dialog = await screen.findByRole('dialog');
    expect(dialog).toHaveTextContent('Khóa sẽ ẩn với Khách cho đến khi Admin duyệt');
    expect(dialog).toHaveTextContent('Học viên đã mua vẫn học bản đã duyệt gần nhất');
    expect(updateCourse).not.toHaveBeenCalled();
    await userEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }));
    await waitFor(() => {
      expect(updateCourse).toHaveBeenCalledTimes(1);
    });
  });

  it('does not save a Published course when Instructor goes back from the modal', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({
      isSuccess: true,
      value: { ...savedCourse, status: 'Published' },
    });
    renderPage('/courses/c1');
    await screen.findByDisplayValue('C# cơ bản');
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Act
    const dialog = await screen.findByRole('dialog');
    await userEvent.click(within(dialog).getByRole('button', { name: 'Quay lại' }));

    // Assert
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    });
    expect(updateCourse).not.toHaveBeenCalled();
  });

  it('tells Admin that editing a Published course needs no re-approval', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({
      isSuccess: true,
      value: { ...savedCourse, status: 'Published' },
    });
    renderPage('/courses/c1', 'Admin');
    await screen.findByDisplayValue('C# cơ bản');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByRole('dialog')).toHaveTextContent('không cần duyệt lại');
  });

  it('shows the current thumbnail with the course title as alt text', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({
      isSuccess: true,
      value: { ...savedCourse, thumbnailUrl: 'https://storage.test/c1/a.png' },
    });

    // Act
    renderPage('/courses/c1');

    // Assert
    expect(await screen.findByAltText('C# cơ bản')).toHaveAttribute(
      'src',
      'https://storage.test/c1/a.png',
    );
  });

  it('shows an error banner when the course cannot be loaded and retries', async () => {
    // Arrange
    vi.mocked(getCourse)
      .mockResolvedValueOnce({ isSuccess: false })
      .mockResolvedValueOnce({ isSuccess: true, value: savedCourse });
    renderPage('/courses/c1');

    // Act
    expect(await screen.findByText(/Có sự cố khi tải dữ liệu/)).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByDisplayValue('C# cơ bản')).toBeInTheDocument();
  });

  it('warns before closing the tab with unsaved changes only', async () => {
    // Arrange
    renderPage('/courses/new');
    const title = await screen.findByLabelText(/Tiêu đề khóa học/);
    const pristine = new Event('beforeunload', { cancelable: true });

    // Act
    window.dispatchEvent(pristine);
    await userEvent.type(title, 'A');
    const dirty = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(dirty);

    // Assert
    expect(pristine.defaultPrevented).toBe(false);
    expect(dirty.defaultPrevented).toBe(true);
  });

  it('validates a required field when leaving it and clears the error once it is filled', async () => {
    // Arrange
    renderPage('/courses/new');
    const title = await screen.findByLabelText(/Tiêu đề khóa học/);

    // Act
    await userEvent.click(title);
    await userEvent.tab();

    // Assert
    expect(await screen.findByText('Bạn cần nhập Tiêu đề khóa học')).toBeInTheDocument();
    expect(screen.queryByText('Bạn cần chọn Category')).not.toBeInTheDocument();
    await userEvent.type(title, 'A');
    await userEvent.tab();
    await waitFor(() => {
      expect(screen.queryByText('Bạn cần nhập Tiêu đề khóa học')).not.toBeInTheDocument();
    });
  });

  it('leaves at once when the form has no unsaved change', async () => {
    // Arrange
    renderPage('/courses/new');
    await screen.findByLabelText(/Tiêu đề khóa học/);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Quay lại' }));

    // Assert
    expect(await screen.findByText('Danh sách')).toBeInTheDocument();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('asks before leaving with unsaved changes and stays when Instructor goes back', async () => {
    // Arrange
    renderPage('/courses/new');
    await userEvent.type(await screen.findByLabelText(/Tiêu đề khóa học/), 'A');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Quay lại' }));

    // Assert
    const dialog = await screen.findByRole('dialog');
    expect(dialog).toHaveTextContent('Rời trang mà chưa lưu?');
    await userEvent.click(within(dialog).getByRole('button', { name: 'Quay lại' }));
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    });
    expect(screen.getByLabelText(/Tiêu đề khóa học/)).toHaveValue('A');
    expect(screen.queryByText('Danh sách')).not.toBeInTheDocument();
  });

  it('leaves and drops the changes when Instructor confirms', async () => {
    // Arrange
    renderPage('/courses/new');
    await userEvent.type(await screen.findByLabelText(/Tiêu đề khóa học/), 'A');
    await userEvent.click(screen.getByRole('button', { name: 'Quay lại' }));

    // Act
    await userEvent.click(
      within(await screen.findByRole('dialog')).getByRole('button', { name: 'Rời trang' }),
    );

    // Assert
    expect(await screen.findByText('Danh sách')).toBeInTheDocument();
  });

  it('does not ask again after a successful save navigates away', async () => {
    // Arrange
    vi.mocked(createCourse).mockResolvedValue({ isSuccess: true, course: savedCourse });
    renderPage('/courses/new');
    await fillRequired();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText('Danh sách')).toBeInTheDocument();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('submits a Draft course for approval from the edit form and shows it as waiting for Admin', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({ isSuccess: true, value: savedCourse });
    vi.mocked(listLessons).mockResolvedValue({
      isSuccess: true,
      value: [
        {
          lessonId: 'l1',
          courseId: 'c1',
          lessonTitle: 'Bài 1',
          lessonOrder: 1,
          isPreview: false,
          videoProcessingStatus: null,
        },
      ],
    });
    vi.mocked(submitCourse).mockResolvedValue({
      isSuccess: true,
      course: { ...savedCourse, status: 'PendingApproval' },
    });
    renderPage('/courses/c1');
    const button = await screen.findByRole('button', { name: 'Gửi duyệt' });
    await waitFor(() => {
      expect(button).toBeEnabled();
    });

    // Act
    await userEvent.click(button);

    // Assert
    expect(submitCourse).toHaveBeenCalledWith('c1');
    expect(
      await screen.findByText('Admin sẽ duyệt khóa này. Bạn không cần làm gì thêm.'),
    ).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Gửi duyệt' })).not.toBeInTheDocument();
  });

  it('shows the Lý do từ chối banner of a Rejected course and resubmits it', async () => {
    // Arrange
    vi.mocked(getCourse).mockResolvedValue({
      isSuccess: true,
      value: { ...savedCourse, status: 'Rejected', rejectionReason: 'Thiếu mô tả' },
    });
    vi.mocked(resubmitCourse).mockResolvedValue({
      isSuccess: true,
      course: { ...savedCourse, status: 'PendingApproval' },
    });
    renderPage('/courses/c1');
    expect(await screen.findByText(/Lý do từ chối: Thiếu mô tả/)).toBeInTheDocument();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Gửi lại' }));

    // Assert
    expect(resubmitCourse).toHaveBeenCalledWith('c1');
    expect(
      await screen.findByText('Admin sẽ duyệt khóa này. Bạn không cần làm gì thêm.'),
    ).toBeInTheDocument();
  });
});
