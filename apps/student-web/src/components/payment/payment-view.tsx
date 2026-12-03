'use client';

import type { OrderDto, OrderPaymentDto } from '@tedu-market/api-client';
import { Banner, Button, StatusBadge } from '@tedu-market/ui';
import { Check, Copy, PlayCircle } from 'lucide-react';
import Image from 'next/image';
import Link from 'next/link';
import { useEffect, useRef, useState } from 'react';
import { formatPrice } from '../../lib/courses/format-price';
import { getLearningPath } from '../../lib/learning/learning-lesson';
import { areCoursesEnrolled, getOrderStatus } from '../../lib/order/order-actions';
import { buildQrImageUrl } from '../../lib/payment/qr-image-url';

export const POLL_INTERVAL_MS = 3000;
/** Enrollment tạo bất đồng bộ sau Đã thanh toán; chờ tối đa ~30 giây rồi cho vào học (ux.md, NFR-02). */
export const ENROLLMENT_MAX_POLLS = 10;
export const POLL_FAILED_MESSAGE = 'Chưa cập nhật được trạng thái, đang thử lại';
const MY_COURSES_PATH = '/my-courses';

type ViewStatus = 'New' | 'Paid' | 'Expired' | 'OnHold' | 'Cancelled';

function toViewStatus(status: string): ViewStatus {
  return status === 'Paid' || status === 'Expired' || status === 'OnHold' || status === 'Cancelled'
    ? status
    : 'New';
}

export function formatCountdown(remainingSeconds: number): string {
  const minutes = Math.floor(remainingSeconds / 60);
  const seconds = remainingSeconds % 60;
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
}

/** Chỉ thông báo cho trình đọc màn hình khi còn 5 phút và 1 phút, không đọc từng giây (ux.md mục 6). */
function getCountdownAnnouncement(remainingSeconds: number): string {
  if (remainingSeconds > 0 && remainingSeconds <= 60) {
    return 'Đơn còn dưới 1 phút để thanh toán';
  }
  if (remainingSeconds > 60 && remainingSeconds <= 300) {
    return 'Đơn còn dưới 5 phút để thanh toán';
  }
  return '';
}

function CopyButton({ text, label }: { text: string; label: string }) {
  const [isCopied, setIsCopied] = useState(false);
  return (
    <Button
      tone="secondary"
      aria-label={label}
      onClick={() => {
        void navigator.clipboard.writeText(text).then(() => {
          setIsCopied(true);
        });
      }}
    >
      {isCopied ? (
        <Check aria-hidden className="size-4" />
      ) : (
        <Copy aria-hidden className="size-4" />
      )}
      {isCopied ? 'Đã sao chép' : 'Sao chép'}
    </Button>
  );
}

function BackToCartLink() {
  return (
    <Link
      href="/cart"
      className="inline-flex min-h-11 items-center justify-center rounded-lg bg-primary px-4 text-sm font-medium text-white hover:bg-primary-strong md:min-h-9"
    >
      Quay lại Giỏ hàng
    </Link>
  );
}

/** Đơn một khóa thì Vào học thẳng Trang học của khóa; nhiều khóa thì về Khóa học của tôi để chọn. */
function getEnrolledCoursesPath(courseIds: string[]): string {
  const [only] = courseIds;
  return courseIds.length === 1 && only !== undefined ? getLearningPath(only) : MY_COURSES_PATH;
}

function PaidView({ order, isEnrollmentReady }: { order: OrderDto; isEnrollmentReady: boolean }) {
  return (
    <div className="flex flex-col items-start gap-4">
      <h1 className="text-2xl font-bold md:text-3xl">Thanh toán thành công</h1>
      <StatusBadge status="Paid" />
      <dl className="flex flex-col gap-1 text-base">
        <div className="flex gap-2">
          <dt className="text-text-muted">Mã đơn</dt>
          <dd className="font-semibold">{order.orderCode}</dd>
        </div>
        <div className="flex gap-2">
          <dt className="text-text-muted">Số khóa học</dt>
          <dd>{order.items.length}</dd>
        </div>
        <div className="flex gap-2">
          <dt className="text-text-muted">Giá cuối</dt>
          <dd className="font-semibold">{formatPrice(order.finalPrice)}</dd>
        </div>
      </dl>
      {isEnrollmentReady ? (
        <Link
          href={getEnrolledCoursesPath(order.items.map((item) => item.courseId))}
          className="inline-flex min-h-11 items-center justify-center gap-2 rounded-lg bg-primary px-4 text-sm font-medium text-white hover:bg-primary-strong md:min-h-9"
        >
          <PlayCircle aria-hidden className="size-4" />
          Vào học
        </Link>
      ) : (
        <Button isLoading disabled>
          Đang mở khóa học…
        </Button>
      )}
    </div>
  );
}

