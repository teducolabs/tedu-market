import { expect, test } from '@playwright/test';

test.describe('Luồng: Tìm và xem Khóa học (Danh sách khóa học)', () => {
  test('renders course cards with Instructor display name on server', async ({ page }) => {
    // Arrange / Act
    await page.goto('/courses');

    // Assert
    await expect(page.getByRole('heading', { level: 1, name: 'Danh sách khóa học' })).toBeVisible();
    await expect(page.getByRole('link', { name: /Lập trình web 0/ })).toBeVisible();
    await expect(page.getByText('Nguyễn Văn A').first()).toBeVisible();
    await expect(page.getByText('100.000 ₫').first()).toBeVisible();
  });

  test('serves course cards in the server-rendered HTML', async ({ request }) => {
    // Arrange / Act
    const response = await request.get('/courses');
    const html = await response.text();

    // Assert
    expect(response.status()).toBe(200);
    expect(html).toContain('Lập trình web 0');
    expect(html).toContain('Nguyễn Văn A');
  });

  test('finds courses without diacritics and offers Xóa bộ lọc when nothing matches', async ({
    page,
  }) => {
    // Arrange
    await page.goto('/courses');

    // Act
    await page.getByLabel('Từ khóa').fill('phan tich');
    await page.getByRole('button', { name: 'Áp dụng' }).click();

    // Assert
    await expect(page).toHaveURL(/search=phan\+tich/);
    await expect(page.getByRole('link', { name: /Phân tích dữ liệu 1(?!\d)/ })).toBeVisible();

    // Act
    await page.getByLabel('Từ khóa').fill('khongcokhoanao');
    await page.getByRole('button', { name: 'Áp dụng' }).click();

    // Assert
    await expect(page.getByText('Không tìm thấy khóa học phù hợp')).toBeVisible();
    await page.getByRole('button', { name: 'Xóa bộ lọc' }).click();
    await expect(page).toHaveURL(/\/courses$/);
    await expect(page.getByRole('link', { name: /Lập trình web 0/ })).toBeVisible();
  });

  test('filters by Category and paginates', async ({ page }) => {
    // Arrange
    await page.goto('/courses');

    // Act
    await page.getByRole('link', { name: 'Trang sau' }).click();

    // Assert
    await expect(page).toHaveURL(/page=2/);
    await expect(page.getByText('Trang 2 / 2')).toBeVisible();

    // Act
    await page.goto('/courses');
    await page.getByLabel('Category').selectOption({ label: 'Dữ liệu' });
    await page.getByRole('button', { name: 'Áp dụng' }).click();

    // Assert
    await expect(page.getByRole('link', { name: /Lập trình web/ })).toHaveCount(0);
    await expect(page.getByRole('link', { name: /Phân tích dữ liệu 1(?!\d)/ })).toBeVisible();
  });
});
