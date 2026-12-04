import { expect, test, type Page } from '@playwright/test';
import { FAKE_API_URL, signInAs } from './admin-app-oidc';

const CORS_HEADERS = {
  'access-control-allow-origin': '*',
  'access-control-allow-headers': '*',
  'access-control-allow-methods': '*',
};

const lan = {
  instructorProfileId: 'p-1',
  instructorDisplayName: 'Lan Nguyễn',
  revenue: 100000,
  orderCount: 2,
  shareAmount: 70000,
  balance: 50000,
};

/** Chặn API Doanh thu: trả `items` (Admin: mọi Instructor, Instructor: chỉ của mình) và ghi lại query đã gửi. */
async function mockRevenueApi(page: Page, items: (typeof lan)[]) {
  const queries: string[] = [];
  await page.route(`${FAKE_API_URL}/api/v1/revenue**`, async (route) => {
    const request = route.request();
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    queries.push(new URL(request.url()).search);
    await route.fulfill({
      headers: CORS_HEADERS,
      json: { items, totalRevenue: items.reduce((sum, item) => sum + item.revenue, 0) },
    });
  });
  return { queries };
}

/** Sau đăng nhập App quản trị đã vào `/revenue` (lần gọi đầu chưa có mock); sang mục khác rồi quay lại để gọi lại API. */
async function openRevenueAgain(page: Page) {
  await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
  await page.getByRole('link', { name: 'Doanh thu', exact: true }).click();
}

test.describe('Luồng: xem Doanh thu', () => {
  test('Admin sees every instructor with a total and filters by date range in GMT+7', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    const { queries } = await mockRevenueApi(page, [
      lan,
      {
        ...lan,
        instructorProfileId: 'p-2',
        instructorDisplayName: 'Minh Trần',
        revenue: 40000,
        shareAmount: 28000,
      },
    ]);
    await openRevenueAgain(page);
    await expect(page.getByRole('cell', { name: 'Minh Trần' })).toBeVisible();
    await expect(page.getByRole('cell', { name: '140.000 ₫' })).toBeVisible();

    // Act
    await page.getByLabel('Từ ngày').fill('2026-12-01');
    await page.getByLabel('Đến ngày').fill('2026-12-07');

    // Assert
    await expect.poll(() => queries.at(-1)).toContain('to=2026-12-08T00%3A00%3A00%2B07%3A00');
    expect(queries.at(-1)).toContain('from=2026-12-01T00%3A00%3A00%2B07%3A00');
  });

  test('Instructor sees only the own row with the share and the balance', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockRevenueApi(page, [lan]);

    // Act
    await openRevenueAgain(page);

    // Assert
    await expect(page.getByRole('cell', { name: 'Lan Nguyễn' })).toBeVisible();
    await expect(page.getByRole('columnheader', { name: 'Khoản chia' })).toBeVisible();
    await expect(page.getByRole('cell', { name: '70.000 ₫' })).toBeVisible();
    await expect(page.getByRole('cell', { name: '50.000 ₫' })).toBeVisible();
    await expect(page.getByRole('cell', { name: 'Tổng' })).toBeHidden();
  });
});
