import type { CartDto } from '@tedu-market/api-client';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  applyCartCoupon,
  removeCartCoupon,
  removeCourseFromCart,
} from '../../lib/cart/cart-actions';
import { checkoutCart } from '../../lib/order/order-actions';
import { CartView, COUPON_REQUIRED_MESSAGE } from './cart-view';

const pushMock = vi.fn();
const showErrorToastMock = vi.fn();

vi.mock('next/navigation', () => ({ useRouter: () => ({ push: pushMock }) }));
vi.mock('../../lib/order/order-actions', () => ({ checkoutCart: vi.fn() }));
vi.mock('../../lib/cart/cart-actions', () => ({
  applyCartCoupon: vi.fn(),
  removeCartCoupon: vi.fn(),
  removeCourseFromCart: vi.fn(),
}));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showErrorToast: (message: string) => {
    showErrorToastMock(message);
  },
}));

const ITEMS = [
  {
    courseId: 'k1',
    title: 'Lập trình React',
    slug: 'lap-trinh-react',
    price: 200000,
    thumbnailUrl: null,
    instructorDisplayName: 'Nguyễn Văn A',
  },
  {
    courseId: 'k2',
    title: 'Phân tích dữ liệu',
    slug: 'phan-tich-du-lieu',
    price: 100000,
    thumbnailUrl: null,
    instructorDisplayName: null,
  },
];
const PLAIN_CART: CartDto = {
  items: ITEMS,
  couponCode: null,
  listTotal: 300000,
  discountAmount: 0,
  finalPrice: 300000,
  couponIssue: null,
};
const DISCOUNTED_CART: CartDto = {
  ...PLAIN_CART,
  couponCode: 'GIAM10',
  discountAmount: 30000,
  finalPrice: 270000,
};

