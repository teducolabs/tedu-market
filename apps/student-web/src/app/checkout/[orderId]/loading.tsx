import { DelayedSkeleton, Skeleton } from '@tedu-market/ui';

/** QR dùng skeleton vuông cùng kích thước (ux.md mục 3, Loading). */
export default function PaymentLoading() {
  return (
    <DelayedSkeleton>
      <div className="flex flex-col gap-6">
        <Skeleton className="h-9 w-40" />
        <div className="grid gap-8 md:grid-cols-2">
          <Skeleton className="aspect-square w-full max-w-[280px]" />
          <div className="flex flex-col gap-4">
            <Skeleton className="h-12 w-48" />
            <Skeleton className="h-12 w-64" />
            <Skeleton className="h-12 w-40" />
          </div>
        </div>
      </div>
    </DelayedSkeleton>
  );
}
