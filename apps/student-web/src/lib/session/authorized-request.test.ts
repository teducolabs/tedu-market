import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from './authorized-request';
import { getSession } from './get-session';

vi.mock('./get-session', () => ({ getSession: vi.fn() }));

describe('getAuthorizedRequestOptions', () => {
  beforeEach(() => {
    vi.stubEnv('API_URL', 'https://api.example.com/');
  });

  it('returns the base URL and bearer header when a session exists', async () => {
    // Arrange
    vi.mocked(getSession).mockResolvedValue({
      accessToken: 'token-1',
      idToken: 'id',
      refreshToken: null,
      expiresAt: 9999999999,
      name: 'A',
      email: 'a@example.com',
    });

    // Act
    const options = await getAuthorizedRequestOptions();

    // Assert
    expect(options).toEqual({
      baseUrl: 'https://api.example.com',
      headers: { Authorization: 'Bearer token-1' },
    });
  });

  it('returns null when there is no session', async () => {
    // Arrange
    vi.mocked(getSession).mockResolvedValue(null);

    // Act / Assert
    await expect(getAuthorizedRequestOptions()).resolves.toBeNull();
  });
});
