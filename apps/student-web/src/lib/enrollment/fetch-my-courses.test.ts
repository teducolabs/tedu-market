import { client } from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import { fetchMyCourses, MyCoursesLoadError } from './fetch-my-courses';

vi.mock('../session/authorized-request', () => ({ getAuthorizedRequestOptions: vi.fn() }));

const AUTHORIZED = {
  baseUrl: 'https://api.example.com',
  headers: { Authorization: 'Bearer token-1' },
};

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

describe('fetchMyCourses', () => {
  beforeEach(() => {
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(AUTHORIZED);
  });

  it('calls the API with the bearer token and returns the courses', async () => {
    // Arrange
    const fetchMock = vi.fn<(request: Request) => Promise<Response>>(() =>
      Promise.resolve(jsonResponse([{ courseId: 'k1', title: 'React' }])),
    );
    client.setConfig({ fetch: fetchMock as unknown as typeof fetch });

    // Act
    const courses = await fetchMyCourses();

    // Assert
    const request = fetchMock.mock.calls[0]?.[0];
    expect(request?.url).toBe('https://api.example.com/api/v1/my-courses');
    expect(request?.headers.get('Authorization')).toBe('Bearer token-1');
    expect(courses).toHaveLength(1);
  });

  it('returns null without calling the API when the visitor is a guest', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);
    const fetchMock = vi.fn();
    client.setConfig({ fetch: fetchMock });

    // Act
    const courses = await fetchMyCourses();

    // Assert
    expect(courses).toBeNull();
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('returns null when the API answers 401', async () => {
    // Arrange
    client.setConfig({
      fetch: () => Promise.resolve(new Response(null, { status: 401 })),
    });

    // Act
    const courses = await fetchMyCourses();

    // Assert
    expect(courses).toBeNull();
  });

  it('throws MyCoursesLoadError when the API fails', async () => {
    // Arrange
    client.setConfig({
      fetch: () => Promise.resolve(new Response(null, { status: 500 })),
    });

    // Act / Assert
    await expect(fetchMyCourses()).rejects.toBeInstanceOf(MyCoursesLoadError);
  });
});
