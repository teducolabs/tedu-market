import { expect, test, type Page } from '@playwright/test';
import { FAKE_API_URL, signInAs } from './admin-app-oidc';

const CORS_HEADERS = {
  'access-control-allow-origin': '*',
  'access-control-allow-headers': '*',
  'access-control-allow-methods': '*',
};

interface FakeLesson {
  lessonId: string;
  courseId: string;
  lessonTitle: string;
  lessonOrder: number;
  isPreview: boolean;
}

const course = {
  courseId: 'course-1',
  instructorProfileId: 'p-1',
  categoryId: 'cat-1',
  title: 'C# cơ bản',
  slug: 'c-co-ban',
  description: null,
  price: 499000,
  status: 'Draft',
  thumbnailUrl: null,
  rejectionReason: null,
};

const lesson = (id: string, order: number): FakeLesson => ({
  lessonId: id,
  courseId: 'course-1',
  lessonTitle: `Bài ${id}`,
  lessonOrder: order,
  isPreview: false,
});

/** Chặn API Bài học: danh sách giữ trong bộ nhớ nên tải lại trang đọc lại đúng thứ tự và cờ đã lưu. */
async function mockLessonApi(page: Page, lessons: FakeLesson[]): Promise<void> {
  await page.route(`${FAKE_API_URL}/api/v1/categories**`, async (route) => {
    await route.fulfill({
      headers: CORS_HEADERS,
      json: [{ categoryId: 'cat-1', name: 'Lập trình' }],
    });
  });
  await page.route(`${FAKE_API_URL}/api/v1/managed-courses**`, async (route) => {
    await route.fulfill({
      headers: CORS_HEADERS,
      json: {
        items: [
          {
            ...course,
            categoryName: 'Lập trình',
            instructorDisplayName: 'Cô Lan',
            updatedAt: '2026-11-30T17:05:00Z',
          },
        ],
        pageNumber: 1,
        pageSize: 20,
        totalCount: 1,
      },
    });
  });
  await page.route(`${FAKE_API_URL}/api/v1/courses/**`, async (route) => {
    const request = route.request();
    const segments = new URL(request.url()).pathname.split('/');
    if (request.method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers: CORS_HEADERS });
      return;
    }
    if (segments.length === 5) {
      await route.fulfill({ headers: CORS_HEADERS, json: course });
      return;
    }
    const tail = segments.slice(6);
    if (tail[0] === 'order') {
      const ids = (request.postDataJSON() as { lessonIds: string[] }).lessonIds;
      const reordered = ids.flatMap((id, index) => {
        const found = lessons.find((item) => item.lessonId === id);
        return found === undefined ? [] : [{ ...found, lessonOrder: index + 1 }];
      });
      lessons.splice(0, lessons.length, ...reordered);
      await route.fulfill({ headers: CORS_HEADERS, json: lessons });
      return;
    }
    if (tail[1] === 'preview') {
      const target = lessons.find((item) => item.lessonId === tail[0]);
      if (target === undefined) {
        await route.fulfill({ status: 404, headers: CORS_HEADERS });
        return;
      }
      target.isPreview = (request.postDataJSON() as { isPreview: boolean }).isPreview;
      await route.fulfill({ headers: CORS_HEADERS, json: target });
      return;
    }
    if (request.method() === 'POST') {
      const created = {
        ...lesson(`new-${String(lessons.length + 1)}`, lessons.length + 1),
        lessonTitle: (request.postDataJSON() as { lessonTitle: string }).lessonTitle,
      };
      lessons.push(created);
      await route.fulfill({ status: 201, headers: CORS_HEADERS, json: created });
      return;
    }
    await route.fulfill({ headers: CORS_HEADERS, json: lessons });
  });
}

const lessonTitles = (page: Page) =>
  page.getByRole('list', { name: 'Danh sách Bài học' }).getByRole('listitem');

/** Rời màn hình Bài học rồi mở lại trong app: danh sách đọc lại từ API giả (phiên đăng nhập giả không sống qua tải lại trang). */
async function reopenLessons(page: Page): Promise<void> {
  await page.getByRole('button', { name: 'Quay lại' }).click();
  await page.getByRole('button', { name: 'Bài học của Khóa học C# cơ bản' }).click();
  await expect(lessonTitles(page).first()).toBeVisible();
}

test.describe('Luồng: Instructor thêm Bài học, sắp xếp và đánh dấu Xem thử', () => {
  test('keeps the dragged order after leaving and reopening the lessons', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockLessonApi(page, [lesson('a', 1), lesson('b', 2), lesson('c', 3)]);
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await page.getByRole('button', { name: 'Bài học của Khóa học C# cơ bản' }).click();
    await expect(lessonTitles(page)).toHaveCount(3);

    // Act
    await lessonTitles(page).nth(0).dragTo(lessonTitles(page).nth(2));
    await expect(lessonTitles(page).nth(2)).toContainText('Bài a');
    await reopenLessons(page);

    // Assert
    await expect(lessonTitles(page).nth(0)).toContainText('Bài b');
    await expect(lessonTitles(page).nth(1)).toContainText('Bài c');
    await expect(lessonTitles(page).nth(2)).toContainText('Bài a');
  });

  test('shows the Xem thử badge after marking a lesson and keeps it after reopening', async ({
    page,
  }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockLessonApi(page, [lesson('a', 1), lesson('b', 2)]);
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await page.getByRole('button', { name: 'Bài học của Khóa học C# cơ bản' }).click();
    await expect(lessonTitles(page)).toHaveCount(2);

    // Act
    await page.getByRole('checkbox', { name: 'Bài học xem thử: Bài b' }).click();

    // Assert
    await expect(
      lessonTitles(page).nth(1).getByText('Xem thử', { exact: true }).first(),
    ).toBeVisible();
    await reopenLessons(page);
    await expect(
      lessonTitles(page)
        .nth(1)
        .locator('span', { hasText: /^Xem thử$/ }),
    ).toBeVisible();
    await expect(
      lessonTitles(page)
        .nth(0)
        .locator('span', { hasText: /^Xem thử$/ }),
    ).toHaveCount(0);
  });

  test('adds a lesson at the end of the list', async ({ page }) => {
    // Arrange
    await page.setViewportSize({ width: 1280, height: 800 });
    await signInAs(page, 'Instructor');
    await mockLessonApi(page, [lesson('a', 1)]);
    await page.getByRole('link', { name: 'Khóa học', exact: true }).click();
    await page.getByRole('button', { name: 'Bài học của Khóa học C# cơ bản' }).click();
    await expect(lessonTitles(page)).toHaveCount(1);

    // Act
    await page.getByLabel(/Tiêu đề bài học/).fill('Giới thiệu LINQ');
    await page.getByRole('button', { name: 'Thêm Bài học' }).click();

    // Assert
    await expect(lessonTitles(page)).toHaveCount(2);
    await expect(lessonTitles(page).nth(1)).toContainText('Giới thiệu LINQ');
  });
});
