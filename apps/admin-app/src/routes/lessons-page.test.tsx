import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { MemoryRouter, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getCourse } from '../lib/courses/course-api';
import {
  createLesson,
  deleteLesson,
  listLessons,
  reorderLessons,
  setLessonPreview,
  updateLesson,
  type LessonItem,
} from '../lib/lessons/lesson-api';
import { LessonsPage } from './lessons-page';

vi.mock('../lib/courses/course-api', () => ({ getCourse: vi.fn() }));
vi.mock('../lib/lessons/lesson-api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../lib/lessons/lesson-api')>()),
  listLessons: vi.fn(),
  createLesson: vi.fn(),
  updateLesson: vi.fn(),
  deleteLesson: vi.fn(),
  reorderLessons: vi.fn(),
  setLessonPreview: vi.fn(),
}));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: vi.fn(),
  showErrorToast: vi.fn(),
}));

const lesson = (
  id: string,
  order: number,
  isPreview = false,
  videoProcessingStatus: LessonItem['videoProcessingStatus'] = null,
): LessonItem => ({
  lessonId: id,
  courseId: 'c1',
  lessonTitle: `Bài ${id}`,
  lessonOrder: order,
  isPreview,
  videoProcessingStatus,
});
const three = [lesson('a', 1), lesson('b', 2), lesson('c', 3)];
const succeed = <T,>(value: T) => ({ isSuccess: true as const, value });

const renderPage = () =>
  render(
    <MemoryRouter initialEntries={['/courses/c1/lessons']}>
      <Routes>
        <Route path="/courses" element={<p>Danh sách</p>} />
        <Route path="/courses/:courseId/lessons" element={<LessonsPage />} />
      </Routes>
    </MemoryRouter>,
  );

const titles = () =>
  within(screen.getByRole('list', { name: 'Danh sách Bài học' }))
    .getAllByRole('listitem')
    .map((item) => /Bài [a-z]/.exec(item.textContent)?.[0]);

