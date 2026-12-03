import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { listManagedOrders, resolveOrder, type ManagedOrder } from '../lib/orders/order-api';
import type { AdminAppRole } from '../lib/sidebar-items';
import { OrdersPage } from './orders-page';

vi.mock('../lib/orders/order-api', () => ({
  listManagedOrders: vi.fn(),
  resolveOrder: vi.fn(),
}));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: vi.fn(),
  showErrorToast: vi.fn(),
}));

const onHold: ManagedOrder = {
  orderId: 'o1',
  orderCode: 'DH-1',
  status: 'OnHold',
  studentEmail: 'hv@example.com',
  transferContent: 'DH-1',
  items: [{ courseId: 'k1', courseTitle: 'React cơ bản', price: 500000, finalPrice: 400000 }],
  couponCode: 'SALE',
  listTotal: 500000,
  discountAmount: 100000,
  finalPrice: 400000,
  createdAt: '2026-12-01T01:00:00Z',
  expiresAt: '2026-12-01T01:15:00Z',
  amountDiscrepancies: [
    {
      expectedAmount: 400000,
      receivedAmount: 300000,
      amount: -100000,
      recordedAt: '2026-12-01T01:05:00Z',
    },
  ],
};
const paid: ManagedOrder = {
  ...onHold,
  orderId: 'o2',
  orderCode: 'DH-2',
  status: 'Paid',
  amountDiscrepancies: [],
};
const pageOf = (items: ManagedOrder[], totalCount = items.length) => ({
  isSuccess: true as const,
  value: { items, pageNumber: 1, pageSize: 20, totalCount },
});

