import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  approveRevenueShare,
  listPendingShares,
  type PendingShare,
  type PendingSharePage,
} from '../lib/revenue-shares/revenue-share-api';
import type { AdminAppRole } from '../lib/sidebar-items';
import { PendingSharesPage } from './pending-shares-page';

vi.mock('../lib/revenue-shares/revenue-share-api', () => ({
  listPendingShares: vi.fn(),
  approveRevenueShare: vi.fn(),
}));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: vi.fn(),
  showErrorToast: vi.fn(),
}));

const share = (id: string, orderCode: string): PendingShare => ({
  revenueShareId: id,
  orderCode,
  courseTitle: 'React cơ bản',
  instructorDisplayName: 'Lan',
  amount: 70000,
  shareRate: 70,
  createdAt: '2026-12-04T01:00:00Z',
});
const pageOf = (
  items: PendingShare[],
  overrides: Partial<PendingSharePage> = {},
): PendingSharePage => ({
  items,
  pageNumber: 1,
  pageSize: 20,
  totalCount: items.length,
  ...overrides,
});
const succeed = (page: PendingSharePage) => ({ isSuccess: true as const, value: page });

const renderPage = (role: AdminAppRole = 'Admin') =>
  render(
    <MemoryRouter initialEntries={['/pending-shares']}>
      <Routes>
        <Route element={<Outlet context={{ role }} />}>
          <Route path="/pending-shares" element={<PendingSharesPage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );

describe('PendingSharesPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('shows the heading and no table while the list is loading', () => {
    // Arrange
    vi.mocked(listPendingShares).mockReturnValue(new Promise(() => undefined));

    // Act
    renderPage();

    // Assert
    expect(screen.getByRole('heading', { name: 'Khoản chia chờ duyệt' })).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('lists each pending share with instructor, course, order code, amount and rate', async () => {
    // Arrange
    vi.mocked(listPendingShares).mockResolvedValue(succeed(pageOf([share('s1', 'TM123')])));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('TM123')).toBeInTheDocument();
    expect(screen.getByText('Lan')).toBeInTheDocument();
    expect(screen.getByText('React cơ bản')).toBeInTheDocument();
    expect(screen.getByText('70.000 ₫')).toBeInTheDocument();
    expect(screen.getByText('70%')).toBeInTheDocument();
  });

  it('shows the empty message when there is no pending share', async () => {
    // Arrange
    vi.mocked(listPendingShares).mockResolvedValue(succeed(pageOf([])));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Không có Khoản chia chờ duyệt')).toBeInTheDocument();
  });

  it('shows the error banner and reloads when Thử lại is clicked', async () => {
    // Arrange
    vi.mocked(listPendingShares)
      .mockResolvedValueOnce({ isSuccess: false })
      .mockResolvedValueOnce(succeed(pageOf([share('s1', 'TM123')])));
    renderPage();
    expect(await screen.findByText(/Có sự cố khi tải danh sách/)).toBeInTheDocument();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByText('TM123')).toBeInTheDocument();
    expect(listPendingShares).toHaveBeenCalledTimes(2);
  });

  it('approves the share, shows the toast and removes the row when Duyệt is clicked', async () => {
    // Arrange
    vi.mocked(listPendingShares)
      .mockResolvedValueOnce(succeed(pageOf([share('s1', 'TM123')])))
      .mockResolvedValueOnce(succeed(pageOf([])));
    vi.mocked(approveRevenueShare).mockResolvedValue({ isSuccess: true, balance: 70000 });
    renderPage();
    await screen.findByText('TM123');

    // Act
    await userEvent.click(screen.getByRole('button', { name: /Duyệt Khoản chia TM123/ }));

    // Assert
    expect(approveRevenueShare).toHaveBeenCalledWith('s1');
    expect(showSuccessToast).toHaveBeenCalledWith('Đã duyệt Khoản chia');
    expect(await screen.findByText('Không có Khoản chia chờ duyệt')).toBeInTheDocument();
    expect(screen.queryByText('TM123')).not.toBeInTheDocument();
  });

  it('shows an error toast and refreshes the list when the share was already approved', async () => {
    // Arrange
    vi.mocked(listPendingShares)
      .mockResolvedValueOnce(succeed(pageOf([share('s1', 'TM123')])))
      .mockResolvedValueOnce(succeed(pageOf([])));
    vi.mocked(approveRevenueShare).mockResolvedValue({
      isSuccess: false,
      failure: 'AlreadyApproved',
    });
    renderPage();
    await screen.findByText('TM123');

    // Act
    await userEvent.click(screen.getByRole('button', { name: /Duyệt Khoản chia TM123/ }));

    // Assert
    expect(showErrorToast).toHaveBeenCalledWith(
      'Khoản chia này đã được duyệt. Danh sách đã được làm mới.',
    );
    expect(showSuccessToast).not.toHaveBeenCalled();
    expect(await screen.findByText('Không có Khoản chia chờ duyệt')).toBeInTheDocument();
  });

  it('keeps the row and shows an error toast when approving fails for another reason', async () => {
    // Arrange
    vi.mocked(listPendingShares).mockResolvedValue(succeed(pageOf([share('s1', 'TM123')])));
    vi.mocked(approveRevenueShare).mockResolvedValue({ isSuccess: false, failure: 'Other' });
    renderPage();
    await screen.findByText('TM123');

    // Act
    await userEvent.click(screen.getByRole('button', { name: /Duyệt Khoản chia TM123/ }));

    // Assert
    expect(showErrorToast).toHaveBeenCalledWith(
      'Có sự cố khi duyệt Khoản chia. Bạn thử lại sau ít phút.',
    );
    expect(listPendingShares).toHaveBeenCalledTimes(1);
    expect(screen.getByText('TM123')).toBeInTheDocument();
  });

  it('requests the next page when Trang sau is clicked', async () => {
    // Arrange
    vi.mocked(listPendingShares)
      .mockResolvedValueOnce(succeed(pageOf([share('s1', 'TM001')], { totalCount: 21 })))
      .mockResolvedValueOnce(
        succeed(pageOf([share('s2', 'TM002')], { pageNumber: 2, totalCount: 21 })),
      );
    renderPage();
    await screen.findByText('TM001');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Trang sau' }));

    // Assert
    await waitFor(() => {
      expect(listPendingShares).toHaveBeenLastCalledWith(2);
    });
    expect(await screen.findByText('TM002')).toBeInTheDocument();
  });

  it('shows no permission and does not load the list for Instructor', () => {
    // Arrange / Act
    renderPage('Instructor');

    // Assert
    expect(screen.getByText('Bạn không có quyền vào mục này.')).toBeInTheDocument();
    expect(listPendingShares).not.toHaveBeenCalled();
  });
});
