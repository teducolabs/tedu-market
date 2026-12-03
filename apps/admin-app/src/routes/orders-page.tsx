import {
  Banner,
  Button,
  ConfirmDialog,
  DelayedSkeleton,
  EmptyState,
  FormField,
  Select,
  Skeleton,
  StatusBadge,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  getStatusBadgeLabel,
  showErrorToast,
  showSuccessToast,
} from '@tedu-market/ui';
import { useCallback, useEffect, useState } from 'react';
import { useNavigate, useOutletContext } from 'react-router';
import { formatDateTime, formatPrice } from '../lib/courses/course-format';
import {
  listManagedOrders,
  resolveOrder,
  type ManagedOrder,
  type ManagedOrderPage,
  type OrderStatus,
  type ResolutionStatus,
} from '../lib/orders/order-api';
import type { AdminAppRole } from '../lib/sidebar-items';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải danh sách. Bạn thử lại sau ít phút.';
export const ORDER_CHANGED_MESSAGE = 'Đơn vừa được cập nhật, vui lòng xem lại';
const RESOLVE_ERROR_MESSAGE = 'Không thể chuyển trạng thái Đơn. Bạn thử lại sau ít phút.';

const STATUS_OPTIONS: OrderStatus[] = ['New', 'OnHold', 'Paid', 'Cancelled', 'Expired'];

/** Hệ quả nêu trong modal trước khi chuyển trạng thái (ux.md, luồng Admin Xử lý đơn). */
const CONSEQUENCES: Record<ResolutionStatus, { title: string; description: string }> = {
  Paid: {
    title: 'Chuyển sang Đã thanh toán?',
    description:
      'Học viên sẽ có Enrollment cho các khóa trong Đơn và hệ thống ghi nhận Khoản chia cho Instructor.',
  },
  Cancelled: {
    title: 'Chuyển sang Đã hủy?',
    description:
      'Nếu Học viên đã có Enrollment từ Đơn này, quyền học của các khóa trong Đơn bị thu hồi.',
  },
};

type ListState =
  { kind: 'Loading' } | { kind: 'Error' } | { kind: 'Success'; page: ManagedOrderPage };

function describeDiscrepancy(amount: number): string {
  return amount > 0 ? `Thừa ${formatPrice(amount)}` : `Thiếu ${formatPrice(Math.abs(amount))}`;
}

function OrderDetail({
  order,
  onResolve,
  onClose,
}: {
  order: ManagedOrder;
  onResolve: (status: ResolutionStatus) => void;
  onClose: () => void;
}) {
  return (
    <section
      aria-label={`Chi tiết Đơn ${order.orderCode}`}
      className="flex flex-col gap-4 rounded-lg border border-border bg-card p-4"
    >
      <div className="flex items-center justify-between gap-3">
        <h2 className="flex items-center gap-2 text-lg font-semibold text-text">
          Đơn {order.orderCode}
          <StatusBadge status={order.status} />
        </h2>
        <Button tone="secondary" onClick={onClose}>
          Đóng
        </Button>
      </div>
      <dl className="grid gap-2 text-sm sm:grid-cols-2">
        <div>
          <dt className="text-text-muted">Mã đơn</dt>
          <dd className="text-text">{order.orderCode}</dd>
        </div>
        <div>
          <dt className="text-text-muted">Học viên</dt>
          <dd className="text-text">{order.studentEmail ?? '—'}</dd>
        </div>
        <div>
          <dt className="text-text-muted">Nội dung chuyển khoản</dt>
          <dd className="text-text">{order.transferContent}</dd>
        </div>
        <div>
          <dt className="text-text-muted">Ngày tạo</dt>
          <dd className="text-text">{formatDateTime(order.createdAt)}</dd>
        </div>
        <div>
          <dt className="text-text-muted">Hạn thanh toán</dt>
          <dd className="text-text">{formatDateTime(order.expiresAt)}</dd>
        </div>
        <div>
          <dt className="text-text-muted">Coupon</dt>
          <dd className="text-text">{order.couponCode ?? '—'}</dd>
        </div>
      </dl>
      <div className="flex flex-col gap-2">
        <h3 className="text-sm font-medium text-text">Khóa học</h3>
        <ul className="flex flex-col gap-1 text-sm text-text">
          {order.items.map((item) => (
            <li key={item.courseId} className="flex justify-between gap-3">
              <span>{item.courseTitle}</span>
              <span>{formatPrice(item.finalPrice)}</span>
            </li>
          ))}
        </ul>
        <p className="flex justify-between gap-3 text-sm font-medium text-text">
          <span>Giá cuối</span>
          <span>{formatPrice(order.finalPrice)}</span>
        </p>
      </div>
      <div className="flex flex-col gap-2">
        <h3 className="text-sm font-medium text-text">Chênh lệch tiền</h3>
        {order.amountDiscrepancies.length === 0 ? (
          <p className="text-sm text-text-muted">Không có chênh lệch tiền.</p>
        ) : (
          <ul className="flex flex-col gap-1 text-sm text-text">
            {order.amountDiscrepancies.map((item) => (
              <li key={item.recordedAt}>
                {describeDiscrepancy(item.amount)} (cần {formatPrice(item.expectedAmount)}, nhận{' '}
                {formatPrice(item.receivedAmount)}) · {formatDateTime(item.recordedAt)}
              </li>
            ))}
          </ul>
        )}
      </div>
      <div className="flex flex-wrap gap-3">
        <Button
          disabled={order.status === 'Paid'}
          onClick={() => {
            onResolve('Paid');
          }}
        >
          Chuyển sang Đã thanh toán
        </Button>
        <Button
          tone="danger"
          disabled={order.status === 'Cancelled'}
          onClick={() => {
            onResolve('Cancelled');
          }}
        >
          Chuyển sang Đã hủy
        </Button>
      </div>
    </section>
  );
}

