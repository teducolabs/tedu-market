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
  status: 'Draft' | 'PendingApproval' | 'Published' | 'Rejected';
  thumbnailUrl: string | null;
  rejectionReason: string | null;
}

const fakeCourse = (
  id: string,
  title: string,
  status: FakeCourse['status'],
  rejectionReason: string | null = null,
): FakeCourse => ({
  courseId: id,
  instructorProfileId: 'p-1',
  categoryId: 'cat-1',
  title,
  slug: id,
  description: null,
  price: 499000,
  status,
  thumbnailUrl: null,
  rejectionReason,
});

const lessonOf = (courseId: string) => [
  {
    lessonId: `${courseId}-l1`,
    courseId,
    lessonTitle: 'Giới thiệu',
    lessonOrder: 1,
    isPreview: false,
  },
];

/** API giả giữ khóa trong bộ nhớ: Gửi duyệt/Gửi lại/Duyệt/Từ chối đổi trạng thái, danh sách quản trị đọc lại trạng thái mới. */
async function mockCourseApi(page: Page, courses: FakeCourse[]): Promise<void> {
  await page.route(`${FAKE_API_URL}/api/v1/categories**`, async (route) => {
    await route.fulfill({
      headers: CORS_HEADERS,
      json: [{ categoryId: 'cat-1', name: 'Lập trình' }],
    });
  });
  await page.route(`${FAKE_API_URL}/api/v1/managed-courses**`, async (route) => {
    const status = new URL(route.request().url()).searchParams.get('status');
    const items = courses
      .filter((item) => status === null || item.status === status)
      .map((item) => ({
        ...item,
        categoryName: 'Lập trình',
        instructorDisplayName: 'Cô Lan',
        updatedAt: '2026-11-30T17:05:00Z',
      }));
    await route.fulfill({
      headers: CORS_HEADERS,
      json: { items, pageNumber: 1, pageSize: 20, totalCount: items.length },
    });
  });
  await page.route(`${FAKE_API_URL}/api/v1/courses/**`, async (route) => {
    const request = route.request();
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    const [, , , , courseId, action] = new URL(request.url()).pathname.split('/');
    const target = courses.find((item) => item.courseId === courseId);
    if (target === undefined) {
      await route.fulfill({ status: 404, headers: CORS_HEADERS });
      return;
    }
    if (action === 'lessons') {
      await route.fulfill({ headers: CORS_HEADERS, json: lessonOf(target.courseId) });
      return;
    }
    if (action === 'rejections') {
      await route.fulfill({ headers: CORS_HEADERS, json: [] });
      return;
    }
    if (request.method() === 'POST') {
      if (action === 'submission' || action === 'resubmission') {
        target.status = 'PendingApproval';
      } else if (target.status !== 'PendingApproval') {
        await route.fulfill({
          status: 400,
          headers: CORS_HEADERS,
          json: { errorCode: 'INVALID_COURSE_STATUS' },
        });
        return;
      } else if (action === 'approval') {
        target.status = 'Published';
      } else {
        target.status = 'Rejected';
        target.rejectionReason = (
          request.postDataJSON() as { rejectionReason: string }
        ).rejectionReason;
      }
    }
    await route.fulfill({ headers: CORS_HEADERS, json: target });
  });
}

test.describe('Luồng: Instructor Gửi duyệt và Gửi lại Khóa học', () => {
  test('submits a Draft course and shows that Admin will review it', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockCourseApi(page, [fakeCourse('c1', 'C# cơ bản', 'Draft')]);
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await page.getByRole('button', { name: 'Sửa Khóa học C# cơ bản' }).click();

    // Act
    const submit = page.getByRole('button', { name: 'Gửi duyệt' });
    await expect(submit).toBeEnabled();
    await submit.click();

    // Assert
    await expect(
      page.getByText('Admin sẽ duyệt khóa này. Bạn không cần làm gì thêm.'),
    ).toBeVisible();
    await expect(page.getByRole('button', { name: 'Gửi duyệt' })).toHaveCount(0);
  });

  test('shows the Lý do từ chối banner of a Rejected course and resubmits it', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockCourseApi(page, [fakeCourse('c1', 'C# cơ bản', 'Rejected', 'Thiếu mô tả')]);
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await page.getByRole('button', { name: 'Sửa Khóa học C# cơ bản' }).click();
    await expect(page.getByText('Lý do từ chối: Thiếu mô tả')).toBeVisible();

    // Act
    await page.getByRole('button', { name: 'Gửi lại' }).click();

    // Assert
    await expect(
      page.getByText('Admin sẽ duyệt khóa này. Bạn không cần làm gì thêm.'),
    ).toBeVisible();
  });
});

test.describe('Luồng: Admin Duyệt khóa học', () => {
  test('rejects with a required reason and approves another course from the queue', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Admin');
    await mockCourseApi(page, [
      fakeCourse('c1', 'C# cơ bản', 'PendingApproval'),
      fakeCourse('c2', 'SQL nâng cao', 'PendingApproval'),
    ]);
    await page.getByRole('link', { name: 'Duyệt khóa học' }).click();
    await expect(page.getByRole('link', { name: 'C# cơ bản' })).toBeVisible();

    // Act: Từ chối để trống lý do thì modal không đóng
    await page.getByRole('button', { name: 'Từ chối Khóa học C# cơ bản' }).click();
    const dialog = page.getByRole('dialog', { name: 'Từ chối khóa học này?' });
    await dialog.getByRole('button', { name: 'Từ chối khóa' }).click();
    await expect(dialog.getByText('Bạn cần nhập Lý do từ chối')).toBeVisible();

    // Act: nhập lý do rồi từ chối
    await dialog.getByLabel(/Lý do từ chối/).fill('Thiếu mô tả');
    await dialog.getByRole('button', { name: 'Từ chối khóa' }).click();

    // Assert
    await expect(page.getByText('Đã từ chối khóa học')).toBeVisible();
    await expect(page.getByRole('link', { name: 'C# cơ bản' })).toHaveCount(0);

    // Act: duyệt khóa còn lại
    await page.getByRole('button', { name: 'Duyệt Khóa học SQL nâng cao' }).click();

    // Assert
    await expect(page.getByText('Đã duyệt khóa học')).toBeVisible();
    await expect(page.getByText('Không có khóa nào đang chờ duyệt')).toBeVisible();
  });
});
