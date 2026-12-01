import { render, screen, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { CourseDetailView } from './course-detail-view';

vi.mock('next/navigation', () => ({ useRouter: () => ({ refresh: vi.fn() }) }));
vi.mock('../../lib/cart/cart-actions', () => ({ addCourseToCart: vi.fn() }));

const COURSE = {
  courseId: 'k1',
  title: 'Lập trình React',
  slug: 'lap-trinh-react',
  description: 'Học React từ đầu.',
  price: 1200000,
  thumbnailUrl: 'https://cdn.example.com/k1.png',
  categoryId: 'c1',
  categoryName: 'Lập trình web',
  instructor: {
    instructorProfileId: 'p1',
    displayName: 'Nguyễn Văn A',
    biography: 'Giảng dạy 10 năm.',
    avatarUrl: 'https://cdn.example.com/a.png',
  },
  lessons: [
    { lessonId: 'l1', lessonTitle: 'Giới thiệu', lessonOrder: 1, isPreview: true },
    { lessonId: 'l2', lessonTitle: 'JSX', lessonOrder: 2, isPreview: false },
  ],
};

describe('CourseDetailView', () => {
  it('shows title, price, description and Instructor profile', () => {
    // Arrange / Act
    render(<CourseDetailView course={COURSE} />);

    // Assert
    expect(screen.getByRole('heading', { level: 1, name: 'Lập trình React' })).toBeInTheDocument();
    expect(screen.getByText(/1\.200\.000/)).toBeInTheDocument();
    expect(screen.getByText('Học React từ đầu.')).toBeInTheDocument();
    const instructor = screen.getByRole('region', { name: 'Instructor' });
    expect(within(instructor).getByText('Nguyễn Văn A')).toBeInTheDocument();
    expect(within(instructor).getByText('Giảng dạy 10 năm.')).toBeInTheDocument();
  });

  it('lists lessons in order and marks only the preview lesson with Xem thử', () => {
    // Arrange / Act
    render(<CourseDetailView course={COURSE} />);

    // Assert
    const items = screen.getAllByRole('listitem');
    expect(items).toHaveLength(2);
    expect(within(items[0] as HTMLElement).getByText('Giới thiệu')).toBeInTheDocument();
    expect(within(items[0] as HTMLElement).getByText('Xem thử')).toBeInTheDocument();
    expect(within(items[1] as HTMLElement).queryByText('Xem thử')).not.toBeInTheDocument();
  });

  it('hides optional parts when the course has no thumbnail, description or Instructor profile', () => {
    // Arrange / Act
    render(
      <CourseDetailView
        course={{
          ...COURSE,
          thumbnailUrl: null,
          description: null,
          categoryName: '',
          instructor: {
            instructorProfileId: 'p1',
            displayName: null,
            biography: null,
            avatarUrl: null,
          },
          lessons: [],
        }}
      />,
    );

    // Assert
    expect(screen.queryByRole('img')).not.toBeInTheDocument();
    expect(screen.queryByText('Mô tả khóa học')).not.toBeInTheDocument();
    expect(screen.queryByRole('region', { name: 'Instructor' })).not.toBeInTheDocument();
    expect(screen.getByText('Khóa học chưa có bài học.')).toBeInTheDocument();
  });

  it('shows Thêm vào giỏ for a student who can buy the course', () => {
    // Arrange / Act
    render(<CourseDetailView course={COURSE} purchaseState="CanBuy" />);

    // Assert
    expect(screen.getByRole('button', { name: 'Thêm vào giỏ' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Vào học' })).not.toBeInTheDocument();
  });

  it('shows Vào học instead of Thêm vào giỏ when the student has an Enrollment', () => {
    // Arrange / Act
    render(<CourseDetailView course={COURSE} purchaseState="Owned" />);

    // Assert
    expect(screen.getByRole('link', { name: 'Vào học' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Thêm vào giỏ' })).not.toBeInTheDocument();
  });
});
