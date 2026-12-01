'use client';

import { Button, showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { ShoppingCart } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useTransition } from 'react';
import { addCourseToCart } from '../../lib/cart/cart-actions';
import { SIGN_IN_PATH } from '../../lib/oidc/oidc-options';

export const ADDED_TO_CART_MESSAGE = 'Đã thêm vào giỏ hàng';

export interface AddToCartButtonProps {
  courseId: string;
  /** Khách bấm thì sang Đăng nhập bằng Google rồi quay lại trang này (ux.md mục 3). */
  isSignedIn: boolean;
  returnPath: string;
}

/** Nút Thêm vào giỏ trên Chi tiết khóa học (FR-06). */
export function AddToCartButton({ courseId, isSignedIn, returnPath }: AddToCartButtonProps) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  if (!isSignedIn) {
    return (
      <form method="get" action={SIGN_IN_PATH}>
        <input type="hidden" name="returnTo" value={returnPath} />
        <Button type="submit" className="w-full">
          <ShoppingCart aria-hidden className="size-4" />
          Thêm vào giỏ
        </Button>
      </form>
    );
  }

  const addToCart = () => {
    startTransition(async () => {
      const result = await addCourseToCart(courseId);
      if (result.isSuccess) {
        showSuccessToast(ADDED_TO_CART_MESSAGE, { label: 'Xem Giỏ hàng', href: '/cart' });
        return;
      }
      if (result.isSignInRequired) {
        window.location.assign(`${SIGN_IN_PATH}?returnTo=${encodeURIComponent(returnPath)}`);
        return;
      }
      showErrorToast(result.message);
      if (result.isCourseOwned) {
        // Enrollment có từ trước: đọc lại trang để nút mua đổi thành Vào học.
        router.refresh();
      }
    });
  };

  return (
    <Button className="w-full" isLoading={isPending} onClick={addToCart}>
      {isPending ? null : <ShoppingCart aria-hidden className="size-4" />}
      Thêm vào giỏ
    </Button>
  );
}
