'use client';

import type { CartDto, CartItemDto } from '@tedu-market/api-client';
import { Banner, Button, EmptyState, FormField, Input, showErrorToast } from '@tedu-market/ui';
import { Trash2 } from 'lucide-react';
import Image from 'next/image';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useRef, useState, useTransition, type SyntheticEvent } from 'react';
import {
  applyCartCoupon,
  removeCartCoupon,
  removeCourseFromCart,
  type CartActionResult,
} from '../../lib/cart/cart-actions';
import { getCartErrorMessage } from '../../lib/cart/cart-error-messages';
import { formatPrice } from '../../lib/courses/format-price';
import { checkoutCart } from '../../lib/order/order-actions';

export const COUPON_REQUIRED_MESSAGE = 'Nhập Mã Coupon để áp dụng.';

function CartItemRow({
  item,
  isRemoving,
  onRemove,
}: {
  item: CartItemDto;
  isRemoving: boolean;
  onRemove: () => void;
}) {
  return (
    <li className="flex items-center gap-4 p-4">
      {item.thumbnailUrl === null ? null : (
        <Image
          src={item.thumbnailUrl}
          alt=""
          width={160}
          height={90}
          unoptimized
          className="hidden aspect-video w-32 rounded-lg object-cover sm:block"
        />
      )}
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        <Link href={`/courses/${item.slug}`} className="text-base font-semibold hover:underline">
          {item.title}
        </Link>
        {item.instructorDisplayName === null ? null : (
          <p className="text-sm text-text-muted">{item.instructorDisplayName}</p>
        )}
        <p className="text-base font-bold text-primary">{formatPrice(item.price)}</p>
      </div>
      <Button
        tone="secondary"
        isLoading={isRemoving}
        aria-label={`Xóa ${item.title} khỏi Giỏ hàng`}
        onClick={onRemove}
      >
        {isRemoving ? null : <Trash2 aria-hidden className="size-4" />}
        Xóa
      </Button>
    </li>
  );
}

/** Giỏ hàng: danh sách khóa kèm Giá, ô Coupon và Giá cuối (ux.md mục 3, FR-06, FR-07, FR-29). */
export function CartView({ cart }: { cart: CartDto }) {
  const router = useRouter();
  const [couponCode, setCouponCode] = useState('');
  const [couponError, setCouponError] = useState<string | undefined>(undefined);
  const [removingCourseId, setRemovingCourseId] = useState<string | null>(null);
  const [isApplying, startApplying] = useTransition();
  const [, startRemoving] = useTransition();
  const [isRemovingCoupon, startRemovingCoupon] = useTransition();
  const [checkoutError, setCheckoutError] = useState<string | undefined>(undefined);
  const [isCheckingOut, startCheckout] = useTransition();
  // Giữ cùng khóa cho tới khi Checkout thành công: bấm lại hay "Thử lại" vẫn chỉ tạo 1 Đơn (FR-09).
  const idempotencyKey = useRef<string | null>(null);

  if (cart.items.length === 0) {
    return (
      <EmptyState
        kind="NoData"
        message="Giỏ hàng của bạn đang trống"
        actionLabel="Xem khóa học"
        onAction={() => {
          router.push('/courses');
        }}
      />
    );
  }

  const handleFailure = (result: Extract<CartActionResult, { isSuccess: false }>) => {
    if (result.isSignInRequired) {
      window.location.assign('/sign-in?returnTo=%2Fcart');
      return;
    }
    showErrorToast(result.message);
  };

  const removeItem = (courseId: string) => {
    setRemovingCourseId(courseId);
    startRemoving(async () => {
      const result = await removeCourseFromCart(courseId);
      setRemovingCourseId(null);
      if (!result.isSuccess) {
        handleFailure(result);
      }
    });
  };

  const submitCoupon = (event: SyntheticEvent) => {
    event.preventDefault();
    const code = couponCode.trim();
    if (code === '') {
      setCouponError(COUPON_REQUIRED_MESSAGE);
      return;
    }
    setCouponError(undefined);
    startApplying(async () => {
      const result = await applyCartCoupon(code);
      if (result.isSuccess) {
        setCouponCode('');
      } else if (result.isSignInRequired) {
        handleFailure(result);
      } else {
        setCouponError(result.message);
      }
    });
  };

  const removeCoupon = () => {
    startRemovingCoupon(async () => {
      const result = await removeCartCoupon();
      if (!result.isSuccess) {
        handleFailure(result);
      }
    });
  };

  const checkout = () => {
    idempotencyKey.current ??= crypto.randomUUID();
    const key = idempotencyKey.current;
    setCheckoutError(undefined);
    startCheckout(async () => {
      const result = await checkoutCart(key);
      if (result.isSuccess) {
        router.push(`/checkout/${result.orderId}`);
      } else if (result.isSignInRequired) {
        window.location.assign('/sign-in?returnTo=%2Fcart');
      } else {
        setCheckoutError(result.message);
      }
    });
  };

  const hasDiscount = cart.couponCode !== null && cart.couponIssue === null;

  return (
    <div className="grid gap-8 lg:grid-cols-3">
      <ul className="divide-y divide-border rounded-lg border border-border bg-card lg:col-span-2">
        {cart.items.map((item) => (
          <CartItemRow
            key={item.courseId}
            item={item}
            isRemoving={removingCourseId === item.courseId}
            onRemove={() => {
              removeItem(item.courseId);
            }}
          />
        ))}
      </ul>

      <aside
        aria-label="Tóm tắt Giỏ hàng"
        className="flex flex-col gap-4 rounded-lg border border-border bg-card p-4 lg:self-start"
      >
        {cart.couponCode === null ? (
          <form onSubmit={submitCoupon} noValidate className="flex flex-col gap-2">
            <FormField label="Mã Coupon" error={couponError}>
              {(control) => (
                <Input
                  {...control}
                  value={couponCode}
                  autoComplete="off"
                  onChange={(event) => {
                    setCouponCode(event.target.value);
                  }}
                />
              )}
            </FormField>
            <Button type="submit" tone="secondary" isLoading={isApplying}>
              Áp dụng
            </Button>
          </form>
        ) : (
          <div className="flex flex-col gap-2">
            <p className="text-sm text-text-muted">
              Coupon <span className="font-semibold text-text">{cart.couponCode}</span>
            </p>
            {cart.couponIssue === null ? null : (
              <p role="alert" className="text-sm text-error">
                {getCartErrorMessage(cart.couponIssue.errorCode)}
              </p>
            )}
            <Button tone="secondary" isLoading={isRemovingCoupon} onClick={removeCoupon}>
              Bỏ Coupon
            </Button>
          </div>
        )}

        <dl className="flex flex-col gap-2 border-t border-border pt-4 text-base">
          <div className="flex justify-between">
            <dt className="text-text-muted">Tổng Giá</dt>
            <dd>{formatPrice(cart.listTotal)}</dd>
          </div>
          {hasDiscount ? (
            <div className="flex justify-between text-success">
              <dt>Số tiền giảm</dt>
              <dd>-{formatPrice(cart.discountAmount)}</dd>
            </div>
          ) : null}
          <div className="flex justify-between text-lg font-bold">
            <dt>Giá cuối</dt>
            <dd className="text-primary">{formatPrice(cart.finalPrice)}</dd>
          </div>
        </dl>

        {checkoutError === undefined ? null : <Banner tone="error">{checkoutError}</Banner>}
        <Button isLoading={isCheckingOut} onClick={checkout}>
          {checkoutError === undefined ? 'Checkout' : 'Thử lại'}
        </Button>
      </aside>
    </div>
  );
}
