import { getApiUrl } from '../api-client';
import { getSession } from './get-session';

export interface AuthorizedRequestOptions {
  baseUrl: string;
  headers: { Authorization: string };
}

/**
 * Tùy chọn gọi API thay mặt Học viên đang đăng nhập (token nằm trong cookie phiên phía server, NFR-06).
 * Trả `null` với Khách. Chỉ dùng ở Server Component, Server Action, route handler.
 */
export async function getAuthorizedRequestOptions(): Promise<AuthorizedRequestOptions | null> {
  const session = await getSession();
  if (session === null) {
    return null;
  }
  return { baseUrl: getApiUrl(), headers: { Authorization: `Bearer ${session.accessToken}` } };
}
