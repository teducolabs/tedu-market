import { expect, test, type Page } from '@playwright/test';
import {
  buildSessionCookies,
  type Session,
} from '../apps/student-web/src/lib/session/session-cookie';

/** Trùng `StudentWeb__SessionSecret` trong playwright.config.ts. */
const SESSION_SECRET = 'e2e-session-secret-e2e-session-secret';
const FAKE_API_PATTERN = 'http://127.0.0.1:5999/**';

/**
 * Đăng nhập giả: ghi cookie phiên đã mã hóa như `/sign-in/complete` làm. `accessToken` đồng thời là khóa
 * giỏ hàng giả trong fake-catalog-api.mjs, mỗi test dùng token riêng; token chứa "owner" thì đã có Enrollment của khoa-hoc-2.
 */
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
  await page.context().addCookies(
    buildSessionCookies(session, SESSION_SECRET).map((cookie) => ({
      ...cookie,
      url: baseURL,
    })),
  );
}

test.describe('Luồng: Giỏ hàng và Coupon (Học viên)', () => {
  test('adds a course to the cart, shows the toast with a link and updates the header count', async ({
    page,
  }) => {
    // Arrange
    await signInAs(page, 'e2e-add');
    await page.goto('/courses/khoa-hoc-0');

    // Act
    await page.getByRole('button', { name: 'Thêm vào giỏ' }).click();

    // Assert
    await expect(page.getByText('Đã thêm vào giỏ hàng')).toBeVisible();
    await expect(page.getByRole('link', { name: 'Xem Giỏ hàng' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Giỏ hàng, 1 khóa học' })).toBeVisible();
  });

  test('sends guests pressing Thêm vào giỏ to Google sign in', async ({ page }) => {
    // Arrange
    await page.route(FAKE_API_PATTERN, (route) =>
      route.fulfill({ status: 200, contentType: 'text/html', body: '<p>Google</p>' }),
    );
    await page.goto('/courses/khoa-hoc-0');
    const authorizeRequest = page.waitForRequest(/\/connect\/authorize/);

    // Act
    await page.getByRole('button', { name: 'Thêm vào giỏ' }).click();

    // Assert
    const url = new URL((await authorizeRequest).url());
    expect(url.searchParams.get('identity_provider')).toBe('google');
  });

  test('shows Vào học instead of Thêm vào giỏ for a course the student owns', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-owner');

    // Act
    await page.goto('/courses/khoa-hoc-2');

    // Assert
    await expect(page.getByRole('link', { name: 'Vào học' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Thêm vào giỏ' })).toBeHidden();
  });

  test('applies a Coupon, then recalculates Giá cuối after removing a course', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-coupon');
    await page.goto('/courses/khoa-hoc-0');
    await page.getByRole('button', { name: 'Thêm vào giỏ' }).click();
    await expect(page.getByText('Đã thêm vào giỏ hàng')).toBeVisible();
    await page.goto('/courses/khoa-hoc-1');
    await page.getByRole('button', { name: 'Thêm vào giỏ' }).click();
    await expect(page.getByRole('link', { name: 'Giỏ hàng, 2 khóa học' })).toBeVisible();
    await page.goto('/cart');

    // Act
    await page.getByLabel('Mã Coupon').fill('giam10');
    await page.getByRole('button', { name: 'Áp dụng' }).click();

    // Assert
    const summary = page.getByRole('complementary', { name: 'Tóm tắt Giỏ hàng' });
    await expect(summary.getByText('-30.000 ₫')).toBeVisible();
    await expect(summary.getByText('270.000 ₫')).toBeVisible();

    // Act
    await page.getByRole('button', { name: /^Xóa Phân tích dữ liệu 1/ }).click();

    // Assert
    await expect(summary.getByText('90.000 ₫').last()).toBeVisible();
    await expect(page.getByRole('button', { name: 'Bỏ Coupon' })).toBeVisible();
  });

  test('shows the expired Coupon reason under the field and keeps the cart', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-expired');
    await page.goto('/courses/khoa-hoc-0');
    await page.getByRole('button', { name: 'Thêm vào giỏ' }).click();
    await expect(page.getByText('Đã thêm vào giỏ hàng')).toBeVisible();
    await page.goto('/cart');

    // Act
    await page.getByLabel('Mã Coupon').fill('HETHAN');
    await page.getByRole('button', { name: 'Áp dụng' }).click();

    // Assert
    await expect(page.getByText('Coupon đã hết hạn. Bạn thử Coupon khác nhé.')).toBeVisible();
    await expect(page.getByRole('link', { name: 'Lập trình web 0' })).toBeVisible();
  });

  test('shows the empty state with a link to the course list for an empty cart', async ({
    page,
  }) => {
    // Arrange
    await signInAs(page, 'e2e-empty');

    // Act
    await page.goto('/cart');

    // Assert
    await expect(page.getByText('Giỏ hàng của bạn đang trống')).toBeVisible();
    await page.getByRole('button', { name: 'Xem khóa học' }).click();
    await expect(page).toHaveURL(/\/courses$/);
  });
});
