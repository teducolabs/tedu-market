import { DelayedSkeleton, Skeleton } from '@tedu-market/ui';

/** Skeleton khối thông tin Chi tiết khóa học, cùng bố cục với trang thật (ux.md mục 3, 5). */
export function CourseDetailSkeleton() {
  return (
    <DelayedSkeleton label="Đang tải khóa học…">
      <div className="grid gap-8 lg:grid-cols-3">
        <div className="flex flex-col gap-6 lg:col-span-2">
          <Skeleton className="h-4 w-1/4" />
          <Skeleton className="h-9 w-3/4" />
          <Skeleton className="aspect-video w-full" />
          <Skeleton className="h-24 w-full" />
        </div>
        <Skeleton className="h-32 w-full" />
      </div>
    </DelayedSkeleton>
  );
}
