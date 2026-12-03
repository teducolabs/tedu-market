import { expect, test, type Page } from '@playwright/test';
import {
  buildSessionCookies,
  type Session,
} from '../apps/student-web/src/lib/session/session-cookie';

/** Trùng `StudentWeb__SessionSecret` trong playwright.config.ts. */
const SESSION_SECRET = 'e2e-session-secret-e2e-session-secret';
const FAKE_API_URL = 'http://127.0.0.1:5999';

/** `accessToken` đồng thời là khóa giỏ hàng/đơn giả trong fake-catalog-api.mjs, mỗi test dùng token riêng. */
async function signInAs(page: Page, accessToken: string): Promise<void> {
  const session: Session = {
    accessToken,
    idToken: 'e2e-id-token',
    refreshToken: null,
    expiresAt: Math.floor(Date.now() / 1000) + 3600,
    name: 'Học viên E2E',
    email: 'hoc-vien@example.com',
  };
  const baseURL = test.info().project.use.baseURL ?? '';
  await page
    .context()
    .addCookies(
      buildSessionCookies(session, SESSION_SECRET).map((cookie) => ({ ...cookie, url: baseURL })),
    );
}

async function checkoutOneCourse(page: Page): Promise<string> {
  await page.goto('/courses/khoa-hoc-0');
  await page.getByRole('button', { name: 'Thêm vào giỏ' }).click();
  await expect(page.getByRole('link', { name: 'Giỏ hàng, 1 khóa học' })).toBeVisible();
  await page.goto('/cart');
  await page.getByRole('button', { name: 'Checkout' }).click();
  await page.waitForURL(/\/checkout\/don-/);
  return new URL(page.url()).pathname.split('/').pop() ?? '';
}

async function setOrderStatus(page: Page, orderId: string, status: string): Promise<void> {
  const response = await page.request.post(`${FAKE_API_URL}/__test/orders/${orderId}/status`, {
    data: { status },
  });
  expect(response.ok()).toBe(true);
}

test.describe('Luồng: Checkout và Thanh toán (Học viên)', () => {
  test('checks out the cart and shows the QR, transfer content, Mã đơn and countdown', async ({
    page,
  }) => {
    // Arrange
    await signInAs(page, 'e2e-checkout');

    // Act
    await checkoutOneCourse(page);

    // Assert
    await expect(page.getByRole('heading', { name: 'Thanh toán' })).toBeVisible();
    await expect(page.getByRole('img', { name: /Mã QR thanh toán Đơn E2E0000001/ })).toBeVisible();
    await expect(
      page.getByRole('button', { name: 'Sao chép Nội dung chuyển khoản' }),
    ).toBeVisible();
    await expect(page.getByTestId('countdown')).toHaveText(/1[45]:\d\d/);
    await expect(page.getByRole('link', { name: 'Giỏ hàng', exact: true })).toBeVisible();
  });

  test('shows Thanh toán thành công then Vào học after the order is Paid', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-paid');
    const orderId = await checkoutOneCourse(page);

    // Act
    await setOrderStatus(page, orderId, 'Paid');

    // Assert
    await expect(page.getByRole('heading', { name: 'Thanh toán thành công' })).toBeVisible({
      timeout: 10_000,
    });
    await expect(page.getByRole('link', { name: 'Vào học' })).toHaveAttribute(
      'href',
      /\/learn\/00000000-0000-4000-8000-000000000000$/,
      { timeout: 10_000 },
    );
  });

  test('shows the Đang chờ message when the order goes OnHold', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-onhold');
    const orderId = await checkoutOneCourse(page);

    // Act
    await setOrderStatus(page, orderId, 'OnHold');

    // Assert
    await expect(
      page.getByText(
        'Chúng tôi đã nhận chuyển khoản nhưng cần Admin kiểm tra số tiền. Bạn không cần làm gì thêm.',
      ),
    ).toBeVisible({ timeout: 10_000 });
  });

  test('shows Đơn đã Hết hạn with a link back to the cart when the order Expired', async ({
    page,
  }) => {
    // Arrange
    await signInAs(page, 'e2e-expired');
    const orderId = await checkoutOneCourse(page);

    // Act
    await setOrderStatus(page, orderId, 'Expired');
    await page.reload();

    // Assert
    await expect(page.getByRole('heading', { name: 'Đơn đã Hết hạn' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Quay lại Giỏ hàng' })).toBeVisible();
  });

  test('sends the student back to the cart when the order does not exist', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-noorder');

    // Act
    await page.goto('/checkout/khong-co-don');

    // Assert
    await expect(page).toHaveURL(/\/cart$/);
    await expect(page.getByText('Giỏ hàng của bạn đang trống')).toBeVisible();
  });

  test('shows the rate limit message when the QR request gets 429', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-slow');
    await page.goto('/courses/khoa-hoc-0');
    await page.getByRole('button', { name: 'Thêm vào giỏ' }).click();
    await expect(page.getByRole('link', { name: 'Giỏ hàng, 1 khóa học' })).toBeVisible();
    await page.goto('/cart');

    // Act
    await page.getByRole('button', { name: 'Checkout' }).click();

    // Assert
    await expect(
      page.getByText('Bạn thao tác hơi nhanh. Vui lòng thử lại sau ít phút.'),
    ).toBeVisible();
  });
});
