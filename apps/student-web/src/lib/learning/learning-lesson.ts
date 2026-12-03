import type { LearningLessonDto } from '@tedu-market/api-client';

/** Bài học đang xem: theo `lessonId` trên URL, không hợp lệ hoặc thiếu thì Bài học đầu tiên; khóa rỗng thì `null`. */
export function pickLesson(
  lessons: LearningLessonDto[],
  lessonId: string | undefined,
): LearningLessonDto | null {
  return lessons.find((lesson) => lesson.lessonId === lessonId) ?? lessons[0] ?? null;
}

export type LessonAccess = 'Playable' | 'SignInRequired' | 'PurchaseRequired';

/** Người xem có phát được Bài học không: có Enrollment hoặc Bài học xem thử (FR-16, FR-46); Khách thì được mời đăng nhập, Học viên chưa mua thì được mời mua. */
export function getLessonAccess(
  lesson: LearningLessonDto,
  hasEnrollment: boolean,
  isSignedIn: boolean,
): LessonAccess {
  if (hasEnrollment || lesson.isPreview) {
    return 'Playable';
  }
  return isSignedIn ? 'PurchaseRequired' : 'SignInRequired';
}

/** Đường dẫn Trang học của một Bài học. */
export function getLearningPath(courseId: string, lessonId?: string): string {
  const base = `/learn/${courseId}`;
  return lessonId === undefined ? base : `${base}?lesson=${lessonId}`;
}
