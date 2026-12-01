export { client } from '@tedu-market/api-client';

/** URL API cho lời gọi phía server (không bí mật, đọc lúc chạy, docs/deploy.md). */
export function getApiUrl(rawUrl: string | undefined = process.env.API_URL): string {
  const url = rawUrl?.trim() ?? '';
  if (url === '') {
    throw new Error('Thiếu biến môi trường API_URL');
  }
  return url.replace(/\/+$/, '');
}
