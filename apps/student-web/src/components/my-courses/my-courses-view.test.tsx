import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { MyCoursesView } from './my-courses-view';

const pushMock = vi.hoisted(() => vi.fn());
vi.mock('next/navigation', () => ({ useRouter: () => ({ push: pushMock }) }));

const COURSE = {
  courseId: 'k1',
  title: 'Lập trình React',
  slug: 'lap-trinh-react',
  thumbnailUrl: 'https://cdn.example.com/k1.png',
  instructorDisplayName: 'Nguyễn Văn A',
  enrolledAt: '2026-12-01T10:00:00Z',
};

describe('MyCoursesView', () => {
  it('shows each course with its title, Instructor and a link to the course detail', () => {
    // Arrange / Act
    render(<MyCoursesView courses={[COURSE]} />);

    // Assert
    expect(screen.getByRole('link')).toHaveAttribute('href', '/courses/lap-trinh-react');
    expect(screen.getByRole('heading', { name: 'Lập trình React' })).toBeInTheDocument();
    expect(screen.getByText('Nguyễn Văn A')).toBeInTheDocument();
    expect(screen.getByRole('img', { name: 'Lập trình React' })).toBeInTheDocument();
  });

  it('shows a placeholder instead of an image when the course has no thumbnail', () => {
    // Arrange / Act
    render(<MyCoursesView courses={[{ ...COURSE, thumbnailUrl: null }]} />);

    // Assert
    expect(screen.queryByRole('img')).not.toBeInTheDocument();
  });

  it('shows the empty state with Xem khóa học when there is no course', async () => {
    // Arrange
    render(<MyCoursesView courses={[]} />);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Xem khóa học' }));

    // Assert
    expect(screen.getByText('Bạn chưa có khóa học nào')).toBeInTheDocument();
    expect(pushMock).toHaveBeenCalledWith('/courses');
  });
});
