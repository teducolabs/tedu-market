import type { Metadata } from 'next';
import { notFound } from 'next/navigation';
import { LearningView } from '../../../components/learning/learning-view';
import { fetchLearningCourse } from '../../../lib/learning/fetch-learning-course';
import { getSessionUser } from '../../../lib/session/get-session';

export const metadata: Metadata = { title: 'Trang học', robots: { index: false } };

interface LearningPageProps {
  params: Promise<{ courseId: string }>;
  searchParams: Promise<{ lesson?: string | string[] }>;
}

/** Trang học `/learn/[courseId]?lesson=` (FR-16, FR-34, FR-46): Khách vào được Bài học xem thử, Bài học khác tùy Enrollment (API quyết định). */
export default async function LearningPage({ params, searchParams }: LearningPageProps) {
  const { courseId } = await params;
  const { lesson } = await searchParams;
  const course = await fetchLearningCourse(courseId);
  if (course === null) {
    notFound();
  }
  const user = await getSessionUser();
  return (
    <LearningView
      course={course}
      lessonId={typeof lesson === 'string' ? lesson : undefined}
      isSignedIn={user !== null}
    />
  );
}