/** Màn hình Đơn của Admin (FR-24, FR-33): bảng có lọc, chi tiết, Xử lý đơn kèm modal nêu hệ quả. */
export function OrdersPage() {
  const navigate = useNavigate();
  const { role } = useOutletContext<{ role: AdminAppRole }>();
  const [pageNumber, setPageNumber] = useState(1);
  const [status, setStatus] = useState<OrderStatus | ''>('');
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<ListState>({ kind: 'Loading' });
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [pendingStatus, setPendingStatus] = useState<ResolutionStatus | null>(null);
  const [isResolving, setIsResolving] = useState(false);

  useEffect(() => {
    if (role !== 'Admin') {
      return;
    }
    let isCancelled = false;
    setState({ kind: 'Loading' });
    void listManagedOrders(pageNumber, status === '' ? null : status).then((result) => {
      if (!isCancelled) {
        setState(result.isSuccess ? { kind: 'Success', page: result.value } : { kind: 'Error' });
      }
    });
    return () => {
      isCancelled = true;
    };
  }, [role, pageNumber, status, reloadCount]);

  const reload = useCallback(() => {
    setReloadCount((count) => count + 1);
  }, []);

  if (role !== 'Admin') {
    return (
      <EmptyState
        kind="NoPermission"
        message="Bạn không có quyền vào mục này."
        actionLabel="Quay lại"
        onAction={() => void navigate(-1)}
      />
    );
  }

  const selected =
    state.kind === 'Success'
      ? (state.page.items.find((order) => order.orderId === selectedId) ?? null)
      : null;

  const confirmResolve = async () => {
    if (selected === null || pendingStatus === null) {
      return;
    }
    setIsResolving(true);
    const result = await resolveOrder(selected.orderId, pendingStatus);
    setIsResolving(false);
    if (result.isSuccess) {
      showSuccessToast(`Đơn đã chuyển sang ${getStatusBadgeLabel(pendingStatus)}`);
    } else if (result.failure === 'Changed') {
      showErrorToast(ORDER_CHANGED_MESSAGE);
    } else {
      showErrorToast(RESOLVE_ERROR_MESSAGE);
    }
    setPendingStatus(null);
    if (result.isSuccess || result.failure === 'Changed') {
      reload();
    }
  };

  const renderBody = () => {
    if (state.kind === 'Loading') {
      return (
        <DelayedSkeleton>
          <div className="flex flex-col gap-2">
            <Skeleton className="h-10" />
            <Skeleton className="h-10" />
            <Skeleton className="h-10" />
          </div>
        </DelayedSkeleton>
      );
    }
    if (state.kind === 'Error') {
      return (
        <div className="flex flex-col gap-3">
          <Banner tone="error">{LOAD_ERROR_MESSAGE}</Banner>
          <div>
            <Button tone="secondary" onClick={reload}>
              Thử lại
            </Button>
          </div>
        </div>
      );
    }
    const { page } = state;
    if (page.items.length === 0) {
      return status === '' ? (
        <EmptyState kind="NoData" message="Chưa có đơn nào" />
      ) : (
        <EmptyState kind="NoResults" message="Không có đơn ở trạng thái này" />
      );
    }
    const pageCount = Math.max(1, Math.ceil(page.totalCount / page.pageSize));
    return (
      <div className="flex flex-col gap-4">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Mã đơn</TableHead>
              <TableHead>Học viên</TableHead>
              <TableHead>Khóa học</TableHead>
              <TableHead>Giá cuối</TableHead>
              <TableHead>Trạng thái</TableHead>
              <TableHead>Ngày tạo</TableHead>
              <TableHead>
                <span className="sr-only">Thao tác</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {page.items.map((order) => (
              <TableRow key={order.orderId}>
                <TableCell>{order.orderCode}</TableCell>
                <TableCell>{order.studentEmail ?? '—'}</TableCell>
                <TableCell>{order.items.map((item) => item.courseTitle).join(', ')}</TableCell>
                <TableCell>{formatPrice(order.finalPrice)}</TableCell>
                <TableCell>
                  <StatusBadge status={order.status} />
                </TableCell>
                <TableCell>{formatDateTime(order.createdAt)}</TableCell>
                <TableCell>
                  <div className="flex justify-end">
                    <Button
                      tone="secondary"
                      aria-label={`Xem Đơn ${order.orderCode}`}
                      onClick={() => {
                        setSelectedId(order.orderId);
                      }}
                    >
                      Xem
                    </Button>
                  </div>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
        <div className="flex items-center justify-between text-sm text-text-muted">
          <span>
            Trang {page.pageNumber}/{pageCount}
          </span>
          <div className="flex gap-2">
            <Button
              tone="secondary"
              disabled={page.pageNumber <= 1}
              onClick={() => {
                setPageNumber(page.pageNumber - 1);
              }}
            >
              Trang trước
            </Button>
            <Button
              tone="secondary"
              disabled={page.pageNumber >= pageCount}
              onClick={() => {
                setPageNumber(page.pageNumber + 1);
              }}
            >
              Trang sau
            </Button>
          </div>
        </div>
      </div>
    );
  };

  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-semibold text-text">Đơn</h1>
      <FormField label="Trạng thái">
        {(control) => (
          <Select
            {...control}
            className="w-48"
            value={status}
            onChange={(event) => {
              setPageNumber(1);
              setSelectedId(null);
              setStatus(event.target.value as OrderStatus | '');
            }}
          >
            <option value="">Tất cả</option>
            {STATUS_OPTIONS.map((option) => (
              <option key={option} value={option}>
                {getStatusBadgeLabel(option)}
              </option>
            ))}
          </Select>
        )}
      </FormField>
      {selected === null ? null : (
        <OrderDetail
          order={selected}
          onResolve={setPendingStatus}
          onClose={() => {
            setSelectedId(null);
          }}
        />
      )}
      {renderBody()}
      <ConfirmDialog
        isOpen={pendingStatus !== null}
        onOpenChange={(isOpen) => {
          if (!isOpen) {
            setPendingStatus(null);
          }
        }}
        title={pendingStatus === null ? '' : CONSEQUENCES[pendingStatus].title}
        description={pendingStatus === null ? '' : CONSEQUENCES[pendingStatus].description}
        confirmLabel={
          pendingStatus === null ? '' : `Chuyển sang ${getStatusBadgeLabel(pendingStatus)}`
        }
        isDangerous={pendingStatus === 'Cancelled'}
        isSubmitting={isResolving}
        onConfirm={() => {
          void confirmResolve();
        }}
      />
    </div>
  );
}