describe('LessonsPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(getCourse).mockResolvedValue(succeed({ title: 'C# cơ bản' } as never));
    vi.mocked(listLessons).mockResolvedValue(succeed(three));
  });

  it('shows each lesson video status from the lesson list without extra requests', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValue(
      succeed([lesson('a', 1, false, 'Ready'), lesson('b', 2, false, 'Failed'), lesson('c', 3)]),
    );

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Sẵn sàng')).toBeInTheDocument();
    expect(screen.getByText('Lỗi')).toBeInTheDocument();
    expect(screen.getAllByText('Chưa có Video')).toHaveLength(1);
  });

  it('lists lessons in LessonOrder under the course title', async () => {
    // Act
    renderPage();

    // Assert
    expect(await screen.findByRole('heading', { name: 'Bài học: C# cơ bản' })).toBeInTheDocument();
    expect(titles()).toEqual(['Bài a', 'Bài b', 'Bài c']);
  });

  it('shows the empty state with an add action when the course has no lesson', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValue(succeed([]));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Chưa có Bài học')).toBeInTheDocument();
  });

  it('shows an error banner and reloads on retry', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValueOnce({ isSuccess: false });
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Có sự cố khi tải dữ liệu. Bạn thử lại sau ít phút.');

    // Act
    await user.click(screen.getByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByText('Bài a')).toBeInTheDocument();
  });

  it('shows the Xem thử badge only on lessons marked as preview', async () => {
    // Arrange
    vi.mocked(listLessons).mockResolvedValue(succeed([lesson('a', 1, true), lesson('b', 2)]));

    // Act
    renderPage();

    // Assert
    await screen.findByText('Bài a');
    expect(screen.getAllByText('Xem thử')).toHaveLength(1);
    expect(screen.getByRole('checkbox', { name: 'Bài học xem thử: Bài a' })).toBeChecked();
    expect(screen.getByRole('checkbox', { name: 'Bài học xem thử: Bài b' })).not.toBeChecked();
  });

  it('marks a lesson as preview and shows the badge', async () => {
    // Arrange
    vi.mocked(setLessonPreview).mockResolvedValue(succeed(lesson('b', 2, true)));
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài b');

    // Act
    await user.click(screen.getByRole('checkbox', { name: 'Bài học xem thử: Bài b' }));

    // Assert
    expect(setLessonPreview).toHaveBeenCalledWith('c1', 'b', true);
    expect(await screen.findByText('Xem thử', { selector: 'span' })).toBeInTheDocument();
  });

  it('keeps the lesson unmarked and shows an error toast when the preview change fails', async () => {
    // Arrange
    vi.mocked(setLessonPreview).mockResolvedValue({ isSuccess: false });
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài b');

    // Act
    await user.click(screen.getByRole('checkbox', { name: 'Bài học xem thử: Bài b' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith(
        'Không thể đổi Bài học xem thử. Bạn thử lại sau ít phút.',
      );
    });
    expect(screen.getByRole('checkbox', { name: 'Bài học xem thử: Bài b' })).not.toBeChecked();
  });

  it('shows the required message and does not call the API when adding without a title', async () => {
    // Arrange
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài a');

    // Act
    await user.click(screen.getByRole('button', { name: 'Thêm Bài học' }));

    // Assert
    expect(await screen.findByText('Bạn cần nhập Tiêu đề bài học')).toBeInTheDocument();
    expect(createLesson).not.toHaveBeenCalled();
  });

  it('appends the new lesson at the end and clears the field', async () => {
    // Arrange
    vi.mocked(createLesson).mockResolvedValue({ isSuccess: true, lesson: lesson('d', 4) });
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài a');

    // Act
    await user.type(screen.getByRole('textbox', { name: /Tiêu đề bài học/ }), 'Bài d');
    await user.click(screen.getByRole('button', { name: 'Thêm Bài học' }));

    // Assert
    await waitFor(() => {
      expect(titles()).toEqual(['Bài a', 'Bài b', 'Bài c', 'Bài d']);
    });
    expect(createLesson).toHaveBeenCalledWith('c1', 'Bài d');
    expect(showSuccessToast).toHaveBeenCalledWith('Đã lưu');
    expect(screen.getByRole('textbox', { name: /Tiêu đề bài học/ })).toHaveValue('');
  });

  it('shows the server title error under the field when adding fails with 400', async () => {
    // Arrange
    vi.mocked(createLesson).mockResolvedValue({
      isSuccess: false,
      lessonTitleError: 'Tiêu đề bài học tối đa 200 ký tự',
      message: null,
    });
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài a');

    // Act
    await user.type(screen.getByRole('textbox', { name: /Tiêu đề bài học/ }), 'x');
    await user.click(screen.getByRole('button', { name: 'Thêm Bài học' }));

    // Assert
    expect(await screen.findByText('Tiêu đề bài học tối đa 200 ký tự')).toBeInTheDocument();
  });

  it('edits the title inline and shows the saved title', async () => {
    // Arrange
    vi.mocked(updateLesson).mockResolvedValue({
      isSuccess: true,
      lesson: { ...lesson('b', 2), lessonTitle: 'Tên mới' },
    });
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài b');

    // Act
    await user.click(screen.getByRole('button', { name: 'Sửa Bài học Bài b' }));
    const input = screen.getByDisplayValue('Bài b');
    await user.clear(input);
    await user.type(input, 'Tên mới');
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText('Tên mới')).toBeInTheDocument();
    expect(updateLesson).toHaveBeenCalledWith('c1', 'b', 'Tên mới');
  });

  it('does not call the API when the edited title is blank', async () => {
    // Arrange
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài b');

    // Act
    await user.click(screen.getByRole('button', { name: 'Sửa Bài học Bài b' }));
    await user.clear(screen.getByDisplayValue('Bài b'));
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText('Bạn cần nhập Tiêu đề bài học')).toBeInTheDocument();
    expect(updateLesson).not.toHaveBeenCalled();
  });

  it('asks for confirmation, deletes the lesson and reloads the compacted order', async () => {
    // Arrange
    vi.mocked(deleteLesson).mockResolvedValue({ isSuccess: true });
    vi.mocked(listLessons)
      .mockResolvedValueOnce(succeed(three))
      .mockResolvedValueOnce(succeed([lesson('a', 1), lesson('c', 2)]));
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài b');

    // Act
    await user.click(screen.getByRole('button', { name: 'Xóa Bài học Bài b' }));
    expect(deleteLesson).not.toHaveBeenCalled();
    await user.click(await screen.findByRole('button', { name: 'Xóa Bài học' }));

    // Assert
    await waitFor(() => {
      expect(titles()).toEqual(['Bài a', 'Bài c']);
    });
    expect(deleteLesson).toHaveBeenCalledWith('c1', 'b');
    expect(screen.getByText('2')).toBeInTheDocument();
  });

  it('keeps the lesson and shows an error toast when deleting fails', async () => {
    // Arrange
    vi.mocked(deleteLesson).mockResolvedValue({ isSuccess: false });
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài b');

    // Act
    await user.click(screen.getByRole('button', { name: 'Xóa Bài học Bài b' }));
    await user.click(await screen.findByRole('button', { name: 'Xóa Bài học' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith(
        'Không thể xóa Bài học. Bạn thử lại sau ít phút.',
      );
    });
    expect(titles()).toEqual(['Bài a', 'Bài b', 'Bài c']);
  });

  it('saves the new order once after dragging a lesson onto another', async () => {
    // Arrange
    vi.mocked(reorderLessons).mockResolvedValue(
      succeed([lesson('b', 1), lesson('c', 2), lesson('a', 3)]),
    );
    renderPage();
    await screen.findByText('Bài a');
    const items = within(screen.getByRole('list', { name: 'Danh sách Bài học' })).getAllByRole(
      'listitem',
    );

    // Act
    const dataTransfer = { effectAllowed: 'none', setData: vi.fn() };
    fireEvent.dragStart(items.at(0) as HTMLElement, { dataTransfer });
    fireEvent.dragOver(items.at(2) as HTMLElement);
    fireEvent.drop(items.at(2) as HTMLElement);

    // Assert
    await waitFor(() => {
      expect(titles()).toEqual(['Bài b', 'Bài c', 'Bài a']);
    });
    expect(reorderLessons).toHaveBeenCalledTimes(1);
    expect(reorderLessons).toHaveBeenCalledWith('c1', ['b', 'c', 'a']);
  });

  it('moves a lesson down with the keyboard buttons', async () => {
    // Arrange
    vi.mocked(reorderLessons).mockResolvedValue(
      succeed([lesson('b', 1), lesson('a', 2), lesson('c', 3)]),
    );
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài a');

    // Act
    await user.click(screen.getByRole('button', { name: 'Chuyển xuống: Bài a' }));

    // Assert
    await waitFor(() => {
      expect(titles()).toEqual(['Bài b', 'Bài a', 'Bài c']);
    });
    expect(reorderLessons).toHaveBeenCalledWith('c1', ['b', 'a', 'c']);
  });

  it('disables moving the first lesson up and the last lesson down', async () => {
    // Act
    renderPage();
    await screen.findByText('Bài a');

    // Assert
    expect(screen.getByRole('button', { name: 'Chuyển lên: Bài a' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Chuyển xuống: Bài c' })).toBeDisabled();
  });

  it('restores the previous order and shows an error toast when saving the order fails', async () => {
    // Arrange
    vi.mocked(reorderLessons).mockResolvedValue({ isSuccess: false });
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Bài a');

    // Act
    await user.click(screen.getByRole('button', { name: 'Chuyển xuống: Bài a' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith(
        'Không thể lưu thứ tự Bài học. Bạn thử lại sau ít phút.',
      );
    });
    expect(titles()).toEqual(['Bài a', 'Bài b', 'Bài c']);
  });
});
