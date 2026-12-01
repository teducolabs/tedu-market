import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { listManagedCourses } from '../lib/courses/course-api';
import { CouponCoursePicker } from './coupon-course-picker';

vi.mock('../lib/courses/course-api', () => ({
  listManagedCourses: vi.fn(),
}));

const page = (titles: [string, string][]) =>
  ({
    isSuccess: true,
    value: {
      items: titles.map(([courseId, title]) => ({ courseId, title })),
      pageNumber: 1,
      pageSize: 20,
      totalCount: titles.length,
    },
  }) as never;

describe('CouponCoursePicker', () => {
  beforeEach(() => {
    vi.mocked(listManagedCourses).mockReset();
  });

  it('lists published courses and adds the ticked one to the selection', async () => {
    // Arrange
    const user = userEvent.setup();
    const onChange = vi.fn();
    vi.mocked(listManagedCourses).mockResolvedValue(page([['k1', 'React cơ bản']]));
    render(<CouponCoursePicker selectedCourses={[]} onChange={onChange} />);

    // Act
    await user.click(await screen.findByRole('checkbox', { name: 'React cơ bản' }));

    // Assert
    expect(onChange).toHaveBeenCalledWith([{ courseId: 'k1', title: 'React cơ bản' }]);
    expect(listManagedCourses).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Published', searchText: '' }),
    );
  });

  it('removes a selected course with the Bỏ button', async () => {
    // Arrange
    const user = userEvent.setup();
    const onChange = vi.fn();
    vi.mocked(listManagedCourses).mockResolvedValue(page([['k1', 'React cơ bản']]));
    render(
      <CouponCoursePicker
        selectedCourses={[{ courseId: 'k1', title: 'React cơ bản' }]}
        onChange={onChange}
      />,
    );

    // Act
    await user.click(screen.getByRole('button', { name: 'Bỏ Khóa học React cơ bản' }));

    // Assert
    expect(onChange).toHaveBeenCalledWith([]);
    expect(await screen.findByRole('checkbox', { name: 'React cơ bản' })).toBeChecked();
  });

  it('searches by title when pressing Enter in the search box', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listManagedCourses).mockResolvedValue(page([['k1', 'React cơ bản']]));
    render(<CouponCoursePicker selectedCourses={[]} onChange={vi.fn()} />);
    await screen.findByRole('checkbox', { name: 'React cơ bản' });

    // Act
    await user.type(screen.getByLabelText('Tìm Khóa học'), ' vue {Enter}');

    // Assert
    expect(listManagedCourses).toHaveBeenLastCalledWith(
      expect.objectContaining({ searchText: 'vue' }),
    );
  });

  it('shows an empty message when no course matches', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(page([]));

    // Act
    render(<CouponCoursePicker selectedCourses={[]} onChange={vi.fn()} />);

    // Assert
    expect(await screen.findByText('Không có Khóa học Đã đăng phù hợp.')).toBeInTheDocument();
    expect(screen.getByText('Chưa chọn Khóa học nào.')).toBeInTheDocument();
  });

  it('shows an error and retries when loading courses fails', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listManagedCourses).mockResolvedValueOnce({ isSuccess: false });
    vi.mocked(listManagedCourses).mockResolvedValueOnce(page([['k1', 'React cơ bản']]));
    render(<CouponCoursePicker selectedCourses={[]} onChange={vi.fn()} />);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByRole('checkbox', { name: 'React cơ bản' })).toBeInTheDocument();
  });

  it('shows the field error under the picker', async () => {
    // Arrange
    vi.mocked(listManagedCourses).mockResolvedValue(page([]));

    // Act
    render(
      <CouponCoursePicker
        selectedCourses={[]}
        onChange={vi.fn()}
        error="Chọn ít nhất 1 Khóa học"
      />,
    );

    // Assert
    expect(await screen.findByRole('alert')).toHaveTextContent('Chọn ít nhất 1 Khóa học');
  });
});
