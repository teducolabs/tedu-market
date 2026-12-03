import { DelayedSkeleton, Skeleton } from '@tedu-market/ui';

export default function MyCoursesLoading() {
  return (
    <section aria-label="Khóa học của tôi" className="flex flex-col gap-6">
      <DelayedSkeleton label="Đang tải Khóa học của tôi…">
        <div className="grid gap-6 sm:grid-cols-2 md:grid-cols-3 xl:grid-cols-4">
          <Skeleton className="aspect-video w-full" />
          <Skeleton className="aspect-video w-full" />
          <Skeleton className="aspect-video w-full" />
        </div>
      </DelayedSkeleton>
    </section>
  );
}
