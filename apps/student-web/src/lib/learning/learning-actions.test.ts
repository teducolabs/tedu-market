import { client } from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import { requestPlayback, sendVideoErrorReport } from './learning-actions';

vi.mock('../session/authorized-request', () => ({ getAuthorizedRequestOptions: vi.fn() }));

const AUTHORIZED = {
  baseUrl: 'https://api.example.com',
  headers: { Authorization: 'Bearer token-1' },
};

describe('requestPlayback', () => {
  beforeEach(() => {
    vi.stubEnv('API_URL', 'https://api.example.com/');
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(AUTHORIZED);
  });

  it('returns the absolute playlist URL so the browser can load it without headers', async () => {
    // Arrange
    client.setConfig({
      fetch: () =>
        Promise.resolve(
          Response.json({
            playlistUrl: '/api/v1/video-playback/tok/playlist.m3u8',
            expiresAt: 'x',
          }),
        ),
    });

    // Act
    const result = await requestPlayback('k1', 'b1');

    // Assert
    expect(result).toEqual({
      status: 'Ready',
      playlistUrl: 'https://api.example.com/api/v1/video-playback/tok/playlist.m3u8',
    });
  });

  it('works for a guest (no token) on a preview lesson', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);
    const fetchMock = vi.fn<(request: Request) => Promise<Response>>(() =>
      Promise.resolve(Response.json({ playlistUrl: '/p', expiresAt: 'x' })),
    );
    client.setConfig({ fetch: fetchMock as unknown as typeof fetch });

    // Act
    const result = await requestPlayback('k1', 'b1');

    // Assert
    expect(result.status).toBe('Ready');
    expect(fetchMock.mock.calls[0]?.[0].headers.get('Authorization')).toBeNull();
  });

  it.each([
    [400, { errorCode: 'VIDEO_NOT_READY' }, 'NotReady'],
    [403, {}, 'Forbidden'],
    [500, {}, 'Failed'],
  ])('maps HTTP %s to %s', async (status, body, expected) => {
    // Arrange
    client.setConfig({ fetch: () => Promise.resolve(Response.json(body, { status })) });

    // Act
    const result = await requestPlayback('k1', 'b1');

    // Assert
    expect(result.status).toBe(expected);
  });
});

describe('sendVideoErrorReport', () => {
  beforeEach(() => {
    vi.stubEnv('API_URL', 'https://api.example.com');
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(AUTHORIZED);
  });

  it('posts the report with the bearer token and succeeds', async () => {
    // Arrange
    const fetchMock = vi.fn<(request: Request) => Promise<Response>>(() =>
      Promise.resolve(Response.json({ videoErrorReportId: 'r1' })),
    );
    client.setConfig({ fetch: fetchMock as unknown as typeof fetch });

    // Act
    const result = await sendVideoErrorReport('k1', 'b1');

    // Assert
    const request = fetchMock.mock.calls[0]?.[0];
    expect(request?.url).toBe(
      'https://api.example.com/api/v1/courses/k1/lessons/b1/video-error-reports',
    );
    expect(request?.method).toBe('POST');
    expect(result.isSuccess).toBe(true);
  });

  it('fails without calling the API for a guest', async () => {
    // Arrange
    vi.mocked(getAuthorizedRequestOptions).mockResolvedValue(null);
    const fetchMock = vi.fn();
    client.setConfig({ fetch: fetchMock });

    // Act
    const result = await sendVideoErrorReport('k1', 'b1');

    // Assert
    expect(result.isSuccess).toBe(false);
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('fails when the API rejects the report', async () => {
    // Arrange
    client.setConfig({
      fetch: () =>
        Promise.resolve(Response.json({ errorCode: 'VIDEO_NOT_FAILED' }, { status: 400 })),
    });

    // Act / Assert
    expect((await sendVideoErrorReport('k1', 'b1')).isSuccess).toBe(false);
  });
});
