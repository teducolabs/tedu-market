import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  listManagedCourses,
  type CourseListItem,
  type CoursePage,
} from '../lib/courses/course-api';
import type { AdminAppRole } from '../lib/sidebar-items';
import { CoursesPage } from './courses-page';

vi.mock('../lib/courses/course-api', () => ({ listManagedCourses: vi.fn() }));

const course = (overrides: Partial<CourseListItem> = {}): CourseListItem => ({
  courseId: 'c1',
  title: 'C# cơ bản',
  slug: 'c-co-ban',
  price: 1200000,
  status: 'Draft',
  thumbnailUrl: null,
  categoryId: 'cat1',
  categoryName: 'Lập trình',
  instructorProfileId: 'p1',
  instructorDisplayName: 'Cô Lan',
  updatedAt: '2026-11-30T17:05:00Z',
  ...overrides,
});
const pageOf = (items: CourseListItem[], totalCount = items.length): CoursePage => ({
  items,
  pageNumber: 1,
  pageSize: 20,
  totalCount,
});
const succeed = (page: CoursePage) => ({ isSuccess: true as const, value: page });

const renderPage = (role: AdminAppRole = 'Instructor') =>
  render(
    <MemoryRouter initialEntries={['/courses']}>
      <Routes>
        <Route element={<Outlet context={{ role }} />}>
          <Route path="/courses" element={<CoursesPage />} />
          <Route path="/courses/new" element={<p>Trang tạo</p>} />
          <Route path="/courses/:courseId" element={<p>Trang sửa</p>} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );

