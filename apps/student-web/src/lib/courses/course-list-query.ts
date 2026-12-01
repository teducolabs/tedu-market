/** Các cách sắp xếp Danh sách khóa học, khớp `sort` của `GET /courses`. */
export const COURSE_SORTS = ['newest', 'priceAsc', 'priceDesc', 'relevance'] as const;
export type CourseSort = (typeof COURSE_SORTS)[number];

export const COURSE_SORT_LABELS: Record<CourseSort, string> = {
  newest: 'Mới nhất',
  priceAsc: 'Giá thấp đến cao',
  priceDesc: 'Giá cao đến thấp',
  relevance: 'Liên quan nhất',
};

export const COURSE_LIST_PAGE_SIZE = 12;
export const SEARCH_TEXT_MAX_LENGTH = 200;

const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export interface CourseListQuery {
  categoryId: string | null;
  /** Từ khóa tìm kiếm (`q` của API); `null` khi không tìm. */
  searchText: string | null;
  /** `null` = để API chọn mặc định (relevance khi có từ khóa, newest khi không). */
  sort: CourseSort | null;
  pageNumber: number;
}

type RawSearchParams = Record<string, string | string[] | undefined>;

function firstValue(value: string | string[] | undefined): string | undefined {
  return Array.isArray(value) ? value[0] : value;
}

/** Đọc query string của `/courses`; giá trị sai bị bỏ thay vì gây lỗi. */
export function parseCourseListQuery(params: RawSearchParams): CourseListQuery {
  const rawCategory = firstValue(params.category)?.trim() ?? '';
  const rawSearch = (firstValue(params.search) ?? '').trim().slice(0, SEARCH_TEXT_MAX_LENGTH);
  const rawSort = firstValue(params.sort);
  const parsedPage = Number.parseInt(firstValue(params.page) ?? '', 10);

  const searchText = rawSearch === '' ? null : rawSearch;
  const sort = COURSE_SORTS.find((candidate) => candidate === rawSort) ?? null;
  return {
    categoryId: GUID_PATTERN.test(rawCategory) ? rawCategory : null,
    searchText,
    // `relevance` không có từ khóa thì vô nghĩa, bỏ để URL gọn.
    sort: sort === 'relevance' && searchText === null ? null : sort,
    pageNumber: Number.isSafeInteger(parsedPage) && parsedPage >= 1 ? parsedPage : 1,
  };
}

/** Có lọc/tìm/sắp xếp nào đang bật không (để chọn câu rỗng và hiện "Xóa bộ lọc"). */
export function hasActiveFilter(query: CourseListQuery): boolean {
  return query.categoryId !== null || query.searchText !== null;
}

/** Đường dẫn `/courses` cho một query; trang 1 và giá trị mặc định không ghi ra. */
export function buildCourseListUrl(query: CourseListQuery): string {
  const params = new URLSearchParams();
  if (query.searchText !== null) {
    params.set('search', query.searchText);
  }
  if (query.categoryId !== null) {
    params.set('category', query.categoryId);
  }
  if (query.sort !== null) {
    params.set('sort', query.sort);
  }
  if (query.pageNumber > 1) {
    params.set('page', String(query.pageNumber));
  }
  const queryString = params.toString();
  return queryString === '' ? '/courses' : `/courses?${queryString}`;
}

/** Số trang (≥ 1) cho tổng số khóa. */
export function getPageCount(totalCount: number, pageSize: number = COURSE_LIST_PAGE_SIZE): number {
  return Math.max(1, Math.ceil(totalCount / pageSize));
}
