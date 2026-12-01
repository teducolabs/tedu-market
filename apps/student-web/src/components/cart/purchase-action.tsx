import { PlayCircle } from 'lucide-react';
import Link from 'next/link';
import { AddToCartButton } from './add-to-cart-button';

export type PurchaseState = 'Guest' | 'CanBuy' | 'Owned';

/** Nơi Học viên vào học khóa đã có Enrollment; Trang học theo từng khóa thuộc các thẻ Phase 7 (ux.md mục 2). */
export const MY_COURSES_PATH = '/my-courses';

/** Nút chính của Chi tiết khóa học theo trạng thái: Khách và Học viên chưa mua → Thêm vào giỏ; đã có Enrollment → Vào học (FR-30). */
export function PurchaseAction({
  state,
  courseId,
  returnPath,
}: {
  state: PurchaseState;
  courseId: string;
  returnPath: string;
}) {
  if (state === 'Owned') {
    return (
      <Link
        href={MY_COURSES_PATH}
        className="inline-flex min-h-11 w-full items-center justify-center gap-2 rounded-lg bg-primary px-4 text-sm font-medium text-white hover:bg-primary-strong md:min-h-9"
      >
        <PlayCircle aria-hidden className="size-4" />
        Vào học
      </Link>
    );
  }
  return (
    <AddToCartButton courseId={courseId} isSignedIn={state === 'CanBuy'} returnPath={returnPath} />
  );
}
