'use client';

import { EmptyState } from '@tedu-market/ui';
import { useRouter } from 'next/navigation';

export function MyCoursesEmpty() {
  const router = useRouter();
  return (
    <EmptyState
      kind="NoData"
      message="Bạn chưa có khóa học nào"
      actionLabel="Xem khóa học"
      onAction={() => {
        router.push('/courses');
      }}
    />
  );
}
