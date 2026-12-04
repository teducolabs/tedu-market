import { expect, test, type Page } from '@playwright/test';
import { FAKE_API_URL, signInAs } from './admin-app-oidc';

const CORS_HEADERS = {
  'access-control-allow-origin': '*',
  'access-control-allow-headers': '*',
  'access-control-allow-methods': '*',
};

const pendingShare = {
  revenueShareId: 'k-1',
  orderCode: 'TM123456',
  courseId: 'c-1',
  courseTitle: 'React cơ bản',
  instructorProfileId: 'p-1',
  instructorDisplayName: 'Lan Nguyễn',
  amount: 70000,
  shareRate: 70,
  createdAt: '2026-12-04T01:00:00Z',
};

/** Chặn API Khoản chia của Admin: danh sách rỗng sau khi duyệt; duyệt trả 200, hoặc `approvalStatus` khác (400 = đã duyệt trước). */
async function mockRevenueShareApi(
  page: Page,
  options: { items?: (typeof pendingShare)[]; approvalStatus?: number } = {},
) {
  let items = options.items ?? [];
  await page.route(`${FAKE_API_URL}/api/v1/revenue-shares/**`, async (route) => {
    const request = route.request();
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    if (request.method() === 'POST') {
      const status = options.approvalStatus ?? 200;
      items = [];
      await route.fulfill({
        status,
        headers: CORS_HEADERS,
        json:
          status === 200
            ? {
                revenueShareId: 'k-1',
                instructorProfileId: 'p-1',
                amount: 70000,
                balance: 70000,
                approvedAt: '2026-12-04T02:00:00Z',
              }
            : { errorCode: 'REVENUE_SHARE_ALREADY_APPROVED', message: 'Đã duyệt' },
      });
      return;
    }
    await route.fulfill({
      headers: CORS_HEADERS,
      json: { items, pageNumber: 1, pageSize: 20, totalCount: items.length },
    });
  });
}

test.describe('Luồng: Admin duyệt Khoản chia', () => {
  test('lists the pending share and removes the row with a toast after Duyệt', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockRevenueShareApi(page, { items: [pendingShare] });
    await page.getByRole('link', { name: 'Khoản chia chờ duyệt', exact: true }).click();
    await expect(page.getByRole('cell', { name: 'TM123456', exact: true })).toBeVisible();
    await expect(page.getByRole('cell', { name: '70.000 ₫' })).toBeVisible();

    // Act
    await page.getByRole('button', { name: /Duyệt Khoản chia TM123456/ }).click();

    // Assert
    await expect(page.getByText('Đã duyệt Khoản chia')).toBeVisible();
    await expect(page.getByText('Không có Khoản chia chờ duyệt')).toBeVisible();
    await expect(page.getByRole('cell', { name: 'TM123456', exact: true })).toBeHidden();
  });

  test('shows an error toast and refreshes the list when the share was already approved', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockRevenueShareApi(page, { items: [pendingShare], approvalStatus: 400 });
    await page.getByRole('link', { name: 'Khoản chia chờ duyệt', exact: true }).click();

    // Act
    await page.getByRole('button', { name: /Duyệt Khoản chia TM123456/ }).click();

    // Assert
    await expect(
      page.getByText('Khoản chia này đã được duyệt. Danh sách đã được làm mới.'),
    ).toBeVisible();
    await expect(page.getByText('Không có Khoản chia chờ duyệt')).toBeVisible();
  });

  test('shows the empty message when no share is waiting', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockRevenueShareApi(page);

    // Act
    await page.getByRole('link', { name: 'Khoản chia chờ duyệt', exact: true }).click();

    // Assert
    await expect(page.getByText('Không có Khoản chia chờ duyệt')).toBeVisible();
  });

  test('shows no permission for Instructor opening the Khoản chia chờ duyệt screen', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');

    // Act
    await page.evaluate(() => {
      window.history.pushState({}, '', '/pending-shares');
      window.dispatchEvent(new PopStateEvent('popstate'));
    });

    // Assert
    await expect(page.getByText('Bạn không có quyền vào mục này.')).toBeVisible();
  });
});
