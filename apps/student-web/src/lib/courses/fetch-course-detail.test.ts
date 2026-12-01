import { client } from '@tedu-market/api-client';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CourseDetailLoadError, fetchCourseDetail } from './fetch-course-detail';

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

function stubFetch(response: Response) {
  const fetchMock = vi.fn(() => Promise.resolve(response));
  client.setConfig({ fetch: fetchMock });
  return fetchMock;
}

describe('fetchCourseDetail', () => {
  beforeEach(() => {
    vi.stubEnv('API_URL', 'https://api.example.com/');
  });
  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it('requests the course by Slug and returns the detail when API answers', async () => {
    // Arrange
    const fetchMock = stubFetch(jsonResponse({ courseId: 'k1', slug: 'khoa-hoc-a' }));

    // Act
    const data = await fetchCourseDetail('khoa-hoc-a');

    // Assert
    expect(data).toMatchObject({ courseId: 'k1' });
    const request = (fetchMock.mock.calls[0] as unknown as [Request])[0];
    expect(request.url).toBe('https://api.example.com/api/v1/courses/khoa-hoc-a');
  });

  it('returns null when API answers 404 for an unknown or unpublished Slug', async () => {
    // Arrange
    stubFetch(jsonResponse({}, 404));

    // Act / Assert
    await expect(fetchCourseDetail('khong-co')).resolves.toBeNull();
  });

  it('throws CourseDetailLoadError when API answers a server error', async () => {
    // Arrange
    stubFetch(jsonResponse({}, 500));

    // Act / Assert
    await expect(fetchCourseDetail('loi-server')).rejects.toBeInstanceOf(CourseDetailLoadError);
  });
});
