import { describe, expect, it } from 'vitest';
import { getLearningPath, getLessonAccess, pickLesson } from './learning-lesson';

const lesson = (lessonId: string, isPreview = false) => ({
  lessonId,
  lessonTitle: lessonId,
  lessonOrder: 1,
  isPreview,
  videoProcessingStatus: 'Ready',
  hasReportedVideoError: false,
});

describe('pickLesson', () => {
  const lessons = [lesson('a'), lesson('b')];

  it('returns the lesson named in the URL', () => {
    expect(pickLesson(lessons, 'b')?.lessonId).toBe('b');
  });

  it('falls back to the first lesson when the id is missing or unknown', () => {
    expect(pickLesson(lessons, undefined)?.lessonId).toBe('a');
    expect(pickLesson(lessons, 'zzz')?.lessonId).toBe('a');
  });

  it('returns null for a course without lessons', () => {
    expect(pickLesson([], undefined)).toBeNull();
  });
});

describe('getLessonAccess', () => {
  it.each([
    [true, false, false, 'Playable'],
    [false, true, false, 'Playable'],
    [false, false, false, 'SignInRequired'],
    [false, false, true, 'PurchaseRequired'],
  ])(
    'enrolled=%s preview=%s signedIn=%s → %s',
    (hasEnrollment, isPreview, isSignedIn, expected) => {
      expect(getLessonAccess(lesson('a', isPreview), hasEnrollment, isSignedIn)).toBe(expected);
    },
  );
});

describe('getLearningPath', () => {
  it('builds the Trang học path with an optional lesson', () => {
    expect(getLearningPath('k1')).toBe('/learn/k1');
    expect(getLearningPath('k1', 'b1')).toBe('/learn/k1?lesson=b1');
  });
});
