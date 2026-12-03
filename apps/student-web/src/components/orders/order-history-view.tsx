import { StatusBadge, type StatusBadgeStatus } from '@tedu-market/ui';
import type { OrderHistoryDto } from '@tedu-market/api-client';
import Link from 'next/link';
import { formatPrice } from '../../lib/courses/format-price';
import { formatDateTime } from '../../lib/format-date-time';
import {
  ORDER_HISTORY_PAGE_SIZE,
  type OrderHistoryData,
} from '../../lib/order/fetch-order-history';
import { OrderHistoryEmpty } from './order-history-empty';

const ORDER_STATUSES: readonly string[] = ['New', 'OnHold', 'Paid', 'Cancelled', 'Expired'];

const LINK_CLASS =
  'inline-flex min-h-11 items-center rounded-lg border border-border bg-card px-4 text-sm font-medium hover:bg-secondary-tint md:min-h-9';

function OrderStatus({ status }: { status: string }) {
  return ORDER_STATUSES.includes(status) ? (
    <StatusBadge status={status as StatusBadgeStatus} />
  ) : null;
}

function CourseTitles({ order }: { order: OrderHistoryDto }) {
  return (
    <ul className="flex flex-col gap-1">
      {order.items.map((item) => (
        <li key={item.courseId}>{item.courseTitle}</li>
      ))}
    </ul>
  );
}

/** Đơn còn Mới thì cho quay lại màn hình Thanh toán. */
function PayLink({ order }: { order: OrderHistoryDto }) {
  return order.status === 'New' ? (
    <Link href={`/checkout/${order.orderId}`} className={LINK_CLASS}>
      Thanh toán
    </Link>
  ) : null;
}

function OrderHistoryTable({ orders }: { orders: OrderHistoryDto[] }) {
  return (
    <table className="hidden w-full text-left text-sm md:table">
      <caption className="sr-only">Lịch sử đơn</caption>
      <thead>
        <tr className="border-b border-border text-text-muted">
          <th scope="col" className="py-3 pr-4 font-medium">
            Mã đơn
          </th>
          <th scope="col" className="py-3 pr-4 font-medium">
            Khóa học
          </th>
          <th scope="col" className="py-3 pr-4 text-right font-medium">
            Giá cuối
          </th>
          <th scope="col" className="py-3 pr-4 font-medium">
            Trạng thái
          </th>
          <th scope="col" className="py-3 pr-4 font-medium">
            Ngày tạo
          </th>
          <th scope="col" className="py-3 font-medium">
            <span className="sr-only">Thao tác</span>
          </th>
        </tr>
      </thead>
      <tbody>
        {orders.map((order) => (
          <tr key={order.orderId} className="border-b border-border align-top">
            <th scope="row" className="py-3 pr-4 font-semibold">
              {order.orderCode}
            </th>
            <td className="py-3 pr-4">
              <CourseTitles order={order} />
            </td>
            <td className="py-3 pr-4 text-right font-semibold">{formatPrice(order.finalPrice)}</td>
            <td className="py-3 pr-4">
              <OrderStatus status={order.status} />
            </td>
            <td className="py-3 pr-4 text-text-muted">{formatDateTime(order.createdAt)}</td>
            <td className="py-3">
              <PayLink order={order} />
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

function OrderHistoryCards({ orders }: { orders: OrderHistoryDto[] }) {
  return (
    <ul className="flex flex-col gap-4 md:hidden">
      {orders.map((order) => (
        <li
          key={order.orderId}
          className="flex flex-col gap-3 rounded-lg border border-border bg-card p-4"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="font-semibold">{order.orderCode}</span>
            <OrderStatus status={order.status} />
          </div>
          <CourseTitles order={order} />
          <p className="text-lg font-bold text-primary">{formatPrice(order.finalPrice)}</p>
          <p className="text-sm text-text-muted">{formatDateTime(order.createdAt)}</p>
          <PayLink order={order} />
        </li>
      ))}
    </ul>
  );
}

function OrderHistoryPagination({
  pageNumber,
  pageCount,
}: {
  pageNumber: number;
  pageCount: number;
}) {
  if (pageCount <= 1) {
    return null;
  }
  return (
    <nav aria-label="Phân trang" className="mt-8 flex items-center justify-center gap-4">
      {pageNumber > 1 ? (
        <Link href={`/orders?page=${String(pageNumber - 1)}`} rel="prev" className={LINK_CLASS}>
          Trang trước
        </Link>
      ) : null}
      <span className="text-sm text-text-muted" aria-current="page">
        Trang {pageNumber} / {pageCount}
      </span>
      {pageNumber < pageCount ? (
        <Link href={`/orders?page=${String(pageNumber + 1)}`} rel="next" className={LINK_CLASS}>
          Trang sau
        </Link>
      ) : null}
    </nav>
  );
}

/** Lịch sử đơn (FR-37): bảng từ `md` lên, thẻ xếp dọc dưới `md` (ux.md mục 5). */
export function OrderHistoryView({ data }: { data: OrderHistoryData }) {
  if (data.orders.length === 0) {
    return <OrderHistoryEmpty />;
  }
  return (
    <>
      <OrderHistoryTable orders={data.orders} />
      <OrderHistoryCards orders={data.orders} />
      <OrderHistoryPagination
        pageNumber={data.pageNumber}
        pageCount={Math.ceil(data.totalCount / ORDER_HISTORY_PAGE_SIZE)}
      />
    </>
  );
}
