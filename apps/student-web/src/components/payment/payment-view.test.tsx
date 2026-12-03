import type { OrderDto, OrderPaymentDto } from '@tedu-market/api-client';
import { act, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { areCoursesEnrolled, getOrderStatus } from '../../lib/order/order-actions';
import {
  ENROLLMENT_MAX_POLLS,
  POLL_FAILED_MESSAGE,
  POLL_INTERVAL_MS,
  PaymentView,
} from './payment-view';

vi.mock('../../lib/order/order-actions', () => ({
  getOrderStatus: vi.fn(),
  areCoursesEnrolled: vi.fn(),
}));

const NOW = new Date('2026-12-03T10:00:00Z');
const ORDER: OrderDto = {
  orderId: 'don-1',
  orderCode: 'ABCD2345XY',
  status: 'New',
  items: [{ courseId: 'k1', price: 100000, finalPrice: 100000 }],
  couponCode: null,
  listTotal: 100000,
  discountAmount: 0,
  finalPrice: 100000,
  createdAt: '2026-12-03T10:00:00Z',
  expiresAt: '2026-12-03T10:15:00Z',
};
const PAYMENT: OrderPaymentDto = {
  orderId: 'don-1',
  orderCode: 'ABCD2345XY',
  amount: 100000,
  transferContent: 'ABCD2345XY',
  qrPayload: '000201',
  bankBin: '970436',
  accountNumber: '0011223344',
  accountName: 'TEDU MARKET',
  expiresAt: '2026-12-03T10:15:00Z',
};

async function tick(ms: number) {
  await act(async () => {
    await vi.advanceTimersByTimeAsync(ms);
  });
}

describe('PaymentView', () => {
  beforeEach(() => {
    vi.useFakeTimers({ now: NOW, toFake: ['setInterval', 'clearInterval', 'Date'] });
    vi.mocked(getOrderStatus).mockReset();
    vi.mocked(areCoursesEnrolled).mockReset();
    vi.mocked(getOrderStatus).mockResolvedValue({ isSuccess: true, status: 'New' });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('shows the QR image, amount, transfer content, Mã đơn and the 15 minute countdown', () => {
    // Arrange / Act
    render(<PaymentView order={ORDER} payment={PAYMENT} />);

    // Assert
    const qr = screen.getByRole('img', {
      name: /Mã QR thanh toán Đơn ABCD2345XY, số tiền .*100\.000/,
    });
    expect(qr.getAttribute('src')).toContain('vietqr.co/api/generate/vcb/0011223344/');
    expect(screen.getAllByText('ABCD2345XY').length).toBeGreaterThan(1);
    expect(screen.getByTestId('countdown')).toHaveTextContent('15:00');
  });

  it('copies the transfer content when "Sao chép" is clicked', async () => {
    // Arrange
    const writeText = vi.fn(() => Promise.resolve());
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
    render(<PaymentView order={ORDER} payment={PAYMENT} />);

    // Act
    await act(async () => {
      screen.getByRole('button', { name: 'Sao chép Nội dung chuyển khoản' }).click();
      await Promise.resolve();
    });

    // Assert
    expect(writeText).toHaveBeenCalledWith('ABCD2345XY');
    expect(screen.getByText('Đã sao chép')).toBeInTheDocument();
  });

  it('counts down every second and announces only at 5 minutes and 1 minute', async () => {
    // Arrange
    render(<PaymentView order={ORDER} payment={PAYMENT} />);

    // Act
    await tick(10 * 60 * 1000);

    // Assert
    expect(screen.getByTestId('countdown')).toHaveTextContent('05:00');
    expect(screen.getByText('Đơn còn dưới 5 phút để thanh toán')).toBeInTheDocument();
  });

  it('shows Thanh toán thành công and a disabled button until the Enrollment exists when polling returns Paid', async () => {
    // Arrange
    vi.mocked(getOrderStatus).mockResolvedValue({ isSuccess: true, status: 'Paid' });
    vi.mocked(areCoursesEnrolled).mockResolvedValue(false);
    render(<PaymentView order={ORDER} payment={PAYMENT} />);

    // Act
    await tick(POLL_INTERVAL_MS);

    // Assert
    expect(screen.getByRole('heading', { name: 'Thanh toán thành công' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Đang mở khóa học…' })).toBeDisabled();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('shows the Vào học link to the Trang học of the single course once the Enrollment exists', async () => {
    // Arrange
    vi.mocked(getOrderStatus).mockResolvedValue({ isSuccess: true, status: 'Paid' });
    vi.mocked(areCoursesEnrolled).mockResolvedValue(true);
    render(<PaymentView order={ORDER} payment={PAYMENT} />);

    await tick(POLL_INTERVAL_MS);

    // Act
    await tick(POLL_INTERVAL_MS);

    // Assert
    expect(screen.getByRole('link', { name: 'Vào học' })).toHaveAttribute('href', '/learn/k1');
  });

  it('shows the Vào học link to Khóa học của tôi when the order has several courses', async () => {
    // Arrange
    vi.mocked(getOrderStatus).mockResolvedValue({ isSuccess: true, status: 'Paid' });
    vi.mocked(areCoursesEnrolled).mockResolvedValue(true);
    const items = [
      { courseId: 'k1', price: 100000, finalPrice: 100000 },
      { courseId: 'k2', price: 100000, finalPrice: 100000 },
    ];
    render(<PaymentView order={{ ...ORDER, items }} payment={PAYMENT} />);
    await tick(POLL_INTERVAL_MS);

    // Act
    await tick(POLL_INTERVAL_MS);

    // Assert
    expect(screen.getByRole('link', { name: 'Vào học' })).toHaveAttribute('href', '/my-courses');
  });

  it('opens Vào học after about 30 seconds even if the Enrollment is still missing', async () => {
    // Arrange
    render(<PaymentView order={{ ...ORDER, status: 'Paid' }} payment={null} />);
    vi.mocked(areCoursesEnrolled).mockResolvedValue(false);

    // Act
    await tick(POLL_INTERVAL_MS * ENROLLMENT_MAX_POLLS);

    // Assert
    expect(screen.getByRole('link', { name: 'Vào học' })).toBeInTheDocument();
  });

  it('shows Hết hạn with the Đang chờ hint and a link back to the cart when the order is Expired', () => {
    // Arrange / Act
    render(<PaymentView order={{ ...ORDER, status: 'Expired' }} payment={null} />);

    // Assert
    expect(screen.getByRole('heading', { name: 'Đơn đã Hết hạn' })).toBeInTheDocument();
    expect(screen.getByText(/đơn sẽ chuyển sang Đang chờ để Admin xem xét/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Quay lại Giỏ hàng' })).toHaveAttribute(
      'href',
      '/cart',
    );
  });

  it('switches to Hết hạn when the countdown reaches zero', async () => {
    // Arrange
    render(<PaymentView order={ORDER} payment={PAYMENT} />);

    // Act
    await tick(15 * 60 * 1000);

    // Assert
    expect(screen.getByRole('heading', { name: 'Đơn đã Hết hạn' })).toBeInTheDocument();
  });

  it('shows the Đang chờ message when polling returns OnHold', async () => {
    // Arrange
    vi.mocked(getOrderStatus).mockResolvedValue({ isSuccess: true, status: 'OnHold' });
    render(<PaymentView order={ORDER} payment={PAYMENT} />);

    // Act
    await tick(POLL_INTERVAL_MS);

    // Assert
    expect(
      screen.getByText(
        'Chúng tôi đã nhận chuyển khoản nhưng cần Admin kiểm tra số tiền. Bạn không cần làm gì thêm.',
      ),
    ).toBeInTheDocument();
  });

  it('keeps the QR and shows a small strip when polling fails', async () => {
    // Arrange
    vi.mocked(getOrderStatus).mockResolvedValue({ isSuccess: false });
    render(<PaymentView order={ORDER} payment={PAYMENT} />);

    // Act
    await tick(POLL_INTERVAL_MS);

    // Assert
    expect(screen.getByText(POLL_FAILED_MESSAGE)).toBeInTheDocument();
    expect(screen.getByRole('img')).toBeInTheDocument();
  });

  it('clears the strip when polling recovers', async () => {
    // Arrange
    vi.mocked(getOrderStatus)
      .mockResolvedValueOnce({ isSuccess: false })
      .mockResolvedValue({ isSuccess: true, status: 'New' });
    render(<PaymentView order={ORDER} payment={PAYMENT} />);
    await tick(POLL_INTERVAL_MS);

    // Act
    await tick(POLL_INTERVAL_MS);

    // Assert
    expect(screen.queryByText(POLL_FAILED_MESSAGE)).not.toBeInTheDocument();
  });

  it('shows the cancelled message when the order is Cancelled', () => {
    // Arrange / Act
    render(<PaymentView order={{ ...ORDER, status: 'Cancelled' }} payment={null} />);

    // Assert
    expect(screen.getByRole('heading', { name: 'Đơn đã bị hủy' })).toBeInTheDocument();
  });
});
