import { PlayCircle } from 'lucide-react';
import Link from 'next/link';
import { getLearningPath } from '../../lib/learning/learning-lesson';
import { AddToCartButton } from './add-to-cart-button';

export type PurchaseState = 'Guest' | 'CanBuy' | 'Owned';

/** Nút chính của Chi tiết khóa học theo trạng thái: Khách và Học viên chưa mua → Thêm vào giỏ; đã có Enrollment → Vào học, tới Trang học của khóa (FR-30). */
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
        href={getLearningPath(courseId)}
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
