import { EmptyState } from '@tedu-market/ui';
import Link from 'next/link';

export const metadata = { title: 'Không tìm thấy khóa học' };

/** Slug không tồn tại hoặc khóa chưa Đã đăng: trang không tìm thấy kèm nút về Danh sách khóa học (ux.md mục 3). */
export default function CourseNotFound() {
  return (
    <section aria-label="Không tìm thấy khóa học" className="flex flex-col items-center">
      <EmptyState kind="NoResults" message="Không tìm thấy khóa học này." />
      <Link
        href="/courses"
        className="rounded-lg bg-primary px-4 py-2 text-base font-medium text-white outline-none focus-visible:ring-2 focus-visible:ring-primary focus-visible:ring-offset-2"
      >
        Về danh sách khóa học
      </Link>
    </section>
  );
}
