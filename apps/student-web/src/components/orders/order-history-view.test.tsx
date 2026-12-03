import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { OrderHistoryData } from '../../lib/order/fetch-order-history';
import { OrderHistoryView } from './order-history-view';

const pushMock = vi.hoisted(() => vi.fn());
vi.mock('next/navigation', () => ({ useRouter: () => ({ push: pushMock }) }));

function order(overrides: Record<string, unknown> = {}) {
  return {
    orderId: 'd1',
    orderCode: 'DH0001',
    status: 'Paid',
    items: [
      { courseId: 'k1', courseTitle: 'Lập trình React', price: 1200000, finalPrice: 1000000 },
    ],
    couponCode: null,
    listTotal: 1200000,
    discountAmount: 200000,
    finalPrice: 1000000,
    createdAt: '2026-12-01T10:00:00Z',
    expiresAt: '2026-12-01T10:15:00Z',
    ...overrides,
  };
}

function data(orders: unknown[], totalCount = orders.length, pageNumber = 1): OrderHistoryData {
  return { orders: orders as OrderHistoryData['orders'], totalCount, pageNumber };
}

describe('OrderHistoryView', () => {
  it('shows Mã đơn, course title, Giá cuối, status and date in the table', () => {
    // Arrange / Act
    render(<OrderHistoryView data={data([order()])} />);

    // Assert
    const table = screen.getByRole('table', { hidden: true });
    expect(table).toHaveTextContent('DH0001');
    expect(table).toHaveTextContent('Lập trình React');
    expect(table).toHaveTextContent('1.000.000');
    expect(table).toHaveTextContent('Đã thanh toán');
    expect(table).toHaveTextContent('01/12/2026 17:00');
  });

  it('renders the same orders as stacked cards for narrow screens', () => {
    // Arrange / Act
    render(<OrderHistoryView data={data([order({ status: 'Expired' })])} />);

    // Assert
    const cards = screen
      .getAllByRole('listitem')
      .filter((item) => item.textContent.includes('DH0001'));
    expect(cards.length).toBeGreaterThan(0);
    expect(screen.getAllByText('Hết hạn').length).toBeGreaterThan(0);
  });

  it('links a New order back to its payment screen only', () => {
    // Arrange / Act
    render(
      <OrderHistoryView
        data={data([order({ orderId: 'moi', status: 'New' }), order({ orderId: 'xong' })])}
      />,
    );

    // Assert
    const links = screen.getAllByRole('link', { name: 'Thanh toán', hidden: true });
    expect(links.map((link) => link.getAttribute('href'))).toEqual([
      '/checkout/moi',
      '/checkout/moi',
    ]);
  });

  it('shows pagination links when there is more than one page', () => {
    // Arrange / Act
    render(<OrderHistoryView data={data([order()], 45, 2)} />);

    // Assert
    expect(screen.getByRole('link', { name: 'Trang trước' })).toHaveAttribute(
      'href',
      '/orders?page=1',
    );
    expect(screen.getByRole('link', { name: 'Trang sau' })).toHaveAttribute(
      'href',
      '/orders?page=3',
    );
    expect(screen.getByText('Trang 2 / 3')).toBeInTheDocument();
  });

  it('shows the empty state when the student has no order', async () => {
    // Arrange
    render(<OrderHistoryView data={data([])} />);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Xem khóa học' }));

    // Assert
    expect(screen.getByText('Bạn chưa có đơn nào')).toBeInTheDocument();
    expect(pushMock).toHaveBeenCalledWith('/courses');
  });
});
