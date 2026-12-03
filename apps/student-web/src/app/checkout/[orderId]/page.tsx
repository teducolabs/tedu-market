import { Banner } from '@tedu-market/ui';
import type { Metadata } from 'next';
import Link from 'next/link';
import { redirect } from 'next/navigation';
import { PaymentView } from '../../../components/payment/payment-view';
import { fetchPaymentPage } from '../../../lib/order/fetch-payment-page';
import { RATE_LIMITED_MESSAGE } from '../../../lib/order/order-error-messages';

export const metadata: Metadata = { title: 'Thanh toán', robots: { index: false } };

/** Thanh toán `/checkout/[orderId]` (cần đăng nhập, FR-10, FR-11): không có Đơn của mình thì về Giỏ hàng (ux.md mục 3). */
export default async function PaymentPage({ params }: { params: Promise<{ orderId: string }> }) {
  const { orderId } = await params;
  const data = await fetchPaymentPage(orderId);
  if (data.kind === 'SignInRequired') {
    redirect(`/sign-in?returnTo=${encodeURIComponent(`/checkout/${orderId}`)}`);
  }
  if (data.kind === 'NoOrder') {
    redirect('/cart');
  }
  if (data.kind === 'RateLimited') {
    return (
      <section className="flex flex-col items-start gap-4">
        <Banner tone="warning">{RATE_LIMITED_MESSAGE}</Banner>
        <Link href="/cart" className="text-sm font-medium text-primary hover:underline">
          Quay lại Giỏ hàng
        </Link>
      </section>
    );
  }
  return (
    <section aria-label="Thanh toán">
      <PaymentView order={data.order} payment={data.payment} />
    </section>
  );
}
