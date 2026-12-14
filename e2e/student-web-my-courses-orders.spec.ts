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

test.describe('Luồng: Khóa học của tôi (Học viên)', () => {
  test('shows only the courses the student owns', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-my-courses-owner');

    // Act
    await page.goto('/my-courses');

    // Assert
    await expect(page.getByRole('heading', { name: 'Khóa học của tôi', level: 1 })).toBeVisible();
    await expect(page.getByRole('heading', { name: / 2$/, level: 2 })).toBeVisible();
    await expect(page.getByRole('heading', { level: 2 })).toHaveCount(1);
  });

  test('shows the empty state and leads to the course list when there is no course', async ({
    page,
  }) => {
    // Arrange
    await signInAs(page, 'e2e-my-courses-empty');

    // Act
    await page.goto('/my-courses');
    await expect(page.getByText('Bạn chưa có khóa học nào')).toBeVisible();
    await page.getByRole('button', { name: 'Xem khóa học' }).click();

    // Assert
    await page.waitForURL('**/courses');
  });
});

test.describe('Luồng: Lịch sử đơn (Học viên)', () => {
  test('lists the student own order with status and links a New order to payment', async ({
    page,
  }) => {
    // Arrange
    await signInAs(page, 'e2e-order-history');
    const orderId = await checkoutOneCourse(page);

    // Act
    await page.goto('/orders');

    // Assert
    await expect(page.getByRole('heading', { name: 'Lịch sử đơn', level: 1 })).toBeVisible();
    const table = page.getByRole('table');
    await expect(table).toContainText('E2E0000');
    await expect(table).toContainText('Mới');
    await page.getByRole('link', { name: 'Thanh toán' }).first().click();
    await page.waitForURL(`**/checkout/${orderId}`);
  });

  test('shows Đã thanh toán once the order is Paid and hides other students orders', async ({
    page,
    browser,
  }) => {
    // Arrange
    await signInAs(page, 'e2e-order-history-paid');
    const orderId = await checkoutOneCourse(page);
    const response = await page.request.post(`${FAKE_API_URL}/__test/orders/${orderId}/status`, {
      data: { status: 'Paid' },
    });
    expect(response.ok()).toBe(true);

    // Act
    await page.goto('/orders');

    // Assert
    await expect(page.getByRole('table')).toContainText('Đã thanh toán');
    await expect(page.getByRole('link', { name: 'Thanh toán' })).toHaveCount(0);
    // Học viên khác dùng context riêng để không dính cookie/request còn bay của phiên trước.
    const otherContext = await browser.newContext({
      baseURL: test.info().project.use.baseURL ?? '',
    });
    try {
      const otherPage = await otherContext.newPage();
      await signInAs(otherPage, 'e2e-order-history-other');
      await otherPage.goto('/orders');
      await expect(otherPage.getByText('Bạn chưa có đơn nào')).toBeVisible();
    } finally {
      await otherContext.close();
    }
  });

  test('shows the empty state with Xem khóa học when there is no order', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-order-history-empty');

    // Act
    await page.goto('/orders');

    // Assert
    await expect(page.getByText('Bạn chưa có đơn nào')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Xem khóa học' })).toBeVisible();
  });
});
