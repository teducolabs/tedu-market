import { expect, test } from '@playwright/test';

test.describe('Luồng: Tìm và xem Khóa học (Chi tiết khóa học)', () => {
  test('serves per-course title and description in the server-rendered HTML', async ({
    request,
  }) => {
    // Arrange / Act
    const response = await request.get('/courses/khoa-hoc-1');
    const html = await response.text();

    // Assert
    expect(response.status()).toBe(200);
    expect(html).toContain('<title>Phân tích dữ liệu 1 | TEDU Market</title>');
    expect(html).toContain('Mô tả riêng của Phân tích dữ liệu 1.');
    expect(html).toContain('name="description"');
  });

  test('shows price, lessons with Xem thử badge and Instructor profile', async ({ page }) => {
    // Arrange / Act
    await page.goto('/courses/khoa-hoc-0');

    // Assert
    await expect(page.getByRole('heading', { level: 1, name: 'Lập trình web 0' })).toBeVisible();
    await expect(page.getByText('100.000 ₫')).toBeVisible();
    await expect(page.getByText('Bài mở đầu')).toBeVisible();
    await expect(page.getByText('Xem thử')).toHaveCount(1);
    await expect(page.getByText('Giảng dạy lập trình hơn 10 năm.')).toBeVisible();
  });

  test('shows the not-found page with a link back to the course list for an unknown Slug', async ({
    page,
  }) => {
    // Arrange / Act
    await page.goto('/courses/khong-ton-tai');

    // Assert
    // Có loading.tsx nên phản hồi stream bắt đầu trước khi biết 404 (trạng thái HTTP 200); Next chèn robots noindex.
    await expect(page.locator('meta[name="robots"]').first()).toHaveAttribute('content', /noindex/);
    await expect(page.getByText('Không tìm thấy khóa học này.')).toBeVisible();
    await page.getByRole('link', { name: 'Về danh sách khóa học' }).click();
    await expect(page).toHaveURL(/\/courses$/);
  });
});
