'use client';

import { EmptyState } from '@tedu-market/ui';
import { useRouter } from 'next/navigation';

/** Trạng thái rỗng (ux.md mục 3): không có khóa nào, hoặc tìm/lọc không ra kèm "Xóa bộ lọc". */
export function CourseListEmpty({ isFiltered }: { isFiltered: boolean }) {
  const router = useRouter();
  return isFiltered ? (
    <EmptyState
      kind="NoResults"
      message="Không tìm thấy khóa học phù hợp"
      actionLabel="Xóa bộ lọc"
      onAction={() => {
        router.push('/courses');
      }}
    />
  ) : (
    <EmptyState kind="NoData" message="Chưa có khóa học nào" />
  );
}
