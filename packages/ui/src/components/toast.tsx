'use client';

import { useSyncExternalStore } from 'react';
import { toast, Toaster as SonnerToaster } from 'sonner';

const MOBILE_QUERY = '(max-width: 639px)';

function subscribe(onChange: () => void): () => void {
  const query = window.matchMedia(MOBILE_QUERY);
  query.addEventListener('change', onChange);
  return () => {
    query.removeEventListener('change', onChange);
  };
}

function useIsMobile(): boolean {
  return useSyncExternalStore(
    subscribe,
    () => window.matchMedia(MOBILE_QUERY).matches,
    () => false,
  );
}

/** Đặt 1 lần ở gốc app. Góc dưới phải (mobile: trên cùng), tối đa 3 cái xếp chồng (ux.md mục 5). */
export function Toaster() {
  const isMobile = useIsMobile();
  return (
    <SonnerToaster
      position={isMobile ? 'top-center' : 'bottom-right'}
      visibleToasts={3}
      duration={4000}
      closeButton
    />
  );
}

export interface ToastLink {
  label: string;
  href: string;
}

/** Thành công tự tắt sau 4 giây; có thể kèm 1 link (ví dụ "Xem Giỏ hàng"). */
export function showSuccessToast(message: string, link?: ToastLink): void {
  if (link === undefined) {
    toast.success(message);
    return;
  }
  toast.success(
    <span className="flex flex-wrap items-center gap-x-3">
      <span>{message}</span>
      <a href={link.href} className="font-medium text-primary underline">
        {link.label}
      </a>
    </span>,
  );
}

/** Lỗi không tự tắt, có nút đóng. */
export function showErrorToast(message: string): void {
  toast.error(message, { duration: Infinity, closeButton: true });
}
