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
import { Link } from 'react-router';
import { CourseReviewActions } from '../components/course-review-actions';
import { formatDateTime, formatPrice } from '../lib/courses/course-format';
import { listManagedCourses, type CoursePage } from '../lib/courses/course-api';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải danh sách. Bạn thử lại sau ít phút.';

type ListState = { kind: 'Loading' } | { kind: 'Error' } | { kind: 'Success'; page: CoursePage };

/** Màn hình Duyệt khóa học (FR-36, FR-49): hàng đợi khóa Chờ duyệt (khóa học), chỉ Admin. */
export function CourseApprovalsPage() {
  const [pageNumber, setPageNumber] = useState(1);
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<ListState>({ kind: 'Loading' });

  useEffect(() => {
    let isCancelled = false;
    void listManagedCourses({
      pageNumber,
      status: 'PendingApproval',
      searchText: '',
      // Cập nhật cũ nhất trước: Gửi duyệt/Gửi lại làm đổi `updatedAt`, nên khóa chờ lâu nhất lên đầu.
      sort: { column: 'updatedAt', direction: 'asc' },
    }).then((result) => {
      if (isCancelled) {
        return;
      }
      if (result.isSuccess && result.value.items.length === 0 && pageNumber > 1) {
        // Hàng cuối của trang vừa được xử lý: lùi về trang trước thay vì hiện hàng đợi rỗng.
        setPageNumber(pageNumber - 1);
        return;
      }
      setState(result.isSuccess ? { kind: 'Success', page: result.value } : { kind: 'Error' });
    });
    return () => {
      isCancelled = true;
    };
  }, [pageNumber, reloadCount]);

  const reload = useCallback(() => {
    setState({ kind: 'Loading' });
    setReloadCount((count) => count + 1);
  }, []);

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
      return <EmptyState kind="NoData" message="Không có khóa nào đang chờ duyệt" />;
    }
    const pageCount = Math.max(1, Math.ceil(page.totalCount / page.pageSize));
    return (
      <div className="flex flex-col gap-4">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Tiêu đề</TableHead>
              <TableHead>Instructor</TableHead>
              <TableHead>Category</TableHead>
              <TableHead>Giá</TableHead>
              <TableHead>Cập nhật</TableHead>
              <TableHead>
                <span className="sr-only">Thao tác</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {page.items.map((course) => (
              <TableRow key={course.courseId}>
                <TableCell>
                  <Link
                    className="font-medium text-primary underline"
                    to={`/course-approvals/${course.courseId}`}
                  >
                    {course.title}
                  </Link>
                </TableCell>
                <TableCell>{course.instructorDisplayName ?? '—'}</TableCell>
                <TableCell>{course.categoryName}</TableCell>
                <TableCell>{formatPrice(course.price)}</TableCell>
                <TableCell>{formatDateTime(course.updatedAt)}</TableCell>
                <TableCell>
                  <div className="flex justify-end gap-2">
                    <CourseReviewActions
                      courseId={course.courseId}
                      title={course.title}
                      onProcessed={reload}
                    />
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
      <h1 className="text-2xl font-semibold text-text">Duyệt khóa học</h1>
      {renderBody()}
    </div>
  );
}
