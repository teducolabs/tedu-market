import { expect, test, type Page } from '@playwright/test';
import { FAKE_API_URL, signInAs } from './admin-app-oidc';

const CORS_HEADERS = {
  'access-control-allow-origin': '*',
  'access-control-allow-headers': '*',
  'access-control-allow-methods': '*',
};

/** Chặn API Phiếu chi của Admin: Lan Nguyễn có Số dư 1.200.000 ₫; tạo Phiếu chi (`createStatus` 200 hoặc 400 = vượt Số dư) trừ vào Số dư. */
async function mockPayoutApi(page: Page, options: { createStatus?: number } = {}) {
  let balance = 1_200_000;
  const payouts: {
    payoutId: string;
    instructorDisplayName: string;
    amount: number;
    createdAt: string;
  }[] = [];
  const createdBodies: unknown[] = [];
  await page.route(`${FAKE_API_URL}/api/v1/instructor-balances`, async (route) => {
    if (route.request().method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    await route.fulfill({
      headers: CORS_HEADERS,
      json: [{ instructorProfileId: 'p-1', instructorDisplayName: 'Lan Nguyễn', balance }],
    });
  });
  await page.route(`${FAKE_API_URL}/api/v1/payouts**`, async (route) => {
    const request = route.request();
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    if (request.method() === 'POST') {
      createdBodies.push(request.postDataJSON());
      const status = options.createStatus ?? 200;
      if (status !== 200) {
        await route.fulfill({
          status,
          headers: CORS_HEADERS,
          json: { errorCode: 'PAYOUT_EXCEEDS_BALANCE', message: 'Vượt Số dư' },
        });
        return;
      }
      const amount = (request.postDataJSON() as { amount: number }).amount;
      balance -= amount;
      payouts.unshift({
        payoutId: `o-${String(payouts.length)}`,
        instructorDisplayName: 'Lan Nguyễn',
        amount,
        createdAt: '2026-12-04T02:00:00Z',
      });
      await route.fulfill({
        headers: CORS_HEADERS,
        json: {
          payoutId: 'o-new',
          instructorProfileId: 'p-1',
          amount,
          balance,
          createdByUserId: 'u-1',
          createdAt: '2026-12-04T02:00:00Z',
        },
      });
      return;
    }
    await route.fulfill({
      headers: CORS_HEADERS,
      json: { items: payouts, pageNumber: 1, pageSize: 20, totalCount: payouts.length },
    });
  });
  return { createdBodies };
}

test.describe('Luồng: Admin Tạo phiếu chi', () => {
  test('creates a payout after the modal and shows the new balance in place', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    const { createdBodies } = await mockPayoutApi(page);
    await page.getByRole('link', { name: 'Phiếu chi', exact: true }).click();
    await expect(page.getByText('Chưa có Phiếu chi nào')).toBeVisible();
    await page.getByRole('combobox', { name: /Instructor/ }).selectOption('p-1');
    await page.getByLabel(/Số tiền/).fill('500000');
    await expect(page.getByLabel(/Số tiền/)).toHaveValue('500.000');
    await page.getByRole('button', { name: 'Tạo phiếu chi' }).click();
    const dialog = page.getByRole('dialog');
    await expect(dialog.getByText('Tạo Phiếu chi này?')).toBeVisible();

    // Act
    await dialog.getByRole('button', { name: 'Tạo phiếu chi' }).click();

    // Assert
    await expect(page.getByText('Đã tạo Phiếu chi')).toBeVisible();
    await expect(page.getByRole('option', { name: 'Lan Nguyễn — Số dư 700.000 ₫' })).toBeAttached();
    await expect(page.getByRole('cell', { name: '500.000 ₫' })).toBeVisible();
    expect(createdBodies).toEqual([{ instructorProfileId: 'p-1', amount: 500000 }]);
  });

  test('shows the error under the amount and does not open the modal when the amount exceeds the balance', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    const { createdBodies } = await mockPayoutApi(page);
    await page.getByRole('link', { name: 'Phiếu chi', exact: true }).click();
    await page.getByRole('combobox', { name: /Instructor/ }).selectOption('p-1');

    // Act
    await page.getByLabel(/Số tiền/).fill('1200001');
    await page.getByRole('button', { name: 'Tạo phiếu chi' }).click();

    // Assert
    await expect(page.getByText('Số tiền vượt Số dư (1.200.000 ₫)')).toBeVisible();
    await expect(page.getByRole('dialog')).toBeHidden();
    expect(createdBodies).toEqual([]);
  });

  test('shows no permission for Instructor opening the Phiếu chi screen', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');

    // Act
    await page.evaluate(() => {
      window.history.pushState({}, '', '/payouts');
      window.dispatchEvent(new PopStateEvent('popstate'));
    });

    // Assert
    await expect(page.getByText('Bạn không có quyền vào mục này.')).toBeVisible();
  });
});
