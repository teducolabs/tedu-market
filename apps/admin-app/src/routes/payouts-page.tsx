import {
  Banner,
  Button,
  ConfirmDialog,
  DelayedSkeleton,
  EmptyState,
  FormField,
  Input,
  Select,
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
import {
  formatDateTime,
  formatPrice,
  groupPriceDigits,
  toPriceDigits,
} from '../lib/courses/course-format';
import {
  createPayout,
  listInstructorBalances,
  listPayouts,
  type InstructorBalance,
  type PayoutPage,
} from '../lib/revenue-shares/payout-api';
import type { AdminAppRole } from '../lib/sidebar-items';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải dữ liệu. Bạn thử lại sau ít phút.';
const CREATE_ERROR_MESSAGE = 'Có sự cố khi tạo Phiếu chi. Bạn thử lại sau ít phút.';
const EXCEEDS_BALANCE_MESSAGE = 'Số tiền vượt Số dư. Số dư đã được làm mới, bạn kiểm tra lại nhé.';
const NOT_FOUND_MESSAGE = 'Không tìm thấy Instructor này. Danh sách đã được làm mới.';
const ACCOUNTING_NOTE = 'Kế toán chuyển khoản ngoài hệ thống';
const UNNAMED_INSTRUCTOR = 'Chưa đặt tên';

type LoadState =
  | { kind: 'Loading' }
  | { kind: 'Error' }
  | { kind: 'Success'; balances: InstructorBalance[]; page: PayoutPage };

const nameOf = (instructor: { instructorDisplayName: string | null }) =>
  instructor.instructorDisplayName ?? UNNAMED_INSTRUCTOR;

/** Màn hình Phiếu chi (FR-48): chọn Instructor (hiện Số dư), nhập số tiền, modal xác nhận; danh sách Phiếu chi, chỉ Admin. */
export function PayoutsPage() {
  const { role } = useOutletContext<{ role: AdminAppRole }>();
  const navigate = useNavigate();
  const [pageNumber, setPageNumber] = useState(1);
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<LoadState>({ kind: 'Loading' });
  const [instructorProfileId, setInstructorProfileId] = useState('');
  const [amountDigits, setAmountDigits] = useState('');
  const [hasTriedSubmit, setHasTriedSubmit] = useState(false);
  const [isConfirming, setIsConfirming] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (role !== 'Admin') {
      return;
    }
    let isCancelled = false;
    void Promise.all([listInstructorBalances(), listPayouts(pageNumber)]).then(
      ([balances, payouts]) => {
        if (isCancelled) {
          return;
        }
        setState(
          balances.isSuccess && payouts.isSuccess
            ? { kind: 'Success', balances: balances.value, page: payouts.value }
            : { kind: 'Error' },
        );
      },
    );
    return () => {
      isCancelled = true;
    };
  }, [role, pageNumber, reloadCount]);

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
      ? state.balances.find((item) => item.instructorProfileId === instructorProfileId)
      : undefined;
  const amount = amountDigits === '' ? 0 : Number(amountDigits);

  const instructorError =
    hasTriedSubmit && selected === undefined ? 'Bạn cần chọn Instructor' : undefined;
  const getAmountError = (): string | undefined => {
    if (selected !== undefined && amount > selected.balance) {
      return `Số tiền vượt Số dư (${formatPrice(selected.balance)})`;
    }
    if (hasTriedSubmit && amount <= 0) {
      return 'Bạn cần nhập số tiền lớn hơn 0';
    }
    return undefined;
  };
  const amountError = getAmountError();

  const submit = () => {
    setHasTriedSubmit(true);
    if (selected === undefined || amount <= 0 || amount > selected.balance) {
      return;
    }
    setIsConfirming(true);
  };

  const confirm = async () => {
    if (selected === undefined) {
      return;
    }
    setIsSubmitting(true);
    const result = await createPayout(selected.instructorProfileId, amount);
    setIsSubmitting(false);
    setIsConfirming(false);
    if (result.isSuccess) {
      showSuccessToast('Đã tạo Phiếu chi');
      setState((current) =>
        current.kind === 'Success'
          ? {
              ...current,
              balances: current.balances.map((item) =>
                item.instructorProfileId === selected.instructorProfileId
                  ? { ...item, balance: result.balance }
                  : item,
              ),
            }
          : current,
      );
      setAmountDigits('');
      setHasTriedSubmit(false);
      setPageNumber(1);
      reload();
      return;
    }
    if (result.failure === 'ExceedsBalance' || result.failure === 'NotFound') {
      showErrorToast(result.failure === 'NotFound' ? NOT_FOUND_MESSAGE : EXCEEDS_BALANCE_MESSAGE);
      reload();
      return;
    }
    showErrorToast(CREATE_ERROR_MESSAGE);
  };

  const renderForm = (balances: InstructorBalance[]) => (
    <form
      className="flex max-w-xl flex-col gap-4 rounded-lg border border-border bg-card p-4"
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        submit();
      }}
    >
      <FormField label="Instructor" isRequired error={instructorError}>
        {(control) => (
          <Select
            {...control}
            value={instructorProfileId}
            onChange={(event) => {
              setInstructorProfileId(event.target.value);
            }}
          >
            <option value="">Chọn Instructor</option>
            {balances.map((item) => (
              <option key={item.instructorProfileId} value={item.instructorProfileId}>
                {nameOf(item)} — Số dư {formatPrice(item.balance)}
              </option>
            ))}
          </Select>
        )}
      </FormField>
      {selected === undefined ? null : (
        <p className="text-sm text-text-muted">Số dư: {formatPrice(selected.balance)}</p>
      )}
      <FormField label="Số tiền (₫)" isRequired error={amountError} hint={ACCOUNTING_NOTE}>
        {(control) => (
          <Input
            {...control}
            inputMode="numeric"
            autoComplete="off"
            value={groupPriceDigits(amountDigits)}
            onChange={(event) => {
              setAmountDigits(toPriceDigits(event.target.value));
            }}
          />
        )}
      </FormField>
      <div>
        <Button type="submit">Tạo phiếu chi</Button>
      </div>
    </form>
  );

  const renderList = (page: PayoutPage) => {
    if (page.items.length === 0) {
      return <EmptyState kind="NoData" message="Chưa có Phiếu chi nào" />;
    }
    const pageCount = Math.max(1, Math.ceil(page.totalCount / page.pageSize));
    return (
      <div className="flex flex-col gap-4">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Instructor</TableHead>
              <TableHead>Số tiền</TableHead>
              <TableHead>Tạo lúc</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {page.items.map((payout) => (
              <TableRow key={payout.payoutId}>
                <TableCell className="font-medium">{nameOf(payout)}</TableCell>
                <TableCell>{formatPrice(payout.amount)}</TableCell>
                <TableCell>{formatDateTime(payout.createdAt)}</TableCell>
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
            <Button
              tone="secondary"
              onClick={() => {
                setState({ kind: 'Loading' });
                reload();
              }}
            >
              Thử lại
            </Button>
          </div>
        </div>
      );
    }
    return (
      <div className="flex flex-col gap-8">
        {renderForm(state.balances)}
        <section className="flex flex-col gap-3">
          <h2 className="text-xl font-semibold text-text">Danh sách Phiếu chi</h2>
          {renderList(state.page)}
        </section>
      </div>
    );
  };

  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-semibold text-text">Phiếu chi</h1>
      {renderBody()}
      <ConfirmDialog
        isOpen={isConfirming}
        onOpenChange={setIsConfirming}
        title="Tạo Phiếu chi này?"
        description={
          selected === undefined
            ? ''
            : `Phiếu chi ${formatPrice(amount)} cho ${nameOf(selected)} sẽ trừ vào Số dư (còn ${formatPrice(selected.balance - amount)}). ${ACCOUNTING_NOTE}; hệ thống không xác nhận việc chuyển khoản và không hoàn tác được.`
        }
        confirmLabel="Tạo phiếu chi"
        isSubmitting={isSubmitting}
        onConfirm={() => void confirm()}
      />
    </div>
  );
}
