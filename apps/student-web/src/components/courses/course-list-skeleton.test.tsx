import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import CourseListError from '../../app/courses/error';
import { CourseListSkeleton } from './course-list-skeleton';

describe('CourseListSkeleton', () => {
  it('announces loading state to screen readers', () => {
    // Arrange / Act
    render(<CourseListSkeleton />);

    // Assert
    expect(screen.getByRole('status')).toHaveTextContent('Đang tải danh sách khóa học…');
  });
});

describe('CourseListError', () => {
  it('shows friendly message without technical details and retries on click', async () => {
    // Arrange
    const reset = vi.fn();
    const user = userEvent.setup();
    render(<CourseListError error={new Error('boom: stack')} reset={reset} />);

    // Act
    await user.click(screen.getByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(screen.getByRole('alert')).toHaveTextContent('Có sự cố khi tải dữ liệu');
    expect(screen.queryByText(/boom/)).not.toBeInTheDocument();
    expect(reset).toHaveBeenCalledOnce();
  });
});
