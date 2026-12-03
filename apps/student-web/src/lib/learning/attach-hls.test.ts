import { beforeEach, describe, expect, it, vi } from 'vitest';
import { attachHls } from './attach-hls';

const hlsMock = vi.hoisted(() => {
  const instance = { on: vi.fn(), loadSource: vi.fn(), attachMedia: vi.fn(), destroy: vi.fn() };
  const Hls = vi.fn(function Hls() {
    return instance;
  }) as unknown as {
    (): typeof instance;
    isSupported: () => boolean;
    Events: { ERROR: string };
  };
  Hls.isSupported = vi.fn(() => true);
  Hls.Events = { ERROR: 'hlsError' };
  return { instance, Hls };
});
vi.mock('hls.js', () => ({ default: hlsMock.Hls }));

function fakeVideo(canPlayHls: boolean): HTMLVideoElement {
  const video = document.createElement('video');
  video.canPlayType = () => (canPlayHls ? 'maybe' : '');
  return video;
}

describe('attachHls', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    (hlsMock.Hls.isSupported as ReturnType<typeof vi.fn>).mockReturnValue(true);
  });

  it('uses the native player when the browser plays HLS itself', async () => {
    // Arrange
    const video = fakeVideo(true);

    // Act
    await attachHls(video, 'https://api.example.com/p.m3u8', vi.fn());

    // Assert
    expect(video.getAttribute('src')).toBe('https://api.example.com/p.m3u8');
    expect(hlsMock.Hls).not.toHaveBeenCalled();
  });

  it('loads the playlist with hls.js otherwise and destroys it on detach', async () => {
    // Arrange
    const video = fakeVideo(false);

    // Act
    const detach = await attachHls(video, 'https://api.example.com/p.m3u8', vi.fn());
    detach();

    // Assert
    expect(hlsMock.instance.loadSource).toHaveBeenCalledWith('https://api.example.com/p.m3u8');
    expect(hlsMock.instance.attachMedia).toHaveBeenCalledWith(video);
    expect(hlsMock.instance.destroy).toHaveBeenCalled();
  });

  it('reports only fatal hls.js errors', async () => {
    // Arrange
    const onFatalError = vi.fn();
    await attachHls(fakeVideo(false), 'u', onFatalError);
    const handler = hlsMock.instance.on.mock.calls[0]?.[1] as (
      e: string,
      d: { fatal: boolean },
    ) => void;

    // Act
    handler('hlsError', { fatal: false });
    handler('hlsError', { fatal: true });

    // Assert
    expect(onFatalError).toHaveBeenCalledTimes(1);
  });

  it('reports a fatal error when neither native HLS nor hls.js is supported', async () => {
    // Arrange
    (hlsMock.Hls.isSupported as ReturnType<typeof vi.fn>).mockReturnValue(false);
    const onFatalError = vi.fn();

    // Act
    await attachHls(fakeVideo(false), 'u', onFatalError);

    // Assert
    expect(onFatalError).toHaveBeenCalled();
  });
});
