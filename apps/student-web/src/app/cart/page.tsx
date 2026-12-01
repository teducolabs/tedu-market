import type { Metadata } from 'next';
import { redirect } from 'next/navigation';
import { CartView } from '../../components/cart/cart-view';
import { fetchCart } from '../../lib/cart/fetch-cart';

export const metadata: Metadata = { title: 'Giỏ hàng', robots: { index: false } };

/** Giỏ hàng `/cart` (cần đăng nhập, FR-06, FR-07, FR-29): `proxy.ts` đã chuyển Khách sang Đăng nhập bằng Google. */
export default async function CartPage() {
  const cart = await fetchCart();
  if (cart === null) {
    redirect('/sign-in?returnTo=%2Fcart');
  }
  return (
    <section aria-labelledby="cart-title" className="flex flex-col gap-6">
      <h1 id="cart-title" className="text-2xl font-bold md:text-3xl">
        Giỏ hàng
      </h1>
      <CartView cart={cart} />
    </section>
  );
}
