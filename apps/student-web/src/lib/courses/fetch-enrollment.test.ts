import { client } from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import { hasEnrollment } from './fetch-enrollment';

vi.mock('../session/authorized-request', () => ({ getAuthorizedRequestOptions: vi.fn() }));

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

describe('hasEnrollment', () => {
  beforeEach(() => {
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue({
      baseUrl: 'https://api.example.com',
      headers: { Authorization: 'Bearer token-1' },
    });
  });

  it('returns true when the course is in Khóa học của tôi', async () => {
    // Arrange
    client.setConfig({
      fetch: () => Promise.resolve(jsonResponse([{ courseId: 'k1' }, { courseId: 'k2' }])),
    });

    // Act / Assert
    await expect(hasEnrollment('k2')).resolves.toBe(true);
  });

  it('returns false when the course is not in Khóa học của tôi', async () => {
    // Arrange
    client.setConfig({ fetch: () => Promise.resolve(jsonResponse([{ courseId: 'k1' }])) });

    // Act / Assert
    await expect(hasEnrollment('k9')).resolves.toBe(false);
  });

  it('returns false without calling the API for a guest', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);
    const fetchMock = vi.fn();
    client.setConfig({ fetch: fetchMock });

    // Act
    const isOwned = await hasEnrollment('k1');

    // Assert
    expect(isOwned).toBe(false);
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('returns false when the API fails so the page still shows the buy button', async () => {
    // Arrange
    client.setConfig({ fetch: () => Promise.resolve(jsonResponse({}, 500)) });

    // Act / Assert
    await expect(hasEnrollment('k1')).resolves.toBe(false);
  });
});
