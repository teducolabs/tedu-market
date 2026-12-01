import { DelayedSkeleton, Skeleton } from '@tedu-market/ui';

/** Skeleton lưới thẻ khóa, cùng bố cục với lưới thật (ux.md mục 3, 5). */
export function CourseListSkeleton({ count = 8 }: { count?: number }) {
  return (
    <DelayedSkeleton label="Đang tải danh sách khóa học…">
      <ul className="grid gap-6 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4">
        {Array.from({ length: count }, (_, index) => (
          <li key={index} className="overflow-hidden rounded-lg border border-border bg-card">
            <Skeleton className="aspect-video w-full rounded-none" />
            <div className="flex flex-col gap-3 p-4">
              <Skeleton className="h-4 w-1/3" />
              <Skeleton className="h-5 w-full" />
              <Skeleton className="h-4 w-1/2" />
              <Skeleton className="h-5 w-1/3" />
            </div>
          </li>
        ))}
      </ul>
    </DelayedSkeleton>
  );
}
