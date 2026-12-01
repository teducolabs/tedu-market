import * as apiClient from '@tedu-market/api-client';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { getApiRequestContext } from '../api-client';
import {
  INVALID_VIDEO_MESSAGE,
  VIDEO_MAX_BYTES,
  getVideo,
  uploadVideo,
  validateVideoFile,
} from './video-api';

vi.mock('@tedu-market/api-client', () => ({
  getApiV1CoursesByCourseIdLessonsByLessonIdVideo: vi.fn(),
}));
vi.mock('../api-client', () => ({ getApiRequestContext: vi.fn() }));

const asResult = (value: unknown) => value as never;
const dto = { videoId: 'v1', lessonId: 'l1', videoProcessingStatus: 'Ready', sizeBytes: '12' };

class FakeXhr {
  static last: FakeXhr | undefined;
  method = '';
  url = '';
  headers: Record<string, string> = {};
  body: unknown = null;
  status = 0;
  responseText = '';
  upload: { onprogress: ((event: unknown) => void) | null } = { onprogress: null };
  onload: (() => void) | null = null;
  onerror: (() => void) | null = null;
  ontimeout: (() => void) | null = null;
  onabort: (() => void) | null = null;
  constructor() {
    FakeXhr.last = this;
  }
  open(method: string, url: string) {
    this.method = method;
    this.url = url;
  }
  setRequestHeader(name: string, value: string) {
    this.headers[name] = value;
  }
  send(body: unknown) {
    this.body = body;
  }
  abort() {
    this.onabort?.();
  }
}

const file = (name: string, size = 10) => ({ name, size }) as File;

describe('validateVideoFile', () => {
  it('accepts an mp4 of exactly 1 GB', () => {
    expect(validateVideoFile({ name: 'Bai.MP4', size: VIDEO_MAX_BYTES })).toBeNull();
  });

  it('rejects an avi file', () => {
    expect(validateVideoFile({ name: 'bai.avi', size: 10 })).toBe(INVALID_VIDEO_MESSAGE);
  });

  it('rejects an mp4 larger than 1 GB', () => {
    expect(validateVideoFile({ name: 'bai.mp4', size: VIDEO_MAX_BYTES + 1 })).toBe(
      INVALID_VIDEO_MESSAGE,
    );
  });
});

describe('getVideo', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('returns the video with numeric size when found', async () => {
    vi.mocked(apiClient.getApiV1CoursesByCourseIdLessonsByLessonIdVideo).mockResolvedValue(
      asResult({ response: { ok: true, status: 200 }, data: dto }),
    );

    const result = await getVideo('c1', 'l1');

    expect(result).toEqual({
      kind: 'Found',
      video: { videoId: 'v1', lessonId: 'l1', videoProcessingStatus: 'Ready', sizeBytes: 12 },
    });
  });

  it('returns None when the lesson has no video', async () => {
    vi.mocked(apiClient.getApiV1CoursesByCourseIdLessonsByLessonIdVideo).mockResolvedValue(
      asResult({ response: { ok: false, status: 404 } }),
    );

    expect(await getVideo('c1', 'l1')).toEqual({ kind: 'None' });
  });

  it('returns Error when the server fails', async () => {
    vi.mocked(apiClient.getApiV1CoursesByCourseIdLessonsByLessonIdVideo).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    expect(await getVideo('c1', 'l1')).toEqual({ kind: 'Error' });
  });
});

describe('uploadVideo', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.stubGlobal('XMLHttpRequest', FakeXhr);
    vi.mocked(getApiRequestContext).mockResolvedValue({ baseUrl: 'http://api.test', token: 'tok' });
  });
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  const begin = async (signal = new AbortController().signal) => {
    const onProgress = vi.fn();
    const promise = uploadVideo('c1', 'l1', file('bai 1.mp4'), { onProgress, signal });
    await vi.waitFor(() => {
      expect(FakeXhr.last?.body).not.toBeNull();
    });
    const xhr = FakeXhr.last;
    if (xhr === undefined) {
      throw new Error('XHR was not created');
    }
    return { promise, onProgress, xhr };
  };

  it('puts the file with Bearer token and reports progress then the video', async () => {
    const { promise, onProgress, xhr } = await begin();
    xhr.upload.onprogress?.({ lengthComputable: true, loaded: 5, total: 10 });
    xhr.status = 200;
    xhr.responseText = JSON.stringify(dto);
    xhr.onload?.();

    const result = await promise;

    expect(xhr.method).toBe('PUT');
    expect(xhr.url).toBe('http://api.test/api/v1/courses/c1/lessons/l1/video?fileName=bai%201.mp4');
    expect(xhr.headers.Authorization).toBe('Bearer tok');
    expect(onProgress).toHaveBeenCalledWith(50);
    expect(result.kind).toBe('Success');
  });

  it('returns Rejected with the format message on 400', async () => {
    const { promise, xhr } = await begin();
    xhr.status = 400;
    xhr.onload?.();

    expect(await promise).toEqual({ kind: 'Rejected', message: INVALID_VIDEO_MESSAGE });
  });

  it('returns Interrupted on a network error', async () => {
    const { promise, xhr } = await begin();
    xhr.onerror?.();

    expect(await promise).toEqual({ kind: 'Interrupted' });
  });

  it('returns Interrupted on a server error', async () => {
    const { promise, xhr } = await begin();
    xhr.status = 502;
    xhr.onload?.();

    expect(await promise).toEqual({ kind: 'Interrupted' });
  });

  it('returns Cancelled when the signal aborts', async () => {
    const controller = new AbortController();
    const { promise } = await begin(controller.signal);
    controller.abort();

    expect(await promise).toEqual({ kind: 'Cancelled' });
  });

  it('returns Cancelled without sending when already aborted', async () => {
    const controller = new AbortController();
    controller.abort();

    const result = await uploadVideo('c1', 'l1', file('a.mp4'), {
      onProgress: vi.fn(),
      signal: controller.signal,
    });

    expect(result).toEqual({ kind: 'Cancelled' });
  });
});
