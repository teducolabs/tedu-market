import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  clearInstructorShareRate,
  getInstructorProfile,
  setInstructorShareRate,
  updateInstructorProfile,
} from '../lib/instructors/instructor-api';
import type { AdminAppRole } from '../lib/sidebar-items';
import { InstructorProfileEditPage } from './instructor-profile-edit-page';

vi.mock('../lib/instructors/instructor-api', () => ({
  getInstructorProfile: vi.fn(),
  updateInstructorProfile: vi.fn(),
  setInstructorShareRate: vi.fn(),
  clearInstructorShareRate: vi.fn(),
}));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: vi.fn(),
  showErrorToast: vi.fn(),
}));

const profile = {
  instructorProfileId: 'p1',
  displayName: 'Cô Lan',
  biography: '',
  avatarUrl: '',
  instructorShareRate: null,
  defaultShareRate: 70,
};

const renderPage = (role: AdminAppRole = 'Admin') =>
  render(
    <MemoryRouter initialEntries={['/instructors/p1']}>
      <Routes>
        <Route element={<Outlet context={{ role }} />}>
          <Route path="/instructors" element={<p>Danh sách</p>} />
          <Route path="/instructors/:instructorProfileId" element={<InstructorProfileEditPage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );

describe('InstructorProfileEditPage', () => {
  beforeEach(() => {
    vi.mocked(getInstructorProfile).mockReset();
    vi.mocked(updateInstructorProfile).mockReset();
    vi.mocked(setInstructorShareRate).mockReset();
    vi.mocked(clearInstructorShareRate).mockReset();
    vi.mocked(showSuccessToast).mockReset();
    vi.mocked(showErrorToast).mockReset();
  });

  it('shows no permission for Instructor', () => {
    // Arrange / Act
    renderPage('Instructor');

    // Assert
    expect(screen.getByText('Bạn không có quyền vào mục này.')).toBeInTheDocument();
    expect(getInstructorProfile).not.toHaveBeenCalled();
  });

  it('shows error and retries when loading fails', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValueOnce({ isSuccess: false });
    vi.mocked(getInstructorProfile).mockResolvedValueOnce({ isSuccess: true, value: profile });
    renderPage();

    // Act
    await user.click(await screen.findByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByLabelText(/Tên hiển thị/)).toHaveValue('Cô Lan');
  });

  it('shows required error without calling the api when display name is empty', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValue({
      isSuccess: true,
      value: { ...profile, displayName: '' },
    });
    renderPage();
    await screen.findByLabelText(/Tên hiển thị/);

    // Act
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText('Bạn cần nhập Tên hiển thị')).toBeInTheDocument();
    expect(updateInstructorProfile).not.toHaveBeenCalled();
  });

  it('saves, shows toast and returns to the list when save succeeds', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValue({ isSuccess: true, value: profile });
    vi.mocked(updateInstructorProfile).mockResolvedValue({ isSuccess: true });
    renderPage();
    const input = await screen.findByLabelText(/Tên hiển thị/);

    // Act
    await user.clear(input);
    await user.type(input, 'Cô Hoa');
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(updateInstructorProfile).toHaveBeenCalledWith('p1', {
        displayName: 'Cô Hoa',
        biography: '',
        avatarUrl: '',
      });
    });
    expect(showSuccessToast).toHaveBeenCalledWith('Đã lưu');
    expect(await screen.findByText('Danh sách')).toBeInTheDocument();
  });

  it('shows field error under the input when server returns 400', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValue({ isSuccess: true, value: profile });
    vi.mocked(updateInstructorProfile).mockResolvedValue({
      isSuccess: false,
      fieldErrors: { avatarUrl: 'Phải là đường dẫn http hoặc https hợp lệ' },
      message: null,
    });
    renderPage();
    await screen.findByLabelText(/Tên hiển thị/);

    // Act
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText('Phải là đường dẫn http hoặc https hợp lệ')).toBeInTheDocument();
    expect(showErrorToast).not.toHaveBeenCalled();
  });

  it('shows error toast when save fails without field errors', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValue({ isSuccess: true, value: profile });
    vi.mocked(updateInstructorProfile).mockResolvedValue({
      isSuccess: false,
      fieldErrors: {},
      message: 'Có sự cố khi lưu hồ sơ. Bạn thử lại sau ít phút.',
    });
    renderPage();
    await screen.findByLabelText(/Tên hiển thị/);

    // Act
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith(
        'Có sự cố khi lưu hồ sơ. Bạn thử lại sau ít phút.',
      );
    });
  });

  it('shows the Tỷ lệ chia chung when the Instructor has no own rate', async () => {
    // Arrange
    vi.mocked(getInstructorProfile).mockResolvedValue({ isSuccess: true, value: profile });

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Đang dùng Tỷ lệ chia chung 70%.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Xóa Tỷ lệ chia riêng' })).not.toBeInTheDocument();
  });

  it('sets the Tỷ lệ chia riêng and shows it on the Instructor when save succeeds', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValue({ isSuccess: true, value: profile });
    vi.mocked(setInstructorShareRate).mockResolvedValue({
      isSuccess: true,
      value: { ...profile, instructorShareRate: 60 },
    });
    renderPage();
    await user.type(await screen.findByLabelText(/Tỷ lệ chia riêng/), '60');

    // Act
    await user.click(screen.getByRole('button', { name: 'Lưu Tỷ lệ chia riêng' }));

    // Assert
    expect(await screen.findByText('Đang dùng Tỷ lệ chia riêng 60%.')).toBeInTheDocument();
    expect(setInstructorShareRate).toHaveBeenCalledWith('p1', 60);
    expect(showSuccessToast).toHaveBeenCalledWith('Đã lưu');
  });

  it('shows the invalid message without calling the api when the rate is out of range', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValue({ isSuccess: true, value: profile });
    renderPage();
    await user.type(await screen.findByLabelText(/Tỷ lệ chia riêng/), '101');

    // Act
    await user.click(screen.getByRole('button', { name: 'Lưu Tỷ lệ chia riêng' }));

    // Assert
    expect(await screen.findByText('Nhập số nguyên từ 0 đến 100')).toBeInTheDocument();
    expect(setInstructorShareRate).not.toHaveBeenCalled();
  });

  it('shows the server message under the input when the rate is rejected', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValue({ isSuccess: true, value: profile });
    vi.mocked(setInstructorShareRate).mockResolvedValue({
      isSuccess: false,
      message: 'Phải là số nguyên từ 0 đến 100',
    });
    renderPage();
    await user.type(await screen.findByLabelText(/Tỷ lệ chia riêng/), '50');

    // Act
    await user.click(screen.getByRole('button', { name: 'Lưu Tỷ lệ chia riêng' }));

    // Assert
    expect(await screen.findByText('Phải là số nguyên từ 0 đến 100')).toBeInTheDocument();
  });

  it('shows the Tỷ lệ chia chung again when the own rate is cleared', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValue({
      isSuccess: true,
      value: { ...profile, instructorShareRate: 60 },
    });
    vi.mocked(clearInstructorShareRate).mockResolvedValue({ isSuccess: true, value: profile });
    renderPage();
    expect(await screen.findByText('Đang dùng Tỷ lệ chia riêng 60%.')).toBeInTheDocument();

    // Act
    await user.click(screen.getByRole('button', { name: 'Xóa Tỷ lệ chia riêng' }));

    // Assert
    expect(await screen.findByText('Đang dùng Tỷ lệ chia chung 70%.')).toBeInTheDocument();
    expect(clearInstructorShareRate).toHaveBeenCalledWith('p1');
    expect(showSuccessToast).toHaveBeenCalledWith('Đã xóa Tỷ lệ chia riêng');
  });

  it('shows error toast and keeps the own rate when clearing fails', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getInstructorProfile).mockResolvedValue({
      isSuccess: true,
      value: { ...profile, instructorShareRate: 60 },
    });
    vi.mocked(clearInstructorShareRate).mockResolvedValue({
      isSuccess: false,
      message: 'Có sự cố khi lưu Tỷ lệ chia. Bạn thử lại sau ít phút.',
    });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Xóa Tỷ lệ chia riêng' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith(
        'Có sự cố khi lưu Tỷ lệ chia. Bạn thử lại sau ít phút.',
      );
    });
    expect(screen.getByText('Đang dùng Tỷ lệ chia riêng 60%.')).toBeInTheDocument();
  });
});
