import { expect, test, type Page } from '@playwright/test';
import { FAKE_API_URL, signInAs } from './admin-app-oidc';

const CORS_HEADERS = {
  'access-control-allow-origin': '*',
  'access-control-allow-headers': '*',
  'access-control-allow-methods': '*',
};

interface FakeCourse {
  courseId: string;
  instructorProfileId: string;
  categoryId: string;
  title: string;
  slug: string;
  description: string | null;
  price: number;
  status: string;
  thumbnailUrl: string | null;
  rejectionReason: string | null;
}

/** Chặn API Khóa học và Category: giữ danh sách trong bộ nhớ, lưu xong thì danh sách đổi ngay. */
async function mockCourseApi(page: Page, courses: FakeCourse[]): Promise<FakeCourse[]> {
  await page.route(`${FAKE_API_URL}/api/v1/categories**`, async (route) => {
    await route.fulfill({
      headers: CORS_HEADERS,
      json: [{ categoryId: 'cat-1', name: 'Lập trình' }],
    });
  });
  await page.route(`${FAKE_API_URL}/api/v1/managed-courses**`, async (route) => {
    if (route.request().method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    await route.fulfill({
      headers: CORS_HEADERS,
      json: {
        items: courses.map((course) => ({
          ...course,
          categoryName: 'Lập trình',
          instructorDisplayName: 'Cô Lan',
          updatedAt: '2026-11-30T17:05:00Z',
        })),
        pageNumber: 1,
        pageSize: 20,
        totalCount: courses.length,
      },
    });
  });
  await page.route(`${FAKE_API_URL}/api/v1/courses**`, async (route) => {
    const request = route.request();
    const courseId = new URL(request.url()).pathname.split('/')[4];
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    if (request.method() === 'GET') {
      await route.fulfill({
        headers: CORS_HEADERS,
        json: courses.find((course) => course.courseId === courseId),
      });
      return;
    }
    const body = request.postDataJSON() as Partial<FakeCourse>;
    if (request.method() === 'POST') {
      const created: FakeCourse = {
        courseId: `course-${String(courses.length + 1)}`,
        instructorProfileId: 'p-1',
        categoryId: body.categoryId ?? '',
        title: body.title ?? '',
        slug: 'khoa-moi',
        description: body.description ?? null,
        price: Number(body.price),
        status: 'Draft',
        thumbnailUrl: null,
        rejectionReason: null,
      };
      courses.unshift(created);
      await route.fulfill({ status: 201, headers: CORS_HEADERS, json: created });
      return;
    }
    const index = courses.findIndex((course) => course.courseId === courseId);
    const current = courses[index];
    if (current === undefined) {
      await route.fulfill({ status: 404, headers: CORS_HEADERS });
      return;
    }
    courses[index] = { ...current, title: body.title ?? current.title, price: Number(body.price) };
    await route.fulfill({ headers: CORS_HEADERS, json: courses[index] });
  });
  return courses;
}

const publishedCourse: FakeCourse = {
  courseId: 'course-1',
  instructorProfileId: 'p-1',
  categoryId: 'cat-1',
  title: 'C# cơ bản',
  slug: 'c-co-ban',
  description: null,
  price: 499000,
  status: 'Published',
  thumbnailUrl: null,
  rejectionReason: null,
};

test.describe('Luồng: Instructor tạo và sửa Khóa học', () => {
  test('lists the new Draft course right after saving the form', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockCourseApi(page, []);
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await expect(page.getByText('Bạn chưa có khóa học nào')).toBeVisible();

    // Act
    await page.getByRole('button', { name: 'Tạo khóa học' }).first().click();
    const form = page.getByRole('form', { name: 'Tạo Khóa học' });
    await form.getByLabel(/Tiêu đề khóa học/).fill('Docker thực chiến');
    await form.getByLabel(/Category/).selectOption('cat-1');
    await form.getByLabel(/Giá/).fill('1200000');
    await expect(form.getByLabel(/Giá/)).toHaveValue('1.200.000');
    await page.getByRole('button', { name: 'Lưu' }).click();

    // Assert
    await expect(page.getByText('Đã lưu')).toBeVisible();
    await expect(page.getByText('Docker thực chiến')).toBeVisible();
    await expect(page.getByRole('table').getByText('Chưa đăng')).toBeVisible();
  });

  test('shows the consequences modal before saving a Published course and saves after confirming', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockCourseApi(page, [{ ...publishedCourse }]);
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await page.getByRole('button', { name: 'Sửa Khóa học C# cơ bản' }).click();
    // Chờ form hiện rồi mới nhập: màn Danh sách cũng có ô cùng nhãn "Tiêu đề khóa học".
    await page
      .getByRole('form', { name: 'Sửa Khóa học' })
      .getByLabel(/Tiêu đề khóa học/)
      .fill('C# nâng cao');

    // Act
    await page.getByRole('button', { name: 'Lưu' }).click();

    // Assert
    const dialog = page.getByRole('dialog');
    await expect(dialog).toContainText('Khóa sẽ ẩn với Khách cho đến khi Admin duyệt');
    await expect(dialog).toContainText('Học viên đã mua vẫn học bản đã duyệt gần nhất');
    await dialog.getByRole('button', { name: 'Lưu thay đổi' }).click();
    await expect(page.getByText('Đã lưu')).toBeVisible();
    await expect(page.getByText('C# nâng cao')).toBeVisible();
  });

  test('shows required errors under the fields without saving an empty form', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockCourseApi(page, []);
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await page.getByRole('button', { name: 'Tạo khóa học' }).first().click();

    // Act
    await page.getByRole('button', { name: 'Lưu' }).click();

    // Assert
    await expect(page.getByText('Bạn cần nhập Tiêu đề khóa học')).toBeVisible();
    await expect(page.getByText('Bạn cần chọn Category')).toBeVisible();
    await expect(page.getByText('Bạn cần nhập Giá')).toBeVisible();
    await expect(page.getByLabel(/Tiêu đề khóa học/)).toBeFocused();
  });

  test('asks before leaving a form with unsaved changes', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockCourseApi(page, []);
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await page.getByRole('button', { name: 'Tạo khóa học' }).first().click();
    // Chờ form hiện rồi mới nhập: màn Danh sách cũng có ô cùng nhãn "Tiêu đề khóa học".
    await page
      .getByRole('form', { name: 'Tạo Khóa học' })
      .getByLabel(/Tiêu đề khóa học/)
      .fill('Chưa lưu');

    // Act
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();

    // Assert
    const dialog = page.getByRole('dialog');
    await expect(dialog).toContainText('Rời trang mà chưa lưu?');
    await dialog.getByRole('button', { name: 'Rời trang' }).click();
    await expect(page.getByRole('heading', { name: 'Khóa học' })).toBeVisible();
  });

  test('sends the status filter, search text and sort to the list api', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockCourseApi(page, [{ ...publishedCourse }]);
    const requests: URL[] = [];
    page.on('request', (request) => {
      if (request.url().includes('/api/v1/managed-courses')) {
        requests.push(new URL(request.url()));
      }
    });
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await expect(page.getByText('C# cơ bản')).toBeVisible();

    // Act
    await page.getByLabel('Trạng thái').selectOption('Published');
    await page.getByLabel('Tiêu đề khóa học').fill('c#');
    await page.getByRole('button', { name: 'Tìm' }).click();
    await page.getByRole('columnheader', { name: /Giá/ }).getByRole('button').click();

    // Assert
    await expect.poll(() => requests.at(-1)?.searchParams.get('sort')).toBe('priceAsc');
    expect(requests.at(-1)?.searchParams.get('status')).toBe('Published');
    expect(requests.at(-1)?.searchParams.get('q')).toBe('c#');
  });
});
