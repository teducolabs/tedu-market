import {
  deleteApiV1InstructorProfilesByInstructorProfileId,
  deleteApiV1InstructorProfilesByInstructorProfileIdShareRate,
  getApiV1InstructorProfilesByInstructorProfileId,
  getApiV1InstructorProfilesMe,
  getApiV1Users,
  postApiV1UsersByUserIdInstructorApproval,
  putApiV1InstructorProfilesByInstructorProfileId,
  putApiV1InstructorProfilesByInstructorProfileIdShareRate,
  type InstructorProfileDto,
  type UserDto,
} from '@tedu-market/api-client';

export type UserRoleFilter = 'Student' | 'Instructor' | 'Admin';

export type UserItem = UserDto;

export interface UserPage {
  items: UserItem[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export interface InstructorProfileItem {
  instructorProfileId: string;
  displayName: string;
  biography: string;
  avatarUrl: string;
  /** Tỷ lệ chia riêng (%); `null` khi dùng Tỷ lệ chia chung. */
  instructorShareRate: number | null;
  /** Tỷ lệ chia chung (%) lấy từ cấu hình hệ thống. */
  defaultShareRate: number;
}

export interface InstructorProfileInput {
  displayName: string;
  biography: string;
  avatarUrl: string;
}

export interface InstructorProfileFieldErrors {
  displayName?: string;
  biography?: string;
  avatarUrl?: string;
}

export type ShareRateResult =
  { isSuccess: true; value: InstructorProfileItem } | { isSuccess: false; message: string };

export type LoadResult<T> = { isSuccess: true; value: T } | { isSuccess: false };
export type ActionResult = { isSuccess: true } | { isSuccess: false };
export type SaveProfileResult =
  | { isSuccess: true }
  | { isSuccess: false; fieldErrors: InstructorProfileFieldErrors; message: string | null };

export const USERS_PAGE_SIZE = 20;
export const USERS_MAX_PAGE_SIZE = 100;
const SHARE_RATE_ERROR = 'Có sự cố khi lưu Tỷ lệ chia. Bạn thử lại sau ít phút.';
const GENERIC_SAVE_ERROR = 'Có sự cố khi lưu hồ sơ. Bạn thử lại sau ít phút.';

/** Gọi `GET /api/v1/users` (Admin): danh sách người dùng, lọc theo vai trò, 20 dòng mỗi trang. */
export async function listUsers(
  role: UserRoleFilter | null,
  pageNumber: number,
  pageSize: number = USERS_PAGE_SIZE,
): Promise<LoadResult<UserPage>> {
  const { data, response } = await getApiV1Users({
    query: { pageNumber, pageSize, ...(role === null ? {} : { role }) },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return {
    isSuccess: true,
    value: {
      items: data.items,
      pageNumber: Number(data.pageNumber),
      pageSize: Number(data.pageSize),
      totalCount: Number(data.totalCount),
    },
  };
}

/** Gọi `POST /api/v1/users/{userId}/instructor-approval` (FR-40). */
export async function approveInstructor(userId: string): Promise<ActionResult> {
  const { response } = await postApiV1UsersByUserIdInstructorApproval({ path: { userId } });
  return { isSuccess: response?.ok === true };
}

function toProfileItem(data: InstructorProfileDto): InstructorProfileItem {
  return {
    instructorProfileId: data.instructorProfileId,
    displayName: data.displayName ?? '',
    biography: data.biography ?? '',
    avatarUrl: data.avatarUrl ?? '',
    instructorShareRate:
      data.instructorShareRate === null ? null : Number(data.instructorShareRate),
    defaultShareRate: Number(data.defaultShareRate),
  };
}

/** Gọi `GET /api/v1/instructor-profiles/{id}`; hồ sơ chưa cập nhật có trường trống. */
export async function getInstructorProfile(
  instructorProfileId: string,
): Promise<LoadResult<InstructorProfileItem>> {
  const { data, response } = await getApiV1InstructorProfilesByInstructorProfileId({
    path: { instructorProfileId },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return { isSuccess: true, value: toProfileItem(data) };
}

/** Gọi `GET /api/v1/instructor-profiles/me` (Instructor): hồ sơ của chính mình (FR-43). */
export async function getMyInstructorProfile(): Promise<LoadResult<InstructorProfileItem>> {
  const { data, response } = await getApiV1InstructorProfilesMe();
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return { isSuccess: true, value: toProfileItem(data) };
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

function firstMessage(errors: unknown, field: string): string | undefined {
  if (!isRecord(errors)) {
    return undefined;
  }
  const messages = errors[field];
  return Array.isArray(messages) && typeof messages[0] === 'string' ? messages[0] : undefined;
}

/** Gọi `PUT /api/v1/instructor-profiles/{id}` (FR-18); lỗi 400 theo trường gắn đúng ô (FR-26). */
export async function updateInstructorProfile(
  instructorProfileId: string,
  input: InstructorProfileInput,
): Promise<SaveProfileResult> {
  const { response, error } = await putApiV1InstructorProfilesByInstructorProfileId({
    path: { instructorProfileId },
    body: input,
  });
  if (response?.ok === true) {
    return { isSuccess: true };
  }
  const errors = response?.status === 400 && isRecord(error) ? error.errors : null;
  const fieldErrors: InstructorProfileFieldErrors = {};
  for (const field of ['displayName', 'biography', 'avatarUrl'] as const) {
    const message = firstMessage(errors, field);
    if (message !== undefined) {
      fieldErrors[field] = message;
    }
  }
  const hasFieldError = Object.keys(fieldErrors).length > 0;
  return { isSuccess: false, fieldErrors, message: hasFieldError ? null : GENERIC_SAVE_ERROR };
}

/** Gọi `DELETE /api/v1/instructor-profiles/{id}`: xóa hồ sơ và gỡ role Instructor. */
export async function deleteInstructorProfile(instructorProfileId: string): Promise<ActionResult> {
  const { response } = await deleteApiV1InstructorProfilesByInstructorProfileId({
    path: { instructorProfileId },
  });
  return { isSuccess: response?.ok === true };
}

/** Gọi `PUT /api/v1/instructor-profiles/{id}/share-rate` (Admin, FR-39); lỗi 400 trả thông điệp của ô Tỷ lệ chia riêng. */
export async function setInstructorShareRate(
  instructorProfileId: string,
  shareRate: number,
): Promise<ShareRateResult> {
  const { data, response, error } = await putApiV1InstructorProfilesByInstructorProfileIdShareRate({
    path: { instructorProfileId },
    body: { shareRate },
  });
  if (response?.ok === true && data !== undefined) {
    return { isSuccess: true, value: toProfileItem(data) };
  }
  const errors = response?.status === 400 && isRecord(error) ? error.errors : null;
  return { isSuccess: false, message: firstMessage(errors, 'shareRate') ?? SHARE_RATE_ERROR };
}

/** Gọi `DELETE /api/v1/instructor-profiles/{id}/share-rate` (Admin, FR-39): quay về Tỷ lệ chia chung. */
export async function clearInstructorShareRate(
  instructorProfileId: string,
): Promise<ShareRateResult> {
  const { data, response } = await deleteApiV1InstructorProfilesByInstructorProfileIdShareRate({
    path: { instructorProfileId },
  });
  if (response?.ok === true && data !== undefined) {
    return { isSuccess: true, value: toProfileItem(data) };
  }
  return { isSuccess: false, message: SHARE_RATE_ERROR };
}
