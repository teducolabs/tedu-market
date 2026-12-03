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
} from '@tedu-market/ui';
import { useCallback, useEffect, useState } from 'react';
import { useNavigate, useOutletContext } from 'react-router';
import { formatDateTime } from '../lib/courses/course-format';
import type { AdminAppRole } from '../lib/sidebar-items';
import {
  listVideoErrorReports,
  type VideoErrorReportPage,
  type VideoProcessingStatus,
} from '../lib/video-error-reports/video-error-report-api';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải danh sách. Bạn thử lại sau ít phút.';

const VIDEO_STATUS_LABELS: Record<VideoProcessingStatus, string> = {
  Processing: 'Đang xử lý',
  Ready: 'Sẵn sàng',
  Failed: 'Lỗi',
};

type ListState =
  { kind: 'Loading' } | { kind: 'Error' } | { kind: 'Success'; page: VideoErrorReportPage };

/** Màn hình Báo lỗi video (FR-50): Báo lỗi video của Học viên kèm Bài học liên quan, mới nhất trước, chỉ Admin. */
export function VideoErrorReportsPage() {
  const { role } = useOutletContext<{ role: AdminAppRole }>();
  const navigate = useNavigate();
  const [pageNumber, setPageNumber] = useState(1);
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<ListState>({ kind: 'Loading' });

  useEffect(() => {
    if (role !== 'Admin') {
      return;
    }
    let isCancelled = false;
    void listVideoErrorReports(pageNumber).then((result) => {
      if (!isCancelled) {
        setState(result.isSuccess ? { kind: 'Success', page: result.value } : { kind: 'Error' });
      }
    });
    return () => {
      isCancelled = true;
    };
  }, [role, pageNumber, reloadCount]);

  const reload = useCallback(() => {
    setState({ kind: 'Loading' });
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
      return <EmptyState kind="NoData" message="Chưa có báo lỗi video nào" />;
    }
    const pageCount = Math.max(1, Math.ceil(page.totalCount / page.pageSize));
    return (
      <div className="flex flex-col gap-4">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Bài học</TableHead>
              <TableHead>Khóa học</TableHead>
              <TableHead>Học viên</TableHead>
              <TableHead>Trạng thái video</TableHead>
              <TableHead>Gửi lúc</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {page.items.map((report) => (
              <TableRow key={report.videoErrorReportId}>
                <TableCell className="font-medium">{report.lessonTitle}</TableCell>
                <TableCell>{report.courseTitle}</TableCell>
                <TableCell>{report.studentEmail ?? '—'}</TableCell>
                <TableCell>
                  {report.videoProcessingStatus === null
                    ? 'Chưa có video'
                    : VIDEO_STATUS_LABELS[report.videoProcessingStatus]}
                </TableCell>
                <TableCell>{formatDateTime(report.createdAt)}</TableCell>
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
      <h1 className="text-2xl font-semibold text-text">Báo lỗi video</h1>
      {renderBody()}
    </div>
  );
}
