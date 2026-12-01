import { render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { MY_COURSES_PATH, PurchaseAction } from './purchase-action';

vi.mock('./add-to-cart-button', () => ({
  AddToCartButton: ({ isSignedIn }: { isSignedIn: boolean }) => (
    <button type="button">
      {isSignedIn ? 'Thêm vào giỏ (đã đăng nhập)' : 'Thêm vào giỏ (khách)'}
    </button>
  ),
}));

describe('PurchaseAction', () => {
  it('shows Vào học instead of the buy button when the student has an Enrollment', () => {
    // Arrange / Act
    render(<PurchaseAction state="Owned" courseId="k1" returnPath="/courses/react" />);

    // Assert
    expect(screen.getByRole('link', { name: 'Vào học' })).toHaveAttribute('href', MY_COURSES_PATH);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });

  it('shows Thêm vào giỏ for a signed-in student without an Enrollment', () => {
    // Arrange / Act
    render(<PurchaseAction state="CanBuy" courseId="k1" returnPath="/courses/react" />);

    // Assert
    expect(screen.getByRole('button', { name: 'Thêm vào giỏ (đã đăng nhập)' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Vào học' })).not.toBeInTheDocument();
  });

  it('shows Thêm vào giỏ that leads to sign in for a guest', () => {
    // Arrange / Act
    render(<PurchaseAction state="Guest" courseId="k1" returnPath="/courses/react" />);

    // Assert
    expect(screen.getByRole('button', { name: 'Thêm vào giỏ (khách)' })).toBeInTheDocument();
  });
});
