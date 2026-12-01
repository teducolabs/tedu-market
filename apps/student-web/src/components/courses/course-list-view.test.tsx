import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { CourseListQuery } from '../../lib/courses/course-list-query';
import { CourseListView } from './course-list-view';

const pushMock = vi.hoisted(() => vi.fn());
vi.mock('next/navigation', () => ({ useRouter: () => ({ push: pushMock }) }));

const QUERY: CourseListQuery = { categoryId: null, searchText: null, sort: null, pageNumber: 1 };
const CATEGORIES = [{ categoryId: 'c1', name: 'Lập trình web' }];

function course(index: number) {
  return {
    courseId: `k${String(index)}`,
    title: `Khóa ${String(index)}`,
    slug: `khoa-${String(index)}`,
    price: 100000,
    thumbnailUrl: null,
    categoryId: 'c1',
    categoryName: 'Lập trình web',
    instructorProfileId: 'p1',
    instructorDisplayName: 'Nguyễn Văn A',
  };
}

describe('CourseListView', () => {
  beforeEach(() => {
    pushMock.mockClear();
  });

  it('renders one card per course and pagination links when there are more pages', () => {
    // Arrange
    const data = { courses: [course(1), course(2)], categories: CATEGORIES, totalCount: 30 };

    // Act
    render(<CourseListView data={data} query={{ ...QUERY, searchText: 'khóa', pageNumber: 2 }} />);

    // Assert
    expect(screen.getAllByRole('heading', { level: 2 })).toHaveLength(2);
    expect(screen.getByRole('link', { name: 'Trang trước' })).toHaveAttribute(
      'href',
      '/courses?search=kh%C3%B3a',
    );
    expect(screen.getByRole('link', { name: 'Trang sau' })).toHaveAttribute(
      'href',
      '/courses?search=kh%C3%B3a&page=3',
    );
    expect(screen.getByText('Trang 2 / 3')).toBeInTheDocument();
  });

  it('shows Chưa có khóa học nào when nothing is filtered and list is empty', () => {
    // Arrange / Act
    render(
      <CourseListView
        data={{ courses: [], categories: CATEGORIES, totalCount: 0 }}
        query={QUERY}
      />,
    );

    // Assert
    expect(screen.getByText('Chưa có khóa học nào')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Xóa bộ lọc' })).not.toBeInTheDocument();
  });

  it('shows no-results message and clears filters when search finds nothing', async () => {
    // Arrange
    const user = userEvent.setup();
    render(
      <CourseListView
        data={{ courses: [], categories: CATEGORIES, totalCount: 0 }}
        query={{ ...QUERY, searchText: 'zzz' }}
      />,
    );

    // Act
    await user.click(screen.getByRole('button', { name: 'Xóa bộ lọc' }));

    // Assert
    expect(screen.getByText('Không tìm thấy khóa học phù hợp')).toBeInTheDocument();
    expect(pushMock).toHaveBeenCalledWith('/courses');
  });

  it('preselects current filters and offers relevance sort only when searching', () => {
    // Arrange / Act
    const { rerender } = render(
      <CourseListView
        data={{ courses: [course(1)], categories: CATEGORIES, totalCount: 1 }}
        query={{ ...QUERY, categoryId: 'c1', searchText: 'web' }}
      />,
    );

    // Assert
    expect(screen.getByLabelText('Từ khóa')).toHaveValue('web');
    expect(screen.getByLabelText('Category')).toHaveValue('c1');
    expect(screen.getByLabelText('Sắp xếp')).toHaveValue('relevance');

    // Act
    rerender(
      <CourseListView
        data={{ courses: [course(1)], categories: CATEGORIES, totalCount: 1 }}
        query={QUERY}
      />,
    );

    // Assert
    expect(screen.queryByRole('option', { name: 'Liên quan nhất' })).not.toBeInTheDocument();
  });
});