const renderPage = (role: AdminAppRole = 'Admin') =>
  render(
    <MemoryRouter initialEntries={['/orders']}>
      <Routes>
        <Route element={<Outlet context={{ role }} />}>
          <Route path="/orders" element={<OrdersPage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );

describe('OrdersPage', () => {
  beforeEach(() => {
    vi.mocked(listManagedOrders).mockReset();
    vi.mocked(resolveOrder).mockReset();
    vi.mocked(showSuccessToast).mockReset();
    vi.mocked(showErrorToast).mockReset();
  });

  it('shows no permission for Instructor without calling the api', () => {
    // Arrange / Act
    renderPage('Instructor');

    // Assert
    expect(screen.getByText('Bạn không có quyền vào mục này.')).toBeInTheDocument();
    expect(listManagedOrders).not.toHaveBeenCalled();
  });

  it('shows the loading skeleton after the delay while orders are loading', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockReturnValue(new Promise(() => undefined));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Đang tải…')).toBeInTheDocument();
  });

  it('shows an error banner and retries loading', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValueOnce({ isSuccess: false });
    vi.mocked(listManagedOrders).mockResolvedValueOnce(pageOf([onHold]));
    const user = userEvent.setup();
    renderPage();

    // Act
    await user.click(await screen.findByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByText('DH-1')).toBeInTheDocument();
  });

  it('lists orders with status badge, student and final price', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([onHold, paid]));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('DH-1')).toBeInTheDocument();
    expect(screen.getAllByText('hv@example.com')).toHaveLength(2);
    expect(screen.getAllByText('400.000 ₫')).toHaveLength(2);
    expect(screen.getByRole('button', { name: 'Xem Đơn DH-2' })).toBeInTheDocument();
  });

  it('shows the empty state when there are no orders', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([]));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Chưa có đơn nào')).toBeInTheDocument();
  });

  it('filters by status and shows the no results state', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValueOnce(pageOf([onHold]));
    vi.mocked(listManagedOrders).mockResolvedValueOnce(pageOf([]));
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('DH-1');

    // Act
    await user.selectOptions(screen.getByLabelText('Trạng thái'), 'Expired');

    // Assert
    expect(await screen.findByText('Không có đơn ở trạng thái này')).toBeInTheDocument();
    expect(listManagedOrders).toHaveBeenLastCalledWith(1, 'Expired');
  });

  it('goes to the next page', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([onHold], 45));
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Trang 1/3');

    // Act
    await user.click(screen.getByRole('button', { name: 'Trang sau' }));

    // Assert
    await waitFor(() => {
      expect(listManagedOrders).toHaveBeenLastCalledWith(2, null);
    });
  });

  it('shows order detail with student, courses, transfer content and discrepancy', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([onHold]));
    const user = userEvent.setup();
    renderPage();

    // Act
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-1' }));

    // Assert
    const detail = screen.getByRole('region', { name: 'Chi tiết Đơn DH-1' });
    expect(within(detail).getByText('Nội dung chuyển khoản')).toBeInTheDocument();
    expect(within(detail).getByText('React cơ bản')).toBeInTheDocument();
    expect(within(detail).getByText(/Thiếu 100\.000 ₫/)).toBeInTheDocument();
  });

  it('shows the no discrepancy text for an order without discrepancy', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([paid]));
    const user = userEvent.setup();
    renderPage();

    // Act
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-2' }));

    // Assert
    expect(screen.getByText('Không có chênh lệch tiền.')).toBeInTheDocument();
  });

  it('shows Thừa for a positive discrepancy', async () => {
    // Arrange
    const over: ManagedOrder = {
      ...onHold,
      amountDiscrepancies: [
        {
          expectedAmount: 400000,
          receivedAmount: 450000,
          amount: 50000,
          recordedAt: '2026-12-01T01:05:00Z',
        },
      ],
    };
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([over]));
    const user = userEvent.setup();
    renderPage();

    // Act
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-1' }));

    // Assert
    expect(screen.getByText(/Thừa 50\.000 ₫/)).toBeInTheDocument();
  });

  it('disables the transition to the status the order already has', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([paid]));
    const user = userEvent.setup();
    renderPage();

    // Act
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-2' }));

    // Assert
    expect(screen.getByRole('button', { name: 'Chuyển sang Đã thanh toán' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Chuyển sang Đã hủy' })).toBeEnabled();
  });

  it('warns about creating Enrollment before moving to Đã thanh toán', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([onHold]));
    const user = userEvent.setup();
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-1' }));

    // Act
    await user.click(screen.getByRole('button', { name: 'Chuyển sang Đã thanh toán' }));

    // Assert
    const dialog = screen.getByRole('dialog');
    expect(within(dialog).getByText(/Enrollment cho các khóa trong Đơn/)).toBeInTheDocument();
    expect(within(dialog).getByText(/Khoản chia/)).toBeInTheDocument();
    expect(resolveOrder).not.toHaveBeenCalled();
  });

  it('warns about revoking Enrollment before moving to Đã hủy', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([onHold]));
    const user = userEvent.setup();
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-1' }));

    // Act
    await user.click(screen.getByRole('button', { name: 'Chuyển sang Đã hủy' }));

    // Assert
    expect(within(screen.getByRole('dialog')).getByText(/thu hồi/)).toBeInTheDocument();
    expect(resolveOrder).not.toHaveBeenCalled();
  });

  it('resolves the order, shows a success toast and reloads when confirmed', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValueOnce(pageOf([onHold]));
    vi.mocked(listManagedOrders).mockResolvedValueOnce(pageOf([{ ...onHold, status: 'Paid' }]));
    vi.mocked(resolveOrder).mockResolvedValue({ isSuccess: true });
    const user = userEvent.setup();
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-1' }));
    await user.click(screen.getByRole('button', { name: 'Chuyển sang Đã thanh toán' }));

    // Act
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: 'Chuyển sang Đã thanh toán' }),
    );

    // Assert
    await waitFor(() => {
      expect(showSuccessToast).toHaveBeenCalledWith('Đơn đã chuyển sang Đã thanh toán');
    });
    expect(resolveOrder).toHaveBeenCalledWith('o1', 'Paid');
    expect(listManagedOrders).toHaveBeenCalledTimes(2);
    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Chuyển sang Đã thanh toán' })).toBeDisabled();
    });
  });

  it('shows the changed toast and reloads when the order was updated by someone else', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([onHold]));
    vi.mocked(resolveOrder).mockResolvedValue({ isSuccess: false, failure: 'Changed' });
    const user = userEvent.setup();
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-1' }));
    await user.click(screen.getByRole('button', { name: 'Chuyển sang Đã hủy' }));

    // Act
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: 'Chuyển sang Đã hủy' }),
    );

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith('Đơn vừa được cập nhật, vui lòng xem lại');
    });
    expect(listManagedOrders).toHaveBeenCalledTimes(2);
  });

  it('shows a generic error toast without reloading when resolving fails', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([onHold]));
    vi.mocked(resolveOrder).mockResolvedValue({ isSuccess: false, failure: 'Other' });
    const user = userEvent.setup();
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-1' }));
    await user.click(screen.getByRole('button', { name: 'Chuyển sang Đã hủy' }));

    // Act
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: 'Chuyển sang Đã hủy' }),
    );

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith(
        'Không thể chuyển trạng thái Đơn. Bạn thử lại sau ít phút.',
      );
    });
    expect(listManagedOrders).toHaveBeenCalledTimes(1);
  });

  it('closes the detail panel', async () => {
    // Arrange
    vi.mocked(listManagedOrders).mockResolvedValue(pageOf([onHold]));
    const user = userEvent.setup();
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Xem Đơn DH-1' }));

    // Act
    await user.click(screen.getByRole('button', { name: 'Đóng' }));

    // Assert
    expect(screen.queryByRole('region', { name: 'Chi tiết Đơn DH-1' })).not.toBeInTheDocument();
  });
});
