'use client';

import { Banner, Button } from '@tedu-market/ui';

/** Lỗi tải Giỏ hàng: khối lỗi trong trang + "Thử lại" (ux.md mục 3, conventions mục 4). */
export default function CartError({ reset }: { error: Error; reset: () => void }) {
  return (
    <section aria-label="Giỏ hàng" className="flex flex-col items-start gap-4">
      <Banner tone="error">Có sự cố khi tải dữ liệu. Bạn thử lại sau ít phút.</Banner>
      <Button tone="primary" onClick={reset}>
        Thử lại
      </Button>
    </section>
  );
}
