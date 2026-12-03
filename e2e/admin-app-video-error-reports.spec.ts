import { expect, test, type Page } from '@playwright/test';
import { FAKE_API_URL, signInAs } from './admin-app-oidc';

const CORS_HEADERS = {
  'access-control-allow-origin': '*',
  'access-control-allow-headers': '*',
  'access-control-allow-methods': '*',
};

const failedReport = {
  videoErrorReportId: 'r-1',
  lessonId: 'l-1',
  lessonTitle: 'Giới thiệu React',
  courseId: 'k-1',
  courseTitle: 'React cơ bản',
  studentId: 's-1',
  studentEmail: 'hocvien@example.com',
  videoProcessingStatus: 'Failed',
  createdAt: '2026-12-03T01:00:00Z',
};

/** Chặn API Báo lỗi video của Admin: trả danh sách cho trước, hoặc 500 khi `isFailing`. */
async function mockVideoErrorReportApi(
  page: Page,
  options: { items?: (typeof failedReport)[]; isFailing?: boolean } = {},
) {
  const items = options.items ?? [];
  await page.route(`${FAKE_API_URL}/api/v1/video-error-reports**`, async (route) => {
    if (route.request().method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    if (options.isFailing === true) {
      await route.fulfill({ status: 500, headers: CORS_HEADERS, json: {} });
      return;
    }
    await route.fulfill({
      headers: CORS_HEADERS,
      json: { items, pageNumber: 1, pageSize: 20, totalCount: items.length },
    });
  });
}

test.describe('Luồng: Admin xem Báo lỗi video', () => {
  test('lists the report with its lesson and course', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockVideoErrorReportApi(page, { items: [failedReport] });

    // Act
    await page.getByRole('link', { name: 'Báo lỗi video', exact: true }).click();

    // Assert
    await expect(page.getByRole('heading', { name: 'Báo lỗi video' })).toBeVisible();
    await expect(page.getByRole('cell', { name: 'Giới thiệu React' })).toBeVisible();
    await expect(page.getByRole('cell', { name: 'React cơ bản' })).toBeVisible();
    await expect(page.getByRole('cell', { name: 'hocvien@example.com' })).toBeVisible();
  });

  test('shows the empty message when no report was sent', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockVideoErrorReportApi(page);

    // Act
    await page.getByRole('link', { name: 'Báo lỗi video', exact: true }).click();

    // Assert
    await expect(page.getByText('Chưa có báo lỗi video nào')).toBeVisible();
  });

  test('shows the error banner when the list fails to load', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockVideoErrorReportApi(page, { isFailing: true });

    // Act
    await page.getByRole('link', { name: 'Báo lỗi video', exact: true }).click();

    // Assert
    await expect(page.getByText(/Có sự cố khi tải danh sách/)).toBeVisible();
    await expect(page.getByRole('button', { name: 'Thử lại' })).toBeVisible();
  });

  test('shows no permission for Instructor opening the Báo lỗi video screen', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');

    // Act
    await page.evaluate(() => {
      window.history.pushState({}, '', '/video-error-reports');
      window.dispatchEvent(new PopStateEvent('popstate'));
    });

    // Assert
    await expect(page.getByText('Bạn không có quyền vào mục này.')).toBeVisible();
  });
});
