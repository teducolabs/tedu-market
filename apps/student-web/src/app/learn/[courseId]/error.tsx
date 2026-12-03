'use client';

import { Banner, Button } from '@tedu-market/ui';

/** Lỗi tải Trang học: khối lỗi trong trang + "Thử lại" (ux.md mục 3). */
export default function LearningError({ reset }: { error: Error; reset: () => void }) {
  return (
    <section aria-label="Trang học" className="flex flex-col items-start gap-4">
      <Banner tone="error">Có sự cố khi tải dữ liệu. Bạn thử lại sau ít phút.</Banner>
      <Button tone="primary" onClick={reset}>
        Thử lại
      </Button>
    </section>
  );
}
