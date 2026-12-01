import { client } from '@tedu-market/api-client';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CourseListLoadError, fetchCourseList } from './fetch-course-list';

const QUERY = { categoryId: null, searchText: 'react', sort: null, pageNumber: 2 } as const;

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

describe('fetchCourseList', () => {
  beforeEach(() => {
    vi.stubEnv('API_URL', 'https://api.example.com/');
  });
  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it('calls courses and categories with query parameters when API answers', async () => {
    // Arrange
    const fetchMock = vi.fn((request: Request) =>
      Promise.resolve(
        new URL(request.url).pathname === '/api/v1/categories'
          ? jsonResponse([{ categoryId: 'c1', name: 'Web' }])
          : jsonResponse({
              items: [{ courseId: 'k1' }],
              pageNumber: 2,
              pageSize: 12,
              totalCount: 13,
            }),
      ),
    );
    client.setConfig({ fetch: fetchMock as unknown as typeof fetch });

    // Act
    const data = await fetchCourseList(QUERY);

    // Assert
    const urls = fetchMock.mock.calls.map(([request]) => new URL(request.url));
    const coursesUrl = urls.find((url) => url.pathname === '/api/v1/courses');
    expect(coursesUrl?.origin).toBe('https://api.example.com');
    expect(coursesUrl?.searchParams.get('q')).toBe('react');
    expect(coursesUrl?.searchParams.get('pageNumber')).toBe('2');
    expect(coursesUrl?.searchParams.get('pageSize')).toBe('12');
    expect(data.totalCount).toBe(13);
    expect(data.categories).toEqual([{ categoryId: 'c1', name: 'Web' }]);
  });

  it('throws CourseListLoadError when API answers 500', async () => {
    // Arrange
    client.setConfig({
      fetch: () => Promise.resolve(jsonResponse({ title: 'x' }, 500)),
    });

    // Act / Assert
    await expect(fetchCourseList(QUERY)).rejects.toBeInstanceOf(CourseListLoadError);
  });
});
