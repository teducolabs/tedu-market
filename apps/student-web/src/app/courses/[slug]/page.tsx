import type { Metadata } from 'next';
import { notFound } from 'next/navigation';
import { CourseDetailView } from '../../../components/courses/course-detail-view';
import { buildMetaDescription } from '../../../lib/courses/course-description';
import type { PurchaseState } from '../../../components/cart/purchase-action';
import { fetchCourseDetail } from '../../../lib/courses/fetch-course-detail';
import { hasEnrollment } from '../../../lib/courses/fetch-enrollment';
import { getSessionUser } from '../../../lib/session/get-session';

interface CourseDetailPageProps {
  params: Promise<{ slug: string }>;
}

export async function generateMetadata({ params }: CourseDetailPageProps): Promise<Metadata> {
  const { slug } = await params;
  const course = await fetchCourseDetail(slug);
  if (course === null) {
    return { title: 'Không tìm thấy khóa học' };
  }
  const description = buildMetaDescription(course.title, course.description);
  return {
    title: { absolute: `${course.title} | TEDU Market` },
    description,
    alternates: { canonical: `/courses/${course.slug}` },
    openGraph: {
      title: course.title,
      description,
      type: 'website',
      ...(course.thumbnailUrl === null ? {} : { images: [course.thumbnailUrl] }),
    },
  };
}

/** Chi tiết khóa học `/courses/[slug]` (FR-02): render phía server, metadata riêng mỗi khóa. */
export default async function CourseDetailPage({ params }: CourseDetailPageProps) {
  const { slug } = await params;
  const course = await fetchCourseDetail(slug);
  if (course === null) {
    notFound();
  }
  const user = await getSessionUser();
  let purchaseState: PurchaseState = 'Guest';
  if (user !== null) {
    purchaseState = (await hasEnrollment(course.courseId)) ? 'Owned' : 'CanBuy';
  }
  return <CourseDetailView course={course} purchaseState={purchaseState} />;
}
