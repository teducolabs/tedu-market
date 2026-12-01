import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { CourseCard } from './course-card';

const COURSE = {
  courseId: 'k1',
  title: 'Lập trình React',
  slug: 'lap-trinh-react',
  price: 1200000,
  thumbnailUrl: 'https://cdn.example.com/k1.png',
  categoryId: 'c1',
  categoryName: 'Lập trình web',
  instructorProfileId: 'p1',
  instructorDisplayName: 'Nguyễn Văn A',
};

describe('CourseCard', () => {
  it('shows title, Instructor display name, price and links to course detail', () => {
    // Arrange / Act
    render(<CourseCard course={COURSE} />);

    // Assert
    expect(screen.getByRole('link')).toHaveAttribute('href', '/courses/lap-trinh-react');
    expect(screen.getByRole('heading', { name: 'Lập trình React' })).toBeInTheDocument();
    expect(screen.getByText('Nguyễn Văn A')).toBeInTheDocument();
    expect(screen.getByText(/1\.200\.000/)).toBeInTheDocument();
    expect(screen.getByRole('img', { name: 'Lập trình React' })).toHaveAttribute(
      'src',
      'https://cdn.example.com/k1.png',
    );
  });

  it('hides image and Instructor line when course has no thumbnail or display name', () => {
    // Arrange / Act
    render(<CourseCard course={{ ...COURSE, thumbnailUrl: null, instructorDisplayName: null }} />);

    // Assert
    expect(screen.queryByRole('img')).not.toBeInTheDocument();
    expect(screen.queryByText('Nguyễn Văn A')).not.toBeInTheDocument();
  });
});
