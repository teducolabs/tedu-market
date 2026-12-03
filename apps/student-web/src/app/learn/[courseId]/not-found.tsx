import Link from 'next/link';

export default function LearningNotFound() {
  return (
    <section aria-label="Không tìm thấy khóa học" className="flex flex-col items-start gap-4">
      <p className="text-text-muted">Không tìm thấy khóa học này.</p>
      <Link href="/courses" className="text-primary hover:underline">
        Xem khóa học
      </Link>
    </section>
  );
}
