import { client } from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import { fetchLearningCourse, LearningCourseLoadError } from './fetch-learning-course';

vi.mock('../session/authorized-request', () => ({ getAuthorizedRequestOptions: vi.fn() }));

describe('fetchLearningCourse', () => {
  beforeEach(() => {
    vi.stubEnv('API_URL', 'https://api.example.com');
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue({
      baseUrl: 'https://api.example.com',
      headers: { Authorization: 'Bearer token-1' },
    });
  });

  it('calls the learning endpoint with the bearer token and returns the course', async () => {
    // Arrange
    const fetchMock = vi.fn<(request: Request) => Promise<Response>>(() =>
      Promise.resolve(Response.json({ courseId: 'k1', lessons: [] })),
    );
    client.setConfig({ fetch: fetchMock as unknown as typeof fetch });

    // Act
    const course = await fetchLearningCourse('k1');

    // Assert
    const request = fetchMock.mock.calls[0]?.[0];
    expect(request?.url).toBe('https://api.example.com/api/v1/courses/k1/learning');
    expect(request?.headers.get('Authorization')).toBe('Bearer token-1');
    expect(course?.courseId).toBe('k1');
  });

  it('calls the API without a token for a guest', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);
    const fetchMock = vi.fn<(request: Request) => Promise<Response>>(() =>
      Promise.resolve(Response.json({ courseId: 'k1', lessons: [] })),
    );
    client.setConfig({ fetch: fetchMock as unknown as typeof fetch });

    // Act
    await fetchLearningCourse('k1');

    // Assert
    expect(fetchMock.mock.calls[0]?.[0].headers.get('Authorization')).toBeNull();
  });

  it('returns null when the API answers 404', async () => {
    // Arrange
    client.setConfig({ fetch: () => Promise.resolve(new Response(null, { status: 404 })) });

    // Act / Assert
    expect(await fetchLearningCourse('k1')).toBeNull();
  });

  it('throws LearningCourseLoadError on other failures', async () => {
    // Arrange
    client.setConfig({ fetch: () => Promise.resolve(new Response(null, { status: 500 })) });

    // Act / Assert
    await expect(fetchLearningCourse('k1')).rejects.toBeInstanceOf(LearningCourseLoadError);
  });
});
