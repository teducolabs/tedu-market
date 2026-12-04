import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  createPayout,
  listInstructorBalances,
  listPayouts,
  type InstructorBalance,
  type Payout,
  type PayoutPage,
} from '../lib/revenue-shares/payout-api';
import type { AdminAppRole } from '../lib/sidebar-items';
import { PayoutsPage } from './payouts-page';

vi.mock('../lib/revenue-shares/payout-api', () => ({
  listInstructorBalances: vi.fn(),
  listPayouts: vi.fn(),
  createPayout: vi.fn(),
}));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: vi.fn(),
  showErrorToast: vi.fn(),
}));

const lan: InstructorBalance = {
  instructorProfileId: 'p1',
  instructorDisplayName: 'Lan Nguyễn',
  balance: 1200000,
};
const payout = (id: string, amount: number): Payout => ({
  payoutId: id,
  instructorDisplayName: 'Lan Nguyễn',
  amount,
  createdAt: '2026-12-04T01:00:00Z',
});
const pageOf = (items: Payout[]): PayoutPage => ({
  items,
  pageNumber: 1,
  pageSize: 20,
  totalCount: items.length,
});
const succeed = <T,>(value: T) => ({ isSuccess: true as const, value });

const renderPage = (role: AdminAppRole = 'Admin') =>
  render(
    <MemoryRouter initialEntries={['/payouts']}>
      <Routes>
        <Route element={<Outlet context={{ role }} />}>
          <Route path="/payouts" element={<PayoutsPage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );

const loadWith = (balances: InstructorBalance[], payouts: Payout[]) => {
  vi.mocked(listInstructorBalances).mockResolvedValue(succeed(balances));
  vi.mocked(listPayouts).mockResolvedValue(succeed(pageOf(payouts)));
};

describe('PayoutsPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('shows no permission and loads nothing for Instructor', () => {
    // Act
    renderPage('Instructor');

    // Assert
    expect(screen.getByText('Bạn không có quyền vào mục này.')).toBeInTheDocument();
    expect(listInstructorBalances).not.toHaveBeenCalled();
  });

  it('lists the instructor with the balance and the accounting note', async () => {
    // Arrange
    loadWith([lan], []);

    // Act
    renderPage();

    // Assert
    expect(
      await screen.findByRole('option', { name: 'Lan Nguyễn — Số dư 1.200.000 ₫' }),
    ).toBeInTheDocument();
    expect(screen.getByText('Kế toán chuyển khoản ngoài hệ thống')).toBeInTheDocument();
    expect(screen.getByText('Chưa có Phiếu chi nào')).toBeInTheDocument();
  });

  it('lists existing payouts', async () => {
    // Arrange
    loadWith([lan], [payout('o1', 50000)]);

    // Act
    renderPage();

    // Assert
    const table = await screen.findByRole('table');
    expect(within(table).getByText('50.000 ₫')).toBeInTheDocument();
    expect(within(table).getByText('Lan Nguyễn')).toBeInTheDocument();
  });

  it('shows the error banner and reloads when Thử lại is clicked', async () => {
    // Arrange
    vi.mocked(listInstructorBalances)
      .mockResolvedValueOnce({ isSuccess: false })
      .mockResolvedValueOnce(succeed([lan]));
    vi.mocked(listPayouts).mockResolvedValue(succeed(pageOf([])));
    renderPage();
    expect(await screen.findByText(/Có sự cố khi tải dữ liệu/)).toBeInTheDocument();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByText('Chưa có Phiếu chi nào')).toBeInTheDocument();
  });

  it('shows the error under the amount and blocks submit when the amount exceeds the balance', async () => {
    // Arrange
    loadWith([lan], []);
    renderPage();
    await userEvent.selectOptions(await screen.findByLabelText(/Instructor/), 'p1');

    // Act
    await userEvent.type(screen.getByLabelText(/Số tiền/), '1200001');
    await userEvent.click(screen.getByRole('button', { name: 'Tạo phiếu chi' }));

    // Assert
    expect(screen.getByText('Số tiền vượt Số dư (1.200.000 ₫)')).toBeInTheDocument();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(createPayout).not.toHaveBeenCalled();
  });

  it('asks for the instructor and the amount when submitting an empty form', async () => {
    // Arrange
    loadWith([lan], []);
    renderPage();
    await screen.findByLabelText(/Instructor/);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Tạo phiếu chi' }));

    // Assert
    expect(screen.getByText('Bạn cần chọn Instructor')).toBeInTheDocument();
    expect(screen.getByText('Bạn cần nhập số tiền lớn hơn 0')).toBeInTheDocument();
    expect(createPayout).not.toHaveBeenCalled();
  });

  it('accepts only digits and groups thousands in the amount box', async () => {
    // Arrange
    loadWith([lan], []);
    renderPage();
    await screen.findByLabelText(/Instructor/);

    // Act
    await userEvent.type(screen.getByLabelText(/Số tiền/), 'a12b3456');

    // Assert
    expect(screen.getByLabelText(/Số tiền/)).toHaveValue('123.456');
  });

  it('confirms in a modal, creates the payout and updates the balance in place', async () => {
    // Arrange
    loadWith([lan], []);
    vi.mocked(createPayout).mockResolvedValue({ isSuccess: true, balance: 700000 });
    renderPage();
    await userEvent.selectOptions(await screen.findByLabelText(/Instructor/), 'p1');
    await userEvent.type(screen.getByLabelText(/Số tiền/), '500000');
    await userEvent.click(screen.getByRole('button', { name: 'Tạo phiếu chi' }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByText('Tạo Phiếu chi này?')).toBeInTheDocument();
    expect(createPayout).not.toHaveBeenCalled();
    vi.mocked(listPayouts).mockResolvedValue(succeed(pageOf([payout('o1', 500000)])));
    vi.mocked(listInstructorBalances).mockResolvedValue(succeed([{ ...lan, balance: 700000 }]));

    // Act
    await userEvent.click(within(dialog).getByRole('button', { name: 'Tạo phiếu chi' }));

    // Assert
    expect(createPayout).toHaveBeenCalledWith('p1', 500000);
    expect(showSuccessToast).toHaveBeenCalledWith('Đã tạo Phiếu chi');
    expect(
      await screen.findByRole('option', { name: 'Lan Nguyễn — Số dư 700.000 ₫' }),
    ).toBeInTheDocument();
    expect(await screen.findByRole('table')).toBeInTheDocument();
    expect(screen.getByLabelText(/Số tiền/)).toHaveValue('');
  });

  it('does not create anything when Quay lại is clicked in the modal', async () => {
    // Arrange
    loadWith([lan], []);
    renderPage();
    await userEvent.selectOptions(await screen.findByLabelText(/Instructor/), 'p1');
    await userEvent.type(screen.getByLabelText(/Số tiền/), '500000');
    await userEvent.click(screen.getByRole('button', { name: 'Tạo phiếu chi' }));

    // Act
    await userEvent.click(await screen.findByRole('button', { name: 'Quay lại' }));

    // Assert
    expect(createPayout).not.toHaveBeenCalled();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('shows an error toast and refreshes the balances when the server says the amount exceeds the balance', async () => {
    // Arrange
    loadWith([lan], []);
    vi.mocked(createPayout).mockResolvedValue({ isSuccess: false, failure: 'ExceedsBalance' });
    renderPage();
    await userEvent.selectOptions(await screen.findByLabelText(/Instructor/), 'p1');
    await userEvent.type(screen.getByLabelText(/Số tiền/), '500000');
    await userEvent.click(screen.getByRole('button', { name: 'Tạo phiếu chi' }));
    vi.mocked(listInstructorBalances).mockResolvedValue(succeed([{ ...lan, balance: 100000 }]));

    // Act
    await userEvent.click(
      within(await screen.findByRole('dialog')).getByRole('button', { name: 'Tạo phiếu chi' }),
    );

    // Assert
    expect(showErrorToast).toHaveBeenCalledWith(expect.stringContaining('Số tiền vượt Số dư'));
    expect(await screen.findByText('Số tiền vượt Số dư (100.000 ₫)')).toBeInTheDocument();
    expect(showSuccessToast).not.toHaveBeenCalled();
  });

  it('shows a generic error toast when creating fails for another reason', async () => {
    // Arrange
    loadWith([lan], []);
    vi.mocked(createPayout).mockResolvedValue({ isSuccess: false, failure: 'Other' });
    renderPage();
    await userEvent.selectOptions(await screen.findByLabelText(/Instructor/), 'p1');
    await userEvent.type(screen.getByLabelText(/Số tiền/), '500000');
    await userEvent.click(screen.getByRole('button', { name: 'Tạo phiếu chi' }));

    // Act
    await userEvent.click(
      within(await screen.findByRole('dialog')).getByRole('button', { name: 'Tạo phiếu chi' }),
    );

    // Assert
    expect(showErrorToast).toHaveBeenCalledWith(
      expect.stringContaining('Có sự cố khi tạo Phiếu chi'),
    );
  });
});
