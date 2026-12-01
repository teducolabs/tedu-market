import { render, screen } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import HomePage, { metadata } from './page';

const fetchCourseListMock = vi.hoisted(() => vi.fn());
vi.mock('../lib/courses/fetch-course-list', () => ({ fetchCourseList: fetchCourseListMock }));
vi.mock('next/navigation', () => ({ useRouter: () => ({ push: vi.fn() }) }));

describe('HomePage', () => {
  beforeEach(() => {
    fetchCourseListMock.mockResolvedValue({ courses: [], categories: [], totalCount: 0 });
  });

  it('renders course list heading and has metadata', async () => {
    // Arrange / Act
    render(await HomePage({ searchParams: Promise.resolve({}) }));

    // Assert
    expect(
      screen.getByRole('heading', { level: 1, name: 'Danh sách khóa học' }),
    ).toBeInTheDocument();
    expect(screen.getByText('Chưa có khóa học nào')).toBeInTheDocument();
    expect(metadata.title).toEqual({ absolute: 'Danh sách khóa học | TEDU Market' });
    expect(metadata.description).toBeTruthy();
  });
});
