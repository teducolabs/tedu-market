import { expect, test, type Page } from '@playwright/test';
import { FAKE_API_URL, signInAs } from './admin-app-oidc';

const CORS_HEADERS = {
  'access-control-allow-origin': '*',
  'access-control-allow-headers': '*',
  'access-control-allow-methods': '*',
};
const PROFILE_ID = '00000000-0000-0000-0000-0000000000b1';
const DEFAULT_SHARE_RATE = 70;

/** Chặn API Hồ sơ Instructor; PUT/DELETE `share-rate` đổi Tỷ lệ chia riêng. */
async function mockShareRateApi(page: Page): Promise<{ requests: string[] }> {
  const requests: string[] = [];
  let instructorShareRate: number | null = null;
  const profile = () => ({
    instructorProfileId: PROFILE_ID,
    userId: '00000000-0000-0000-0000-0000000000a1',
    displayName: 'Cô Lan',
    biography: null,
    avatarUrl: null,
    instructorShareRate,
    defaultShareRate: DEFAULT_SHARE_RATE,
  });
  await page.route(`${FAKE_API_URL}/api/v1/**`, async (route) => {
    const request = route.request();
    const { pathname } = new URL(request.url());
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    if (pathname === '/api/v1/users' && request.method() === 'GET') {
      await route.fulfill({
        headers: CORS_HEADERS,
        json: {
          items: [
            {
              userId: '00000000-0000-0000-0000-0000000000a1',
              email: 'giangvien@tedu.test',
              roles: ['Student', 'Instructor'],
              instructorProfileId: PROFILE_ID,
            },
          ],
          pageNumber: 1,
          pageSize: 20,
          totalCount: 1,
        },
      });
      return;
    }
    if (pathname === `/api/v1/instructor-profiles/${PROFILE_ID}` && request.method() === 'GET') {
      await route.fulfill({ headers: CORS_HEADERS, json: profile() });
      return;
    }
    if (pathname === `/api/v1/instructor-profiles/${PROFILE_ID}/share-rate`) {
      if (request.method() === 'PUT') {
        const body = request.postDataJSON() as { shareRate: number };
        requests.push(`PUT ${String(body.shareRate)}`);
        instructorShareRate = body.shareRate;
      } else {
        requests.push('DELETE');
        instructorShareRate = null;
      }
      await route.fulfill({ headers: CORS_HEADERS, json: profile() });
      return;
    }
    await route.fulfill({ status: 404, headers: CORS_HEADERS });
  });
  return { requests };
}

test.describe('Luồng: Admin đặt và xóa Tỷ lệ chia riêng', () => {
  test('shows own rate after Admin sets it and Tỷ lệ chia chung after Admin clears it', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    const api = await mockShareRateApi(page);
    await page.getByRole('link', { name: 'Instructor', exact: true }).click();
    await page.getByRole('button', { name: 'Sửa hồ sơ giangvien@tedu.test' }).click();
    await expect(page.getByText('Đang dùng Tỷ lệ chia chung 70%.')).toBeVisible();

    // Act
    await page.getByLabel(/Tỷ lệ chia riêng/).fill('60');
    await page.getByRole('button', { name: 'Lưu Tỷ lệ chia riêng' }).click();
    await expect(page.getByText('Đang dùng Tỷ lệ chia riêng 60%.')).toBeVisible();
    await page.getByRole('button', { name: 'Xóa Tỷ lệ chia riêng' }).click();

    // Assert
    await expect(page.getByText('Đang dùng Tỷ lệ chia chung 70%.')).toBeVisible();
    expect(api.requests).toEqual(['PUT 60', 'DELETE']);
  });

  test('shows the invalid message under the input without calling the api when the rate is above 100', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    const api = await mockShareRateApi(page);
    await page.getByRole('link', { name: 'Instructor', exact: true }).click();
    await page.getByRole('button', { name: 'Sửa hồ sơ giangvien@tedu.test' }).click();

    // Act
    await page.getByLabel(/Tỷ lệ chia riêng/).fill('101');
    await page.getByRole('button', { name: 'Lưu Tỷ lệ chia riêng' }).click();

    // Assert
    await expect(page.getByText('Nhập số nguyên từ 0 đến 100')).toBeVisible();
    expect(api.requests).toEqual([]);
  });
});
