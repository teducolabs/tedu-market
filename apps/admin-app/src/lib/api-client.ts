import { client } from '@tedu-market/api-client';

export { client };

export type AccessTokenGetter = () => Promise<string | null>;

let currentAccessTokenGetter: AccessTokenGetter = () => Promise.resolve(null);

/** Địa chỉ API và token hiện tại, cho lời gọi cần XHR (tiến độ upload) mà client sinh bằng fetch không có. */
export async function getApiRequestContext(): Promise<{ baseUrl: string; token: string | null }> {
  return { baseUrl: client.getConfig().baseUrl ?? '', token: await currentAccessTokenGetter() };
}

/** Gắn `baseUrl` và header Bearer (token lấy từ bộ nhớ qua `getAccessToken`) cho mọi lời gọi API. */
export function configureApiClient(apiUrl: string, getAccessToken: AccessTokenGetter): void {
  currentAccessTokenGetter = getAccessToken;
  client.setConfig({ baseUrl: apiUrl });
  client.interceptors.request.use(async (request) => {
    const token = await getAccessToken();
    if (token !== null) {
      request.headers.set('Authorization', `Bearer ${token}`);
    }
    return request;
  });
}