describe('CartView', () => {
  beforeEach(() => {
    pushMock.mockClear();
    showErrorToastMock.mockClear();
    vi.mocked(applyCartCoupon).mockReset();
    vi.mocked(removeCartCoupon).mockReset();
    vi.mocked(removeCourseFromCart).mockReset();
    vi.mocked(checkoutCart).mockReset();
  });

  it('lists each course with its Giá and shows Tổng Giá and Giá cuối', () => {
    // Arrange / Act
    render(<CartView cart={PLAIN_CART} />);

    // Assert
    expect(screen.getByRole('link', { name: 'Lập trình React' })).toHaveAttribute(
      'href',
      '/courses/lap-trinh-react',
    );
    expect(screen.getByText('Nguyễn Văn A')).toBeInTheDocument();
    const summary = screen.getByRole('complementary', { name: 'Tóm tắt Giỏ hàng' });
    expect(within(summary).getByText('Giá cuối').nextSibling).toHaveTextContent(/300\.000/);
    expect(within(summary).queryByText('Số tiền giảm')).not.toBeInTheDocument();
  });

  it('shows the empty state and goes to the course list from "Xem khóa học"', async () => {
    // Arrange
    render(<CartView cart={{ ...PLAIN_CART, items: [], listTotal: 0, finalPrice: 0 }} />);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Xem khóa học' }));

    // Assert
    expect(screen.getByText('Giỏ hàng của bạn đang trống')).toBeInTheDocument();
    expect(pushMock).toHaveBeenCalledWith('/courses');
  });

  it('removes the course through the action when "Xóa" is clicked', async () => {
    // Arrange
    vi.mocked(removeCourseFromCart).mockResolvedValue({ isSuccess: true, cart: PLAIN_CART });
    render(<CartView cart={PLAIN_CART} />);

    // Act
    await userEvent.click(
      screen.getByRole('button', { name: 'Xóa Lập trình React khỏi Giỏ hàng' }),
    );

    // Assert
    await waitFor(() => {
      expect(removeCourseFromCart).toHaveBeenCalledWith('k1');
    });
  });

  it('requires a Mã Coupon before calling the API', async () => {
    // Arrange
    render(<CartView cart={PLAIN_CART} />);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Áp dụng' }));

    // Assert
    expect(screen.getByText(COUPON_REQUIRED_MESSAGE)).toBeInTheDocument();
    expect(applyCartCoupon).not.toHaveBeenCalled();
  });

  it('applies the trimmed Mã Coupon through the action', async () => {
    // Arrange
    vi.mocked(applyCartCoupon).mockResolvedValue({ isSuccess: true, cart: DISCOUNTED_CART });
    render(<CartView cart={PLAIN_CART} />);

    // Act
    await userEvent.type(screen.getByLabelText('Mã Coupon'), '  giam10 ');
    await userEvent.click(screen.getByRole('button', { name: 'Áp dụng' }));

    // Assert
    await waitFor(() => {
      expect(applyCartCoupon).toHaveBeenCalledWith('giam10');
    });
  });

  it('shows the Coupon reason under the field when applying fails', async () => {
    // Arrange
    vi.mocked(applyCartCoupon).mockResolvedValue({
      isSuccess: false,
      message: 'Coupon đã hết hạn. Bạn thử Coupon khác nhé.',
      isSignInRequired: false,
      isCourseOwned: false,
    });
    render(<CartView cart={PLAIN_CART} />);

    // Act
    await userEvent.type(screen.getByLabelText('Mã Coupon'), 'HETHAN');
    await userEvent.click(screen.getByRole('button', { name: 'Áp dụng' }));

    // Assert
    expect(
      await screen.findByText('Coupon đã hết hạn. Bạn thử Coupon khác nhé.'),
    ).toBeInTheDocument();
    expect(showErrorToastMock).not.toHaveBeenCalled();
  });

  it('shows the discount line, Giá cuối and "Bỏ Coupon" when a Coupon is applied', async () => {
    // Arrange
    vi.mocked(removeCartCoupon).mockResolvedValue({ isSuccess: true, cart: PLAIN_CART });
    render(<CartView cart={DISCOUNTED_CART} />);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Bỏ Coupon' }));

    // Assert
    const summary = screen.getByRole('complementary', { name: 'Tóm tắt Giỏ hàng' });
    expect(within(summary).getByText('GIAM10')).toBeInTheDocument();
    expect(within(summary).getByText('Số tiền giảm').nextSibling).toHaveTextContent(/-30\.000/);
    expect(within(summary).getByText('Giá cuối').nextSibling).toHaveTextContent(/270\.000/);
    expect(screen.queryByLabelText('Mã Coupon')).not.toBeInTheDocument();
    await waitFor(() => {
      expect(removeCartCoupon).toHaveBeenCalledOnce();
    });
  });

  it('explains a stored Coupon that no longer applies and shows no discount', () => {
    // Arrange
    const cart: CartDto = {
      ...DISCOUNTED_CART,
      discountAmount: 0,
      finalPrice: 300000,
      couponIssue: { errorCode: 'COUPON_EXPIRED', message: 'Coupon đã hết hạn' },
    };

    // Act
    render(<CartView cart={cart} />);

    // Assert
    expect(screen.getByRole('alert')).toHaveTextContent(
      'Coupon đã hết hạn. Bạn thử Coupon khác nhé.',
    );
    expect(screen.queryByText('Số tiền giảm')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Bỏ Coupon' })).toBeInTheDocument();
  });
  it('checks out and goes to the Thanh toán screen of the new Đơn', async () => {
    // Arrange
    vi.mocked(checkoutCart).mockResolvedValue({ isSuccess: true, orderId: 'don-1' });
    render(<CartView cart={PLAIN_CART} />);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Checkout' }));

    // Assert
    await waitFor(() => {
      expect(pushMock).toHaveBeenCalledWith('/checkout/don-1');
    });
    expect(checkoutCart).toHaveBeenCalledWith(expect.stringMatching(/^[0-9a-f-]{36}$/));
  });

  it('shows the error banner and retries with the same idempotency key when Checkout fails', async () => {
    // Arrange
    vi.mocked(checkoutCart)
      .mockResolvedValueOnce({
        isSuccess: false,
        message: 'Có sự cố xảy ra.',
        isSignInRequired: false,
      })
      .mockResolvedValueOnce({ isSuccess: true, orderId: 'don-2' });
    render(<CartView cart={PLAIN_CART} />);
    await userEvent.click(screen.getByRole('button', { name: 'Checkout' }));
    await screen.findByText('Có sự cố xảy ra.');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }));

    // Assert
    await waitFor(() => {
      expect(pushMock).toHaveBeenCalledWith('/checkout/don-2');
    });
    const [first, second] = vi.mocked(checkoutCart).mock.calls;
    expect(second?.[0]).toBe(first?.[0]);
  });
});
