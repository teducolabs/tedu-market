import { Badge } from '@tedu-market/ui';
import type { PublishedCourseSummaryDto } from '@tedu-market/api-client';
import Image from 'next/image';
import Link from 'next/link';
import { formatPrice } from '../../lib/courses/format-price';

/** Thẻ khóa trong lưới Danh sách khóa học: thumbnail 16:9, Tiêu đề, Tên hiển thị của Instructor, Giá. */
export function CourseCard({ course }: { course: PublishedCourseSummaryDto }) {
  return (
    <li className="overflow-hidden rounded-lg border border-border bg-card focus-within:ring-2 focus-within:ring-primary">
      <Link href={`/courses/${course.slug}`} className="flex h-full flex-col outline-none">
        {course.thumbnailUrl === null ? (
          <div aria-hidden className="aspect-video w-full bg-secondary-tint" />
        ) : (
          // Host thumbnail (MinIO) đổi theo môi trường nên không khai báo remotePatterns: `unoptimized`, tỷ lệ 16:9 cố định.
          <Image
            src={course.thumbnailUrl}
            alt={course.title}
            width={640}
            height={360}
            unoptimized
            className="aspect-video w-full object-cover"
          />
        )}
        <div className="flex flex-1 flex-col gap-2 p-4">
          {course.categoryName === '' ? null : (
            <Badge tone="secondary" className="self-start">
              {course.categoryName}
            </Badge>
          )}
          <h2 className="line-clamp-2 text-lg font-semibold text-text">{course.title}</h2>
          {course.instructorDisplayName === null ? null : (
            <p className="text-sm text-text-muted">{course.instructorDisplayName}</p>
          )}
          <p className="mt-auto pt-2 text-lg font-bold text-primary">{formatPrice(course.price)}</p>
        </div>
      </Link>
    </li>
  );
}
