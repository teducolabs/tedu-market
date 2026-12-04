import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  getRevenueDashboard,
  type InstructorRevenue,
  type RevenueDashboard,
} from '../lib/revenue-shares/revenue-api';
import type { AdminAppRole } from '../lib/sidebar-items';
import { RevenuePage } from './revenue-page';

vi.mock('../lib/revenue-shares/revenue-api', () => ({ getRevenueDashboard: vi.fn() }));

const row = (id: string, name: string | null, revenue: number): InstructorRevenue => ({
  instructorProfileId: id,
  instructorDisplayName: name,
  revenue,
  orderCount: 1,
  shareAmount: revenue * 0.7,
  balance: 50000,
});
const dashboardOf = (items: InstructorRevenue[]): RevenueDashboard => ({
  items,
  totalRevenue: items.reduce((sum, item) => sum + item.revenue, 0),
});
const succeed = (value: RevenueDashboard) => ({ isSuccess: true as const, value });

const renderPage = (role: AdminAppRole = 'Admin') =>
  render(
    <MemoryRouter initialEntries={['/revenue']}>
      <Routes>
        <Route element={<Outlet context={{ role }} />}>
          <Route path="/revenue" element={<RevenuePage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );

describe('RevenuePage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('shows a row per instructor and a total row for Admin', async () => {
    // Arrange
    vi.mocked(getRevenueDashboard).mockResolvedValue(
      succeed(dashboardOf([row('p1', 'Lan Nguyễn', 100000), row('p2', null, 40000)])),
    );

    // Act
    renderPage('Admin');

    // Assert
    const lan = (await screen.findByRole('cell', { name: 'Lan Nguyễn' })).closest('tr');
    expect(within(lan as HTMLElement).getByText('100.000 ₫')).toBeInTheDocument();
    expect(within(lan as HTMLElement).getByText('70.000 ₫')).toBeInTheDocument();
    expect(screen.getByRole('cell', { name: 'Chưa đặt tên' })).toBeInTheDocument();
    const total = screen.getByRole('cell', { name: 'Tổng' }).closest('tr');
    expect(within(total as HTMLElement).getByText('140.000 ₫')).toBeInTheDocument();
    expect(getRevenueDashboard).toHaveBeenCalledWith('', '');
  });

  it('shows only the own row without a total row for Instructor', async () => {
    // Arrange
    vi.mocked(getRevenueDashboard).mockResolvedValue(
      succeed(dashboardOf([row('p1', 'Lan Nguyễn', 100000)])),
    );

    // Act
    renderPage('Instructor');

    // Assert
    expect(await screen.findByRole('cell', { name: 'Lan Nguyễn' })).toBeInTheDocument();
    expect(screen.getByRole('columnheader', { name: 'Khoản chia' })).toBeInTheDocument();
    expect(screen.getByRole('columnheader', { name: 'Số dư' })).toBeInTheDocument();
    expect(screen.queryByRole('cell', { name: 'Tổng' })).not.toBeInTheDocument();
  });

  it('reloads with the chosen range and clears it with Xóa bộ lọc', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getRevenueDashboard).mockResolvedValue(
      succeed(dashboardOf([row('p1', 'Lan', 1000)])),
    );
    renderPage();
    await screen.findByRole('cell', { name: 'Lan' });

    // Act
    await user.type(screen.getByLabelText('Từ ngày'), '2026-12-01');
    await user.type(screen.getByLabelText('Đến ngày'), '2026-12-07');

    // Assert
    expect(getRevenueDashboard).toHaveBeenLastCalledWith('2026-12-01', '2026-12-07');
    await user.click(screen.getByRole('button', { name: 'Xóa bộ lọc' }));
    expect(getRevenueDashboard).toHaveBeenLastCalledWith('', '');
  });

  it('shows the range error and does not call the API when the end is before the start', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getRevenueDashboard).mockResolvedValue(succeed(dashboardOf([])));
    renderPage();
    await screen.findByText('Chưa có Doanh thu nào');
    vi.mocked(getRevenueDashboard).mockClear();

    // Act
    await user.type(screen.getByLabelText('Đến ngày'), '2026-12-01');
    await user.type(screen.getByLabelText('Từ ngày'), '2026-12-07');

    // Assert
    expect(screen.getByText('Đến ngày phải cùng hoặc sau Từ ngày')).toBeInTheDocument();
    expect(getRevenueDashboard).not.toHaveBeenCalledWith('2026-12-07', '2026-12-01');
  });

  it('shows the empty state when there are no rows', async () => {
    // Arrange
    vi.mocked(getRevenueDashboard).mockResolvedValue(succeed(dashboardOf([])));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Chưa có Doanh thu nào')).toBeInTheDocument();
  });

  it('shows the error banner and retries', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(getRevenueDashboard).mockResolvedValueOnce({ isSuccess: false });
    renderPage();
    expect(
      await screen.findByText('Có sự cố khi tải dữ liệu. Bạn thử lại sau ít phút.'),
    ).toBeInTheDocument();
    vi.mocked(getRevenueDashboard).mockResolvedValue(
      succeed(dashboardOf([row('p1', 'Lan', 1000)])),
    );

    // Act
    await user.click(screen.getByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByRole('cell', { name: 'Lan' })).toBeInTheDocument();
  });
});
