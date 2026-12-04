import {
  Banner,
  Button,
  DelayedSkeleton,
  EmptyState,
  Skeleton,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  showErrorToast,
  showSuccessToast,
} from '@tedu-market/ui';
import { useCallback, useEffect, useState } from 'react';
import { useNavigate, useOutletContext } from 'react-router';
import { formatDateTime, formatPrice } from '../lib/courses/course-format';
import {
  approveRevenueShare,
  listPendingShares,
  type PendingSharePage,
} from '../lib/revenue-shares/revenue-share-api';
import type { AdminAppRole } from '../lib/sidebar-items';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải danh sách. Bạn thử lại sau ít phút.';
const ALREADY_APPROVED_MESSAGE = 'Khoản chia này đã được duyệt. Danh sách đã được làm mới.';
const APPROVE_ERROR_MESSAGE = 'Có sự cố khi duyệt Khoản chia. Bạn thử lại sau ít phút.';

type ListState =
  { kind: 'Loading' } | { kind: 'Error' } | { kind: 'Success'; page: PendingSharePage };

/** Màn hình Khoản chia chờ duyệt (FR-47): danh sách Khoản chia chờ duyệt, cũ nhất trước, nút Duyệt Khoản chia, chỉ Admin. */
export function PendingSharesPage() {
  const { role } = useOutletContext<{ role: AdminAppRole }>();
  const navigate = useNavigate();
  const [pageNumber, setPageNumber] = useState(1);
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<ListState>({ kind: 'Loading' });
  const [approvingId, setApprovingId] = useState<string | undefined>();

  useEffect(() => {
    if (role !== 'Admin') {
      return;
    }
    let isCancelled = false;
    void listPendingShares(pageNumber).then((result) => {
      if (isCancelled) {
        return;
      }
      if (result.isSuccess && result.value.items.length === 0 && pageNumber > 1) {
        // Hàng cuối của trang vừa được duyệt: lùi về trang trước thay vì hiện danh sách rỗng.
        setPageNumber(pageNumber - 1);
        return;
      }
      setState(result.isSuccess ? { kind: 'Success', page: result.value } : { kind: 'Error' });
    });
    return () => {
      isCancelled = true;
    };
  }, [role, pageNumber, reloadCount]);

  const reload = useCallback(() => {
    setState({ kind: 'Loading' });
    setReloadCount((count) => count + 1);
  }, []);

  const approve = async (revenueShareId: string) => {
    setApprovingId(revenueShareId);
    const result = await approveRevenueShare(revenueShareId);
    setApprovingId(undefined);
    if (result.isSuccess) {
      showSuccessToast('Đã duyệt Khoản chia');
      reload();
      return;
    }
    if (result.failure === 'AlreadyApproved') {
      showErrorToast(ALREADY_APPROVED_MESSAGE);
      reload();
      return;
    }
    showErrorToast(APPROVE_ERROR_MESSAGE);
  };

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
      return <EmptyState kind="NoData" message="Không có Khoản chia chờ duyệt" />;
    }
    const pageCount = Math.max(1, Math.ceil(page.totalCount / page.pageSize));
    return (
      <div className="flex flex-col gap-4">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Instructor</TableHead>
              <TableHead>Khóa học</TableHead>
              <TableHead>Mã đơn</TableHead>
              <TableHead>Số tiền</TableHead>
              <TableHead>Tỷ lệ chia</TableHead>
              <TableHead>Ghi nhận lúc</TableHead>
              <TableHead>
                <span className="sr-only">Thao tác</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {page.items.map((share) => (
              <TableRow key={share.revenueShareId}>
                <TableCell className="font-medium">{share.instructorDisplayName ?? '—'}</TableCell>
                <TableCell>{share.courseTitle}</TableCell>
                <TableCell>{share.orderCode}</TableCell>
                <TableCell>{formatPrice(share.amount)}</TableCell>
                <TableCell>{share.shareRate}%</TableCell>
                <TableCell>{formatDateTime(share.createdAt)}</TableCell>
                <TableCell>
                  <div className="flex justify-end">
                    <Button
                      aria-label={`Duyệt Khoản chia ${share.orderCode} của ${share.instructorDisplayName ?? 'Instructor'}`}
                      isLoading={approvingId === share.revenueShareId}
                      disabled={approvingId !== undefined}
                      onClick={() => void approve(share.revenueShareId)}
                    >
                      Duyệt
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
      <h1 className="text-2xl font-semibold text-text">Khoản chia chờ duyệt</h1>
      {renderBody()}
    </div>
  );
}
