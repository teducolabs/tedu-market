import { expect, test, type Page } from '@playwright/test';
import { FAKE_API_URL, signInAs } from './admin-app-oidc';

const CORS_HEADERS = {
  'access-control-allow-origin': '*',
  'access-control-allow-headers': '*',
  'access-control-allow-methods': '*',
};

interface FakeCoupon {
  couponId: string;
  code: string;
  discountPercent: number;
  expiresAt: string;
  appliesToAllCourses: boolean;
  courses: { courseId: string; title: string }[];
}

interface SaveCouponBody {
  code: string;
  discountPercent: number;
  expiresAt: string;
  appliesToAllCourses: boolean;
  courseIds: string[];
}

const COURSE_TITLES: Record<string, string> = { 'k-1': 'React cơ bản' };

/** Chặn API Coupon và danh sách Khóa học Đã đăng: giữ Coupon trong bộ nhớ, ghi xong thì danh sách đổi ngay. */
async function mockCouponApi(page: Page): Promise<FakeCoupon[]> {
  const coupons: FakeCoupon[] = [];
  await page.route(`${FAKE_API_URL}/api/v1/managed-courses**`, async (route) => {
    await route.fulfill({
      headers: CORS_HEADERS,
      json: {
        items: [{ courseId: 'k-1', title: 'React cơ bản' }],
        pageNumber: 1,
        pageSize: 20,
        totalCount: 1,
      },
    });
  });
  await page.route(`${FAKE_API_URL}/api/v1/coupons**`, async (route) => {
    const request = route.request();
    const couponId = new URL(request.url()).pathname.split('/')[4];
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    if (request.method() === 'GET') {
      await route.fulfill({ headers: CORS_HEADERS, json: coupons });
      return;
    }
    if (request.method() === 'DELETE') {
      coupons.splice(
        coupons.findIndex((coupon) => coupon.couponId === couponId),
        1,
      );
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    const body = request.postDataJSON() as SaveCouponBody;
    const saved: FakeCoupon = {
      couponId: couponId ?? `cp-${String(coupons.length + 1)}`,
      code: body.code.toUpperCase(),
      discountPercent: body.discountPercent,
      expiresAt: body.expiresAt,
      appliesToAllCourses: body.appliesToAllCourses,
      courses: body.courseIds.map((courseId) => ({
        courseId,
        title: COURSE_TITLES[courseId] ?? '',
      })),
    };
    if (request.method() === 'POST') {
      coupons.unshift(saved);
      await route.fulfill({ status: 201, headers: CORS_HEADERS, json: saved });
      return;
    }
    coupons[coupons.findIndex((coupon) => coupon.couponId === couponId)] = saved;
    await route.fulfill({ headers: CORS_HEADERS, json: saved });
  });
  return coupons;
}

test.describe('Luồng: Admin quản lý Coupon', () => {
  test('shows created, edited and deleted Coupon right away in the table', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockCouponApi(page);
    await page.getByRole('link', { name: 'Coupon', exact: true }).click();
    await expect(page.getByText('Chưa có Coupon nào.')).toBeVisible();

    // Act
    await page.getByRole('button', { name: 'Tạo Coupon' }).first().click();
    await page.getByLabel(/Mã Coupon/).fill('tet-2099');
    await page.getByLabel(/Phần trăm giảm/).fill('20');
    await page.getByLabel(/Hạn dùng/).fill('2099-12-31T23:59');
    await page.getByRole('radio', { name: 'Một số khóa học' }).check();
    await page.getByRole('checkbox', { name: 'React cơ bản' }).check();
    await page.getByRole('button', { name: 'Lưu' }).click();
    await expect(page.getByText('TET-2099', { exact: true })).toBeVisible();
    await page.getByRole('button', { name: 'Sửa Coupon TET-2099' }).click();
    await page.getByLabel(/Phần trăm giảm/).fill('35');
    await page.getByRole('button', { name: 'Lưu' }).click();
    await expect(page.getByText('35%', { exact: true })).toBeVisible();
    await page.getByRole('button', { name: 'Xóa Coupon TET-2099' }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Xóa Coupon' }).click();

    // Assert
    await expect(page.getByText('Đã xóa Coupon')).toBeVisible();
    await expect(page.getByText('TET-2099', { exact: true })).toBeHidden();
    await expect(page.getByText('Chưa có Coupon nào.')).toBeVisible();
  });

  test('shows required errors and no request when the Coupon form is empty', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    const coupons = await mockCouponApi(page);
    await page.getByRole('link', { name: 'Coupon', exact: true }).click();
    await page.getByRole('button', { name: 'Tạo Coupon' }).first().click();

    // Act
    await page.getByRole('button', { name: 'Lưu' }).click();

    // Assert
    await expect(page.getByText('Bạn cần nhập Mã Coupon')).toBeVisible();
    await expect(page.getByText('Phần trăm giảm từ 1 đến 100')).toBeVisible();
    await expect(page.getByText('Bạn cần chọn Hạn dùng')).toBeVisible();
    expect(coupons).toHaveLength(0);
  });

  test('shows no permission for Instructor opening the Coupon screen', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');

    // Act: đổi URL trong app (không tải lại trang) vì token chỉ giữ trong bộ nhớ
    await page.evaluate(() => {
      window.history.pushState({}, '', '/coupons');
      window.dispatchEvent(new PopStateEvent('popstate'));
    });

    // Assert
    await expect(page.getByText('Bạn không có quyền vào mục này.')).toBeVisible();
  });
});
