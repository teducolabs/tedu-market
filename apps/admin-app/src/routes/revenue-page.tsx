import {
  Banner,
  Button,
  DelayedSkeleton,
  EmptyState,
  FormField,
  Input,
  Skeleton,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@tedu-market/ui';
import { useEffect, useState } from 'react';
import { useOutletContext } from 'react-router';
import { formatPrice } from '../lib/courses/course-format';
import { getRevenueDashboard, type RevenueDashboard } from '../lib/revenue-shares/revenue-api';
import type { AdminAppRole } from '../lib/sidebar-items';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải dữ liệu. Bạn thử lại sau ít phút.';
const RANGE_ERROR_MESSAGE = 'Đến ngày phải cùng hoặc sau Từ ngày';
const UNNAMED_INSTRUCTOR = 'Chưa đặt tên';

type LoadState =
  { kind: 'Loading' } | { kind: 'Error' } | { kind: 'Success'; dashboard: RevenueDashboard };

/** Màn hình Doanh thu (FR-25): Admin thấy bảng mọi Instructor, Instructor chỉ thấy dòng của mình kèm Khoản chia và Số dư. */
export function RevenuePage() {
  const { role } = useOutletContext<{ role: AdminAppRole }>();
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<LoadState>({ kind: 'Loading' });

  const isRangeInvalid = fromDate !== '' && toDate !== '' && toDate < fromDate;

  useEffect(() => {
    if (isRangeInvalid) {
      return;
    }
    let isCancelled = false;
    void getRevenueDashboard(fromDate, toDate).then((result) => {
      if (!isCancelled) {
        setState(
          result.isSuccess ? { kind: 'Success', dashboard: result.value } : { kind: 'Error' },
        );
      }
    });
    return () => {
      isCancelled = true;
    };
  }, [fromDate, toDate, isRangeInvalid, reloadCount]);

  const renderFilters = () => (
    <form
      className="flex flex-wrap items-start gap-4"
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
      }}
    >
      <FormField label="Từ ngày">
        {(control) => (
          <Input
            {...control}
            type="date"
            value={fromDate}
            max={toDate === '' ? undefined : toDate}
            onChange={(event) => {
              setState({ kind: 'Loading' });
              setFromDate(event.target.value);
            }}
          />
        )}
      </FormField>
      <FormField label="Đến ngày" error={isRangeInvalid ? RANGE_ERROR_MESSAGE : undefined}>
        {(control) => (
          <Input
            {...control}
            type="date"
            value={toDate}
            min={fromDate === '' ? undefined : fromDate}
            onChange={(event) => {
              setState({ kind: 'Loading' });
              setToDate(event.target.value);
            }}
          />
        )}
      </FormField>
      {fromDate === '' && toDate === '' ? null : (
        <div className="self-end">
          <Button
            tone="secondary"
            onClick={() => {
              setState({ kind: 'Loading' });
              setFromDate('');
              setToDate('');
            }}
          >
            Xóa bộ lọc
          </Button>
        </div>
      )}
    </form>
  );

  const renderTable = (dashboard: RevenueDashboard) => {
    if (dashboard.items.length === 0) {
      return <EmptyState kind="NoData" message="Chưa có Doanh thu nào" />;
    }
    const sumOf = (key: 'orderCount' | 'shareAmount' | 'balance') =>
      dashboard.items.reduce((sum, item) => sum + item[key], 0);
    return (
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Instructor</TableHead>
            <TableHead>Số Đơn</TableHead>
            <TableHead>Doanh thu</TableHead>
            <TableHead>Khoản chia</TableHead>
            <TableHead>Số dư</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {dashboard.items.map((item) => (
            <TableRow key={item.instructorProfileId}>
              <TableCell className="font-medium">
                {item.instructorDisplayName ?? UNNAMED_INSTRUCTOR}
              </TableCell>
              <TableCell>{item.orderCount}</TableCell>
              <TableCell>{formatPrice(item.revenue)}</TableCell>
              <TableCell>{formatPrice(item.shareAmount)}</TableCell>
              <TableCell>{formatPrice(item.balance)}</TableCell>
            </TableRow>
          ))}
          {role === 'Admin' ? (
            <TableRow className="bg-secondary-tint font-medium">
              <TableCell>Tổng</TableCell>
              <TableCell>{sumOf('orderCount')}</TableCell>
              <TableCell>{formatPrice(dashboard.totalRevenue)}</TableCell>
              <TableCell>{formatPrice(sumOf('shareAmount'))}</TableCell>
              <TableCell>{formatPrice(sumOf('balance'))}</TableCell>
            </TableRow>
          ) : null}
        </TableBody>
      </Table>
    );
  };

  const renderBody = () => {
    if (isRangeInvalid) {
      return null;
    }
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
            <Button
              tone="secondary"
              onClick={() => {
                setState({ kind: 'Loading' });
                setReloadCount((count) => count + 1);
              }}
            >
              Thử lại
            </Button>
          </div>
        </div>
      );
    }
    return (
      <div className="flex flex-col gap-3">
        {renderTable(state.dashboard)}
        <p className="text-sm text-text-muted">
          Doanh thu và Khoản chia tính theo Đơn Đã thanh toán trong khoảng chọn; Số dư là số hiện
          tại.
        </p>
      </div>
    );
  };

  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-semibold text-text">Doanh thu</h1>
      {renderFilters()}
      {renderBody()}
    </div>
  );
}
