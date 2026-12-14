import { expect, test, type Page } from '@playwright/test';
import {
  buildSessionCookies,
  type Session,
} from '../apps/student-web/src/lib/session/session-cookie';

/** Trùng `StudentWeb__SessionSecret` trong playwright.config.ts. */
const SESSION_SECRET = 'e2e-session-secret-e2e-session-secret';
/** Khóa Học viên "owner" đã có Enrollment (fake-catalog-api.mjs, OWNED_COURSE_SLUG) và khóa không sở hữu. */
const OWNED_COURSE_ID = '00000000-0000-4000-8000-000000000002';
const OTHER_COURSE_ID = '00000000-0000-4000-8000-000000000000';

async function signInAs(page: Page, accessToken: string): Promise<void> {
  const session: Session = {
    accessToken,
    idToken: 'e2e-id-token',
    refreshToken: null,
    expiresAt: Math.floor(Date.now() / 1000) + 3600,
    name: 'Học viên E2E',
    email: 'hoc-vien@example.com',
  };
  const baseURL = test.info().project.use.baseURL ?? '';
  await page
    .context()
    .addCookies(
      buildSessionCookies(session, SESSION_SECRET).map((cookie) => ({ ...cookie, url: baseURL })),
    );
}

test.describe('Luồng: Học (Học viên, Khách xem thử)', () => {
  test('lets a guest watch a preview lesson without signing in and asks to sign in for others', async ({
    page,
  }) => {
    // Arrange
    const playlistRequest = page.waitForRequest(
      /\/api\/v1\/video-playback\/token-l1\/playlist\.m3u8/,
    );

    // Act
    await page.goto(`/learn/${OTHER_COURSE_ID}`);

    // Assert
    await expect(page.getByLabel('Video bài học')).toBeVisible();
    await playlistRequest;
    await page.getByRole('link', { name: /Bài chính/ }).click();
    await expect(
      page.getByRole('main').getByRole('button', { name: 'Đăng nhập bằng Google' }),
    ).toBeVisible();
    await expect(page.getByLabel('Video bài học')).toHaveCount(0);
  });

  test('plays every lesson of an enrolled course and shows processing and failed states', async ({
    page,
  }) => {
    // Arrange
    await signInAs(page, 'e2e-learning-owner');

    // Act
    await page.goto(`/learn/${OWNED_COURSE_ID}?lesson=l4`);

    // Assert
    await expect(page.getByText('Video đang được xử lý, bạn quay lại sau nhé')).toBeVisible();
    await page.getByRole('link', { name: /Bài bị lỗi video/ }).click();
    await expect(page.getByText('Video này đang gặp sự cố')).toBeVisible();
    await page.getByRole('link', { name: /Bài chính/ }).click();
    await expect(page.getByLabel('Video bài học')).toBeVisible();
    await expect(page.getByText(/mua khóa học/)).toHaveCount(0);
  });

  test('sends a video error report and turns the button into Đã gửi báo lỗi', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-learning-owner');
    await page.goto(`/learn/${OWNED_COURSE_ID}?lesson=l3`);

    // Act
    await page.getByRole('button', { name: 'Gửi báo lỗi' }).click();

    // Assert
    await expect(page.getByText('Đã gửi báo lỗi cho Admin')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Đã gửi báo lỗi' })).toBeDisabled();
  });

  test('asks a signed-in student without an Enrollment to buy the course', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-learning-other');

    // Act
    await page.goto(`/learn/${OTHER_COURSE_ID}?lesson=l2`);

    // Assert
    await expect(page.getByText('Bạn cần mua khóa học này để xem bài học')).toBeVisible();
    await page.getByRole('link', { name: 'Xem khóa học' }).click();
    await expect(page).toHaveURL(/\/courses\/khoa-hoc-0$/);
  });

  test('opens the Trang học from Khóa học của tôi and from a preview lesson on the course detail', async ({
    page,
  }) => {
    // Arrange
    await signInAs(page, 'e2e-learning-owner');

    // Act
    await page.goto('/my-courses');
    await page.getByRole('link', { name: /Lập trình web 2/ }).click();

    // Assert
    await expect(page).toHaveURL(new RegExp(`/learn/${OWNED_COURSE_ID}$`));
    await page.goto('/courses/khoa-hoc-0');
    await page.getByRole('link', { name: 'Bài mở đầu' }).click();
    await expect(page).toHaveURL(new RegExp(`/learn/${OTHER_COURSE_ID}\\?lesson=l1`));
  });

  test('moves between lessons with the keyboard', async ({ page }) => {
    // Arrange
    await signInAs(page, 'e2e-learning-owner');
    await page.goto(`/learn/${OWNED_COURSE_ID}`);

    // Act
    await page.getByRole('link', { name: /Bài chính/ }).focus();
    await page.keyboard.press('Enter');

    // Assert
    await expect(page).toHaveURL(/lesson=l2/);
    await expect(page.getByRole('link', { name: /Bài chính/ })).toHaveAttribute(
      'aria-current',
      'true',
    );
  });
});
