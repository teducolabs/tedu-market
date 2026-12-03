import { DelayedSkeleton, Skeleton } from '@tedu-market/ui';

export default function OrderHistoryLoading() {
  return (
    <section aria-label="Lịch sử đơn" className="flex flex-col gap-6">
      <DelayedSkeleton label="Đang tải Lịch sử đơn…">
        <div className="flex flex-col gap-4">
          <Skeleton className="h-24 w-full" />
          <Skeleton className="h-24 w-full" />
          <Skeleton className="h-24 w-full" />
        </div>
      </DelayedSkeleton>
    </section>
  );
}
