import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { addCourseToCart } from '../../lib/cart/cart-actions';
import { ADDED_TO_CART_MESSAGE, AddToCartButton } from './add-to-cart-button';

const refreshMock = vi.fn();
const showSuccessToastMock = vi.fn();
const showErrorToastMock = vi.fn();

vi.mock('next/navigation', () => ({ useRouter: () => ({ refresh: refreshMock }) }));
vi.mock('../../lib/cart/cart-actions', () => ({ addCourseToCart: vi.fn() }));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: (message: string, link: unknown) => {
    showSuccessToastMock(message, link);
  },
  showErrorToast: (message: string) => {
    showErrorToastMock(message);
  },
}));

const CART = {
  items: [],
  couponCode: null,
  listTotal: 0,
  discountAmount: 0,
  finalPrice: 0,
  couponIssue: null,
};

describe('AddToCartButton', () => {
  beforeEach(() => {
    refreshMock.mockClear();
    showSuccessToastMock.mockClear();
    showErrorToastMock.mockClear();
    vi.mocked(addCourseToCart).mockReset();
  });

  it('sends a guest to Đăng nhập bằng Google and back to the course page', () => {
    // Arrange / Act
    const { container } = render(
      <AddToCartButton courseId="k1" isSignedIn={false} returnPath="/courses/react" />,
    );

    // Assert
    const form = container.querySelector('form');
    expect(form).toHaveAttribute('action', '/sign-in');
    expect(form).toHaveAttribute('method', 'get');
    expect(container.querySelector('input[name="returnTo"]')).toHaveValue('/courses/react');
    expect(screen.getByRole('button', { name: 'Thêm vào giỏ' })).toHaveAttribute('type', 'submit');
    expect(addCourseToCart).not.toHaveBeenCalled();
  });

  it('adds the course and shows the toast with the Giỏ hàng link when a student clicks', async () => {
    // Arrange
    vi.mocked(addCourseToCart).mockResolvedValue({ isSuccess: true, cart: CART });
    render(<AddToCartButton courseId="k1" isSignedIn returnPath="/courses/react" />);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Thêm vào giỏ' }));

    // Assert
    await waitFor(() => {
      expect(showSuccessToastMock).toHaveBeenCalledWith(ADDED_TO_CART_MESSAGE, {
        label: 'Xem Giỏ hàng',
        href: '/cart',
      });
    });
    expect(addCourseToCart).toHaveBeenCalledWith('k1');
  });

  it('shows the error toast and refreshes the page when the course is already owned', async () => {
    // Arrange
    vi.mocked(addCourseToCart).mockResolvedValue({
      isSuccess: false,
      message: 'Bạn đã sở hữu khóa này.',
      isSignInRequired: false,
      isCourseOwned: true,
    });
    render(<AddToCartButton courseId="k1" isSignedIn returnPath="/courses/react" />);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Thêm vào giỏ' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToastMock).toHaveBeenCalledWith('Bạn đã sở hữu khóa này.');
    });
    expect(refreshMock).toHaveBeenCalledOnce();
    expect(showSuccessToastMock).not.toHaveBeenCalled();
  });

  it('shows the error toast without refreshing when the API fails', async () => {
    // Arrange
    vi.mocked(addCourseToCart).mockResolvedValue({
      isSuccess: false,
      message: 'Có sự cố xảy ra. Bạn thử lại sau ít phút.',
      isSignInRequired: false,
      isCourseOwned: false,
    });
    render(<AddToCartButton courseId="k1" isSignedIn returnPath="/courses/react" />);

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Thêm vào giỏ' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToastMock).toHaveBeenCalledWith('Có sự cố xảy ra. Bạn thử lại sau ít phút.');
    });
    expect(refreshMock).not.toHaveBeenCalled();
  });
});