describe('CoursesPage', () => {
  beforeEach(() => {
    vi.mocked(listManagedCourses).mockReset();
  });

  it('shows title, Category, price, status badge and update time of each course', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed(pageOf([course()])));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('C# cơ bản')).toBeInTheDocument();
    expect(screen.getByText('Lập trình')).toBeInTheDocument();
    expect(screen.getByText(/1\.200\.000/)).toBeInTheDocument();
    expect(within(screen.getByRole('table')).getByText('Chưa đăng')).toBeInTheDocument();
    expect(screen.getByText('01/12/2026 00:05')).toBeInTheDocument();
  });

  it('hides the Instructor column for Instructor and shows it for Admin', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed(pageOf([course()])));

    // Act
    const { unmount } = renderPage('Instructor');
    await screen.findByText('C# cơ bản');

    // Assert
    expect(screen.queryByRole('columnheader', { name: 'Instructor' })).not.toBeInTheDocument();
    unmount();
    renderPage('Admin');
    expect(await screen.findByRole('columnheader', { name: 'Instructor' })).toBeInTheDocument();
    expect(screen.getByText('Cô Lan')).toBeInTheDocument();
  });

  it('shows an empty state whose button opens the create page', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed(pageOf([])));
    renderPage();
    await screen.findByText('Bạn chưa có khóa học nào');

    // Act
    const buttons = screen.getAllByRole('button', { name: 'Tạo khóa học' });
    await userEvent.click(buttons[buttons.length - 1] ?? buttons[0] ?? document.body);

    // Assert
    expect(await screen.findByText('Trang tạo')).toBeInTheDocument();
  });

  it('opens the edit page of the chosen course', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed(pageOf([course()])));
    renderPage();

    // Act
    await userEvent.click(await screen.findByRole('button', { name: 'Sửa Khóa học C# cơ bản' }));

    // Assert
    expect(await screen.findByText('Trang sửa')).toBeInTheDocument();
  });

  it('shows an error banner and reloads on retry', async () => {
    // Arrange
    vi.mocked(listManagedCourses)
      .mockResolvedValueOnce({ isSuccess: false })
      .mockResolvedValueOnce(succeed(pageOf([course()])));
    renderPage();

    // Act
    expect(await screen.findByText(/Có sự cố khi tải danh sách/)).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByText('C# cơ bản')).toBeInTheDocument();
  });

  it('pages through the list 20 rows at a time', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockImplementation(({ pageNumber }) =>
      Promise.resolve(succeed({ ...pageOf([course()], 25), pageNumber })),
    );
    renderPage();
    await screen.findByText('Trang 1/2');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Trang sau' }));

    // Assert
    await waitFor(() => {
      expect(listManagedCourses).toHaveBeenLastCalledWith(
        expect.objectContaining({ pageNumber: 2 }),
      );
    });
    expect(await screen.findByText('Trang 2/2')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Trang trước' })).toBeEnabled();
    expect(screen.getByRole('button', { name: 'Trang sau' })).toBeDisabled();
  });

  it('searches by title when the search form is submitted and goes back to page 1', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed(pageOf([course()])));
    renderPage();
    await screen.findByText('C# cơ bản');

    // Act
    await userEvent.type(screen.getByLabelText('Tiêu đề khóa học'), '  lap trinh {Enter}');

    // Assert
    await waitFor(() => {
      expect(listManagedCourses).toHaveBeenLastCalledWith({
        pageNumber: 1,
        status: null,
        searchText: 'lap trinh',
        sort: null,
      });
    });
  });

  it('filters by status at once', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed(pageOf([course()])));
    renderPage();
    await screen.findByText('C# cơ bản');

    // Act
    await userEvent.selectOptions(screen.getByLabelText('Trạng thái'), 'Rejected');

    // Assert
    await waitFor(() => {
      expect(listManagedCourses).toHaveBeenLastCalledWith(
        expect.objectContaining({ status: 'Rejected' }),
      );
    });
  });

  it('cycles a column sort ascending, descending, then back to the default order', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(succeed(pageOf([course()])));
    renderPage();
    await screen.findByText('C# cơ bản');
    const header = () => screen.getByRole('columnheader', { name: /Giá/ });
    const lastSort = () => vi.mocked(listManagedCourses).mock.lastCall?.[0].sort;

    // Act / Assert
    await userEvent.click(within(header()).getByRole('button'));
    await waitFor(() => {
      expect(lastSort()).toEqual({ column: 'price', direction: 'asc' });
    });
    expect(header()).toHaveAttribute('aria-sort', 'ascending');
    await userEvent.click(within(header()).getByRole('button'));
    await waitFor(() => {
      expect(lastSort()).toEqual({ column: 'price', direction: 'desc' });
    });
    expect(header()).toHaveAttribute('aria-sort', 'descending');
    await userEvent.click(within(header()).getByRole('button'));
    await waitFor(() => {
      expect(lastSort()).toBeNull();
    });
    expect(header()).toHaveAttribute('aria-sort', 'none');
  });

  it('shows "no results" with a clear-filters button when filters match nothing', async () => {
    // Arrange
    vi.mocked(listManagedCourses)
      .mockResolvedValueOnce(succeed(pageOf([course()])))
      .mockResolvedValueOnce(succeed(pageOf([])))
      .mockResolvedValue(succeed(pageOf([course()])));
    renderPage();
    await screen.findByText('C# cơ bản');
    await userEvent.selectOptions(screen.getByLabelText('Trạng thái'), 'Published');
    expect(await screen.findByText('Không có khóa học nào khớp bộ lọc.')).toBeInTheDocument();

    // Act
    const clearButtons = screen.getAllByRole('button', { name: 'Xóa bộ lọc' });
    await userEvent.click(
      clearButtons[clearButtons.length - 1] ?? clearButtons[0] ?? document.body,
    );

    // Assert
    expect(await screen.findByText('C# cơ bản')).toBeInTheDocument();
    expect(screen.getByLabelText('Trạng thái')).toHaveValue('');
    expect(vi.mocked(listManagedCourses).mock.lastCall?.[0]).toEqual({
      pageNumber: 1,
      status: null,
      searchText: '',
      sort: null,
    });
  });
});
