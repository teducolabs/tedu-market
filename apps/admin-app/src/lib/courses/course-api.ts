import {
  getApiV1CoursesByCourseId,
  getApiV1ManagedCourses,
  postApiV1Courses,
  postApiV1CoursesByCourseIdThumbnailUpload,
  putApiV1CoursesByCourseId,
  putApiV1CoursesByCourseIdThumbnail,
  type CourseDto,
  type ManagedCourseSummaryDto,
} from '@tedu-market/api-client';
import { USERS_MAX_PAGE_SIZE, listUsers } from '../instructors/instructor-api';

export type CourseStatus = 'Draft' | 'PendingApproval' | 'Published' | 'Rejected';

export type CourseListItem = Omit<ManagedCourseSummaryDto, 'price' | 'status'> & {
  price: number;
  status: CourseStatus;
};

export interface CoursePage {
  items: CourseListItem[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export interface CourseItem {
  courseId: string;
  instructorProfileId: string;
  categoryId: string;
  title: string;
  description: string;
  price: number;
  status: CourseStatus;
  thumbnailUrl: string | null;
  /** Lý do từ chối mới nhất; chỉ có khi khóa Bị từ chối. */
  rejectionReason: string | null;
}

export interface CourseInput {
  categoryId: string;
  title: string;
  description: string;
  price: number;
}

export interface CourseFieldErrors {
  instructorProfileId?: string;
  categoryId?: string;
  title?: string;
  description?: string;
  price?: string;
}

export type LoadResult<T> = { isSuccess: true; value: T } | { isSuccess: false };
export type SaveCourseResult =
  | { isSuccess: true; course: CourseItem }
  | { isSuccess: false; fieldErrors: CourseFieldErrors; message: string | null };
export type ThumbnailResult =
  { isSuccess: true; course: CourseItem } | { isSuccess: false; message: string };

export const COURSES_PAGE_SIZE = 20;

export type CourseSortColumn = 'title' | 'price' | 'status' | 'updatedAt';
export type SortDirection = 'asc' | 'desc';

export interface CourseSort {
  column: CourseSortColumn;
  direction: SortDirection;
}

/** `null` là thứ tự mặc định (mới tạo trước). */
export interface CourseListOptions {
  pageNumber: number;
  status: CourseStatus | null;
  searchText: string;
  sort: CourseSort | null;
}

const SORT_NAMES: Record<CourseSortColumn, [string, string]> = {
  title: ['titleAsc', 'titleDesc'],
  price: ['priceAsc', 'priceDesc'],
  status: ['statusAsc', 'statusDesc'],
  updatedAt: ['updatedAsc', 'updatedDesc'],
};

export function toSortName(sort: CourseSort | null): string {
  if (sort === null) {
    return 'newest';
  }
  return SORT_NAMES[sort.column][sort.direction === 'asc' ? 0 : 1];
}
export const THUMBNAIL_CONTENT_TYPES = ['image/jpeg', 'image/png', 'image/webp'] as const;
export const THUMBNAIL_MAX_BYTES = 2 * 1024 * 1024;

const GENERIC_SAVE_ERROR = 'Có sự cố khi lưu Khóa học. Bạn thử lại sau ít phút.';
const THUMBNAIL_FORMAT_MESSAGE = 'Chỉ nhận ảnh JPEG, PNG hoặc WebP, tối đa 2 MB.';
const THUMBNAIL_ERROR_MESSAGE = 'Không thể tải ảnh lên. Bạn thử lại sau ít phút.';

export function toCourseItem(dto: CourseDto): CourseItem {
  return {
    courseId: dto.courseId,
    instructorProfileId: dto.instructorProfileId,
    categoryId: dto.categoryId,
    title: dto.title,
    description: dto.description ?? '',
    price: Number(dto.price),
    status: dto.status as CourseStatus,
    thumbnailUrl: dto.thumbnailUrl ?? null,
    rejectionReason: dto.rejectionReason ?? null,
  };
}

/** Kiểm tra ảnh ngay khi chọn, trước khi tải lên; trả thông báo lỗi hoặc `null` nếu hợp lệ. */
export function validateThumbnailFile(file: { type: string; size: number }): string | null {
  const isAllowedType = (THUMBNAIL_CONTENT_TYPES as readonly string[]).includes(file.type);
  return isAllowedType && file.size > 0 && file.size <= THUMBNAIL_MAX_BYTES
    ? null
    : THUMBNAIL_FORMAT_MESSAGE;
}

/** Gọi `GET /api/v1/managed-courses`: Admin thấy mọi khóa, Instructor chỉ khóa của mình, mọi trạng thái; lọc theo trạng thái và Tiêu đề khóa học, sắp xếp theo cột. */
export async function listManagedCourses({
  pageNumber,
  status,
  searchText,
  sort,
}: CourseListOptions): Promise<LoadResult<CoursePage>> {
  const trimmed = searchText.trim();
  const { data, response } = await getApiV1ManagedCourses({
    query: {
      pageNumber,
      pageSize: COURSES_PAGE_SIZE,
      sort: toSortName(sort),
      ...(status === null ? {} : { status }),
      ...(trimmed === '' ? {} : { q: trimmed }),
    },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return {
    isSuccess: true,
    value: {
      items: data.items.map((item) => ({
        ...item,
        price: Number(item.price),
        status: item.status as CourseStatus,
      })),
      pageNumber: Number(data.pageNumber),
      pageSize: Number(data.pageSize),
      totalCount: Number(data.totalCount),
    },
  };
}

/** Gọi `GET /api/v1/courses/{courseId}` (Admin hoặc Instructor sở hữu): nạp khóa vào form sửa. */
export async function getCourse(courseId: string): Promise<LoadResult<CourseItem>> {
  const { data, response } = await getApiV1CoursesByCourseId({ path: { courseId } });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return { isSuccess: true, value: toCourseItem(data) };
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

function toSaveResult(
  response: Response | undefined,
  data: CourseDto | undefined,
  error: unknown,
): SaveCourseResult {
  if (response?.ok === true && data !== undefined) {
    return { isSuccess: true, course: toCourseItem(data) };
  }
  const errors = response?.status === 400 && isRecord(error) ? error.errors : null;
  const fieldErrors: CourseFieldErrors = {};
  for (const field of [
    'instructorProfileId',
    'categoryId',
    'title',
    'description',
    'price',
  ] as const) {
    const message = firstMessage(errors, field);
    if (message !== undefined) {
      fieldErrors[field] = message;
    }
  }
  return {
    isSuccess: false,
    fieldErrors,
    message: Object.keys(fieldErrors).length === 0 ? GENERIC_SAVE_ERROR : null,
  };
}

/** Gọi `POST /api/v1/courses` (FR-19): khóa mới ở trạng thái Chưa đăng; Admin phải truyền `instructorProfileId`. */
export async function createCourse(
  input: CourseInput,
  instructorProfileId: string | null,
): Promise<SaveCourseResult> {
  const { data, response, error } = await postApiV1Courses({
    body: { ...input, instructorProfileId },
  });
  return toSaveResult(response, data, error);
}

/** Gọi `PUT /api/v1/courses/{courseId}` (FR-19, FR-22): thay toàn bộ thông tin, giá và Category. */
export async function updateCourse(
  courseId: string,
  input: CourseInput,
): Promise<SaveCourseResult> {
  const { data, response, error } = await putApiV1CoursesByCourseId({
    path: { courseId },
    body: input,
  });
  return toSaveResult(response, data, error);
}

/**
 * Tải Thumbnail (FR-23): xin URL ký sẵn, PUT ảnh thẳng lên kho lưu trữ đúng `Content-Type`, rồi gắn khóa đối tượng vào Khóa học.
 */
export async function uploadThumbnail(courseId: string, file: File): Promise<ThumbnailResult> {
  const formatError = validateThumbnailFile(file);
  if (formatError !== null) {
    return { isSuccess: false, message: formatError };
  }
  const ticket = await postApiV1CoursesByCourseIdThumbnailUpload({
    path: { courseId },
    body: { contentType: file.type, contentLength: file.size },
  });
  if (ticket.response?.ok !== true || ticket.data === undefined) {
    return { isSuccess: false, message: THUMBNAIL_ERROR_MESSAGE };
  }
  try {
    const upload = await fetch(ticket.data.uploadUrl, {
      method: 'PUT',
      headers: { 'Content-Type': ticket.data.contentType },
      body: file,
    });
    if (!upload.ok) {
      return { isSuccess: false, message: THUMBNAIL_ERROR_MESSAGE };
    }
  } catch {
    return { isSuccess: false, message: THUMBNAIL_ERROR_MESSAGE };
  }
  const attached = await putApiV1CoursesByCourseIdThumbnail({
    path: { courseId },
    body: { objectKey: ticket.data.objectKey },
  });
  return attached.response?.ok === true && attached.data !== undefined
    ? { isSuccess: true, course: toCourseItem(attached.data) }
    : { isSuccess: false, message: THUMBNAIL_ERROR_MESSAGE };
}

export interface InstructorOption {
  instructorProfileId: string;
  label: string;
}

/** Mọi Instructor đã có Hồ sơ Instructor cho ô chọn chủ khóa của Admin (đọc từng trang tối đa 100 dòng của `GET /api/v1/users`). */
export async function listInstructorOptions(): Promise<LoadResult<InstructorOption[]>> {
  const options: InstructorOption[] = [];
  for (let pageNumber = 1; ; pageNumber += 1) {
    const result = await listUsers('Instructor', pageNumber, USERS_MAX_PAGE_SIZE);
    if (!result.isSuccess) {
      return { isSuccess: false };
    }
    for (const user of result.value.items) {
      if (user.instructorProfileId !== null) {
        options.push({
          instructorProfileId: user.instructorProfileId,
          label: user.displayName ?? user.email ?? user.instructorProfileId,
        });
      }
    }
    if (pageNumber * result.value.pageSize >= result.value.totalCount) {
      return { isSuccess: true, value: options };
    }
  }
}
