import type { Metadata } from 'next';
import { redirect } from 'next/navigation';
import { OrderHistoryView } from '../../components/orders/order-history-view';
import { fetchOrderHistory, parseOrderHistoryPage } from '../../lib/order/fetch-order-history';

export const metadata: Metadata = { title: 'Lịch sử đơn', robots: { index: false } };

/** Lịch sử đơn `/orders` (cần đăng nhập, FR-37): `proxy.ts` đã chuyển Khách sang Đăng nhập bằng Google. */
export default async function OrderHistoryPage({
  searchParams,
}: {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const pageNumber = parseOrderHistoryPage((await searchParams).page);
  const data = await fetchOrderHistory(pageNumber);
  if (data === null) {
    redirect('/sign-in?returnTo=%2Forders');
  }
  return (
    <section aria-labelledby="order-history-title" className="flex flex-col gap-6">
      <h1 id="order-history-title" className="text-2xl font-bold md:text-3xl">
        Lịch sử đơn
      </h1>
      <OrderHistoryView data={data} />
    </section>
  );
}
