import { DelayedSkeleton, Skeleton } from '@tedu-market/ui';

export default function CartLoading() {
  return (
    <section aria-label="Giỏ hàng" className="flex flex-col gap-6">
      <DelayedSkeleton label="Đang tải Giỏ hàng…">
        <div className="grid gap-8 lg:grid-cols-3">
          <div className="flex flex-col gap-4 lg:col-span-2">
            <Skeleton className="h-24 w-full" />
            <Skeleton className="h-24 w-full" />
          </div>
          <Skeleton className="h-48 w-full" />
        </div>
      </DelayedSkeleton>
    </section>
  );
}
