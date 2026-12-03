'use client';

import { useRouter } from 'next/navigation';
import { useEffect } from 'react';

/** Đọc lại dữ liệu trang phía server theo chu kỳ (không hiện gì); dừng khi component bị gỡ. */
export function AutoRefresh({ intervalMs }: { intervalMs: number }) {
  const router = useRouter();
  useEffect(() => {
    const timer = setInterval(() => {
      router.refresh();
    }, intervalMs);
    return () => {
      clearInterval(timer);
    };
  }, [router, intervalMs]);
  return null;
}
