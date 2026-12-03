import { expect, test, type Page } from '@playwright/test';
import { FAKE_API_URL, signInAs } from './admin-app-oidc';

const CORS_HEADERS = {
  'access-control-allow-origin': '*',
  'access-control-allow-headers': '*',
  'access-control-allow-methods': '*',
};

interface FakeOrder {
  orderId: string;
  orderCode: string;
  status: string;
  studentId: string;
  studentEmail: string;
  transferContent: string;
  items: { courseId: string; courseTitle: string; price: number; finalPrice: number }[];
  couponCode: string | null;
  listTotal: number;
  discountAmount: number;
  finalPrice: number;
  createdAt: string;
  expiresAt: string;
  amountDiscrepancies: {
    expectedAmount: number;
    receivedAmount: number;
    amount: number;
    recordedAt: string;
  }[];
}

const onHoldOrder = (): FakeOrder => ({
  orderId: 'o-1',
  orderCode: 'DH-1',
  status: 'OnHold',
  studentId: 's-1',
  studentEmail: 'hocvien@example.com',
  transferContent: 'DH-1',
  items: [{ courseId: 'k-1', courseTitle: 'React cơ bản', price: 500000, finalPrice: 400000 }],
  couponCode: null,
  listTotal: 500000,
  discountAmount: 100000,
  finalPrice: 400000,
  createdAt: '2026-12-01T01:00:00Z',
  expiresAt: '2026-12-01T01:15:00Z',
  amountDiscrepancies: [
    {
      expectedAmount: 400000,
      receivedAmount: 300000,
      amount: -100000,
      recordedAt: '2026-12-01T01:05:00Z',
    },
  ],
});

/** Chặn API Đơn của Admin: giữ Đơn trong bộ nhớ; `isRacing` làm Xử lý đơn trả 400 như khi Hook hoặc Admin khác vừa đổi trạng thái. */
async function mockOrderApi(page: Page, options: { isRacing?: boolean } = {}) {
  const orders = [onHoldOrder()];
  await page.route(`${FAKE_API_URL}/api/v1/managed-orders**`, async (route) => {
    const request = route.request();
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    const status = new URL(request.url()).searchParams.get('status');
    const items = orders.filter((order) => status === null || order.status === status);
    await route.fulfill({
      headers: CORS_HEADERS,
      json: { items, pageNumber: 1, pageSize: 20, totalCount: items.length },
    });
  });
  await page.route(`${FAKE_API_URL}/api/v1/orders/*/resolution`, async (route) => {
    const request = route.request();
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    const order = orders[0];
    if (options.isRacing === true) {
      order.status = 'Paid';
      await route.fulfill({
        status: 400,
        headers: CORS_HEADERS,
        json: {
          errorCode: 'ORDER_STATUS_CHANGED',
          title: 'Đơn vừa được cập nhật, vui lòng xem lại',
        },
      });
      return;
    }
    const { status } = request.postDataJSON() as { status: string };
    order.status = status;
    await route.fulfill({
      headers: CORS_HEADERS,
      json: {
        orderId: order.orderId,
        orderCode: order.orderCode,
        previousStatus: 'OnHold',
        status,
        resolvedByUserId: 'a-1',
        resolvedAt: '2026-12-01T02:00:00Z',
      },
    });
  });
}

test.describe('Luồng: Admin Xử lý đơn', () => {
  test('shows the detail then moves the Đang chờ order to Đã hủy after the consequence modal', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockOrderApi(page);
    await page.getByRole('link', { name: 'Đơn', exact: true }).click();

    // Act
    await page.getByRole('button', { name: 'Xem Đơn DH-1' }).click();
    const detail = page.getByRole('region', { name: 'Chi tiết Đơn DH-1' });
    await expect(detail.getByText('hocvien@example.com')).toBeVisible();
    await expect(detail.getByText(/Thiếu 100\.000 ₫/)).toBeVisible();
    await detail.getByRole('button', { name: 'Chuyển sang Đã hủy' }).click();
    await expect(page.getByRole('dialog').getByText(/quyền học.*thu hồi/)).toBeVisible();
    await page.getByRole('dialog').getByRole('button', { name: 'Chuyển sang Đã hủy' }).click();

    // Assert
    await expect(page.getByText('Đơn đã chuyển sang Đã hủy')).toBeVisible();
    await expect(
      page.getByRole('region', { name: 'Chi tiết Đơn DH-1' }).getByText('Đã hủy', { exact: true }),
    ).toBeVisible();
  });

  test('shows the order updated toast when the order changed under the Admin', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockOrderApi(page, { isRacing: true });
    await page.getByRole('link', { name: 'Đơn', exact: true }).click();
    await page.getByRole('button', { name: 'Xem Đơn DH-1' }).click();

    // Act
    await page.getByRole('button', { name: 'Chuyển sang Đã thanh toán' }).first().click();
    await page
      .getByRole('dialog')
      .getByRole('button', { name: 'Chuyển sang Đã thanh toán' })
      .click();

    // Assert
    await expect(page.getByText('Đơn vừa được cập nhật, vui lòng xem lại')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Chuyển sang Đã thanh toán' })).toBeDisabled();
  });

  test('shows the empty message when the status filter matches no order', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockOrderApi(page);
    await page.getByRole('link', { name: 'Đơn', exact: true }).click();

    // Act
    await page.getByLabel('Trạng thái').selectOption('Expired');

    // Assert
    await expect(page.getByText('Không có đơn ở trạng thái này')).toBeVisible();
  });

  test('shows no permission for Instructor opening the Đơn screen', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');

    // Act
    await page.evaluate(() => {
      window.history.pushState({}, '', '/orders');
      window.dispatchEvent(new PopStateEvent('popstate'));
    });

    // Assert
    await expect(page.getByText('Bạn không có quyền vào mục này.')).toBeVisible();
  });
});
