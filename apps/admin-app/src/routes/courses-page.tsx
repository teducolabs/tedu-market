import {
  Banner,
  Button,
  DelayedSkeleton,
  EmptyState,
  FormField,
  Input,
  Select,
  Skeleton,
  StatusBadge,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@tedu-market/ui';
import { ArrowDown, ArrowUp, ArrowUpDown } from 'lucide-react';
import { useCallback, useEffect, useState, type SyntheticEvent } from 'react';
import { useNavigate, useOutletContext } from 'react-router';
import { formatDateTime, formatPrice } from '../lib/courses/course-format';
import {
  listManagedCourses,
  type CoursePage,
  type CourseSort,
  type CourseSortColumn,
  type CourseStatus,
} from '../lib/courses/course-api';
import type { AdminAppRole } from '../lib/sidebar-items';

const STATUS_OPTIONS: { value: CourseStatus; label: string }[] = [
  { value: 'Draft', label: 'Chưa đăng' },
  { value: 'PendingApproval', label: 'Chờ duyệt' },
  { value: 'Published', label: 'Đã đăng' },
  { value: 'Rejected', label: 'Bị từ chối' },
];

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải danh sách. Bạn thử lại sau ít phút.';

type ListState = { kind: 'Loading' } | { kind: 'Error' } | { kind: 'Success'; page: CoursePage };

/** Màn hình Khóa học (FR-19, FR-22): Admin thấy mọi khóa, Instructor chỉ khóa của mình, mọi trạng thái. */
export function CoursesPage() {
  const navigate = useNavigate();
  const { role } = useOutletContext<{ role: AdminAppRole }>();
  const [pageNumber, setPageNumber] = useState(1);
  const [status, setStatus] = useState<CourseStatus | ''>('');
  const [searchInput, setSearchInput] = useState('');
  const [searchText, setSearchText] = useState('');
  const [sort, setSort] = useState<CourseSort | null>(null);
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<ListState>({ kind: 'Loading' });

  useEffect(() => {
    let isCancelled = false;
    setState({ kind: 'Loading' });
    void listManagedCourses({
      pageNumber,
      status: status === '' ? null : status,
      searchText,
      sort,
    }).then((result) => {
      if (!isCancelled) {
        setState(result.isSuccess ? { kind: 'Success', page: result.value } : { kind: 'Error' });
      }
    });
    return () => {
      isCancelled = true;
    };
  }, [pageNumber, status, searchText, sort, reloadCount]);

  const reload = useCallback(() => {
    setReloadCount((count) => count + 1);
  }, []);

  const hasFilter = status !== '' || searchText !== '';

  const applySearch = (event: SyntheticEvent<HTMLFormElement>) => {
    event.preventDefault();
    setPageNumber(1);
    setSearchText(searchInput.trim());
  };

  const clearFilters = () => {
    setPageNumber(1);
    setStatus('');
    setSearchInput('');
    setSearchText('');
  };

  /** Bấm cột: tăng dần → giảm dần → về thứ tự mặc định (mới tạo trước). */
  const toggleSort = (column: CourseSortColumn) => {
    setPageNumber(1);
    setSort((current) => {
      if (current?.column !== column) {
        return { column, direction: 'asc' };
      }
      return current.direction === 'asc' ? { column, direction: 'desc' } : null;
    });
  };

  const renderSortableHead = (column: CourseSortColumn, label: string) => {
    const direction = sort?.column === column ? sort.direction : null;
    const Icon = direction === null ? ArrowUpDown : direction === 'asc' ? ArrowUp : ArrowDown;
    return (
      <TableHead
        aria-sort={direction === null ? 'none' : direction === 'asc' ? 'ascending' : 'descending'}
      >
        <button
          type="button"
          className="inline-flex items-center gap-1 font-medium"
          onClick={() => {
            toggleSort(column);
          }}
        >
          {label}
          <Icon aria-hidden className="size-4" />
        </button>
      </TableHead>
    );
  };

  const goToCreate = () => void navigate('/courses/new');
  const isAdmin = role === 'Admin';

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
    if (page.items.length === 0 && hasFilter) {
      return (
        <EmptyState
          kind="NoResults"
          message="Không có khóa học nào khớp bộ lọc."
          actionLabel="Xóa bộ lọc"
          onAction={clearFilters}
        />
      );
    }
    if (page.items.length === 0) {
      return (
        <EmptyState
          kind="NoData"
          message="Bạn chưa có khóa học nào"
          actionLabel="Tạo khóa học"
          onAction={goToCreate}
        />
      );
    }
    const pageCount = Math.max(1, Math.ceil(page.totalCount / page.pageSize));
    return (
      <div className="flex flex-col gap-4">
        <Table>
          <TableHeader>
            <TableRow>
              {renderSortableHead('title', 'Tiêu đề')}
              {isAdmin ? <TableHead>Instructor</TableHead> : null}
              <TableHead>Category</TableHead>
              {renderSortableHead('price', 'Giá')}
              {renderSortableHead('status', 'Trạng thái')}
              {renderSortableHead('updatedAt', 'Cập nhật')}
              <TableHead>
                <span className="sr-only">Thao tác</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {page.items.map((course) => (
              <TableRow key={course.courseId}>
                <TableCell>{course.title}</TableCell>
                {isAdmin ? <TableCell>{course.instructorDisplayName ?? '—'}</TableCell> : null}
                <TableCell>{course.categoryName}</TableCell>
                <TableCell>{formatPrice(course.price)}</TableCell>
                <TableCell>
                  <StatusBadge status={course.status} />
                </TableCell>
                <TableCell>{formatDateTime(course.updatedAt)}</TableCell>
                <TableCell>
                  <div className="flex justify-end gap-2">
                    <Button
                      tone="secondary"
                      aria-label={`Bài học của Khóa học ${course.title}`}
                      onClick={() => void navigate(`/courses/${course.courseId}/lessons`)}
                    >
                      Bài học
                    </Button>
                    <Button
                      tone="secondary"
                      aria-label={`Sửa Khóa học ${course.title}`}
                      onClick={() => void navigate(`/courses/${course.courseId}`)}
                    >
                      Sửa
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
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-semibold text-text">Khóa học</h1>
        <Button onClick={goToCreate}>Tạo khóa học</Button>
      </div>
      <form
        role="search"
        aria-label="Tìm và lọc Khóa học"
        onSubmit={applySearch}
        className="flex flex-wrap items-end gap-3"
      >
        <FormField label="Tiêu đề khóa học">
          {(control) => (
            <Input
              {...control}
              type="search"
              className="w-64"
              maxLength={200}
              value={searchInput}
              onChange={(event) => {
                setSearchInput(event.target.value);
              }}
            />
          )}
        </FormField>
        <FormField label="Trạng thái">
          {(control) => (
            <Select
              {...control}
              className="w-48"
              value={status}
              onChange={(event) => {
                setPageNumber(1);
                setStatus(event.target.value as CourseStatus | '');
              }}
            >
              <option value="">Tất cả</option>
              {STATUS_OPTIONS.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </Select>
          )}
        </FormField>
        <Button type="submit" tone="secondary">
          Tìm
        </Button>
        {hasFilter ? (
          <Button tone="secondary" onClick={clearFilters}>
            Xóa bộ lọc
          </Button>
        ) : null}
      </form>
      {renderBody()}
    </div>
  );
}