function OutcomeView({ status }: { status: 'Expired' | 'OnHold' | 'Cancelled' }) {
  if (status === 'OnHold') {
    return (
      <div className="flex flex-col items-start gap-4">
        <h1 className="text-2xl font-bold md:text-3xl">Đơn đang chờ</h1>
        <StatusBadge status="OnHold" />
        <Banner tone="warning">
          Chúng tôi đã nhận chuyển khoản nhưng cần Admin kiểm tra số tiền. Bạn không cần làm gì
          thêm.
        </Banner>
      </div>
    );
  }
  return (
    <div className="flex flex-col items-start gap-4">
      <h1 className="text-2xl font-bold md:text-3xl">
        {status === 'Expired' ? 'Đơn đã Hết hạn' : 'Đơn đã bị hủy'}
      </h1>
      <StatusBadge status={status} />
      {status === 'Expired' ? (
        <Banner tone="error">
          Nếu bạn đã chuyển khoản, đơn sẽ chuyển sang Đang chờ để Admin xem xét.
        </Banner>
      ) : null}
      <BackToCartLink />
    </div>
  );
}

function PendingView({
  order,
  payment,
  remainingSeconds,
  isPollFailed,
}: {
  order: OrderDto;
  payment: OrderPaymentDto;
  remainingSeconds: number;
  isPollFailed: boolean;
}) {
  const qrUrl = buildQrImageUrl(payment);
  const amountText = formatPrice(payment.amount);
  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-bold md:text-3xl">Thanh toán</h1>
      {isPollFailed ? <Banner tone="warning">{POLL_FAILED_MESSAGE}</Banner> : null}
      <div className="grid gap-8 md:grid-cols-2">
        <div className="flex justify-center">
          <Image
            src={qrUrl}
            alt={`Mã QR thanh toán Đơn ${order.orderCode}, số tiền ${amountText}`}
            width={280}
            height={280}
            unoptimized
            priority
            className="aspect-square w-full max-w-[280px] rounded-lg border border-border bg-card"
          />
        </div>
        <dl className="flex flex-col gap-4 text-base">
          <div>
            <dt className="text-sm text-text-muted">Số tiền</dt>
            <dd className="text-xl font-bold text-primary">{amountText}</dd>
          </div>
          <div>
            <dt className="text-sm text-text-muted">Nội dung chuyển khoản</dt>
            <dd className="flex flex-wrap items-center gap-2">
              <span className="font-semibold">{payment.transferContent}</span>
              <CopyButton text={payment.transferContent} label="Sao chép Nội dung chuyển khoản" />
            </dd>
          </div>
          <div>
            <dt className="text-sm text-text-muted">Mã đơn</dt>
            <dd className="font-semibold">{order.orderCode}</dd>
          </div>
          <div>
            <dt className="text-sm text-text-muted">Thời gian còn lại</dt>
            <dd className="text-xl font-bold" data-testid="countdown">
              {formatCountdown(remainingSeconds)}
            </dd>
          </div>
        </dl>
      </div>
      <p aria-live="polite" className="sr-only">
        {getCountdownAnnouncement(remainingSeconds)}
      </p>
    </div>
  );
}

/**
 * Màn hình Thanh toán `/checkout/[orderId]` (ux.md mục 3, FR-10, FR-11, FR-32, FR-53): Mã QR, Nội dung chuyển khoản,
 * đếm ngược tới `expiresAt`, hỏi trạng thái mỗi ~3 giây; xử lý Đã thanh toán, Hết hạn, Đang chờ, Đã hủy.
 */
export function PaymentView({
  order,
  payment,
}: {
  order: OrderDto;
  payment: OrderPaymentDto | null;
}) {
  const [status, setStatus] = useState<ViewStatus>(toViewStatus(order.status));
  const [isPollFailed, setIsPollFailed] = useState(false);
  const [isEnrollmentReady, setIsEnrollmentReady] = useState(false);
  const [now, setNow] = useState(() => Date.now());
  const paidPollCount = useRef(0);
  const expiresAtMs = new Date(order.expiresAt).getTime();
  const remainingSeconds = Math.max(0, Math.ceil((expiresAtMs - now) / 1000));

  useEffect(() => {
    if (status !== 'New') {
      return;
    }
    const timer = setInterval(() => {
      setNow(Date.now());
    }, 1000);
    return () => {
      clearInterval(timer);
    };
  }, [status]);

  useEffect(() => {
    if (status === 'Cancelled' || (status === 'Paid' && isEnrollmentReady)) {
      return;
    }
    const timer = setInterval(() => {
      void (async () => {
        if (status === 'Paid') {
          paidPollCount.current += 1;
          const isReady = await areCoursesEnrolled(order.items.map((item) => item.courseId));
          if (isReady || paidPollCount.current >= ENROLLMENT_MAX_POLLS) {
            setIsEnrollmentReady(true);
          }
          return;
        }
        const result = await getOrderStatus(order.orderId);
        setIsPollFailed(!result.isSuccess);
        if (result.isSuccess) {
          setStatus(toViewStatus(result.status));
        }
      })();
    }, POLL_INTERVAL_MS);
    return () => {
      clearInterval(timer);
    };
  }, [status, isEnrollmentReady, order.orderId, order.items]);

  const displayedStatus: ViewStatus =
    status === 'New' && remainingSeconds === 0 ? 'Expired' : status;

  if (displayedStatus === 'Paid') {
    return <PaidView order={order} isEnrollmentReady={isEnrollmentReady} />;
  }
  if (displayedStatus === 'New' && payment !== null) {
    return (
      <PendingView
        order={order}
        payment={payment}
        remainingSeconds={remainingSeconds}
        isPollFailed={isPollFailed}
      />
    );
  }
  return <OutcomeView status={displayedStatus === 'New' ? 'Expired' : displayedStatus} />;
}
