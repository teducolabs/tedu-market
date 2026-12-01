import { describe, expect, it } from 'vitest';
import {
  buildCourseListUrl,
  getPageCount,
  hasActiveFilter,
  parseCourseListQuery,
  type CourseListQuery,
} from './course-list-query';

const CATEGORY_ID = '11111111-1111-4111-8111-111111111111';

describe('parseCourseListQuery', () => {
  it('returns defaults when query string is empty', () => {
    // Arrange / Act
    const query = parseCourseListQuery({});

    // Assert
    expect(query).toEqual({ categoryId: null, searchText: null, sort: null, pageNumber: 1 });
  });

  it('reads search, category, sort and page when values are valid', () => {
    // Arrange / Act
    const query = parseCourseListQuery({
      search: '  lập trình ',
      category: CATEGORY_ID,
      sort: 'priceDesc',
      page: '3',
    });

    // Assert
    expect(query).toEqual({
      categoryId: CATEGORY_ID,
      searchText: 'lập trình',
      sort: 'priceDesc',
      pageNumber: 3,
    });
  });

  it.each([
    ['category is not a guid', { category: 'abc' }],
    ['sort is unknown', { sort: 'cheapest' }],
    ['page is zero', { page: '0' }],
    ['page is not a number', { page: 'x' }],
    ['relevance is used without search text', { sort: 'relevance' }],
  ])('ignores value when %s', (_name, params) => {
    // Arrange / Act
    const query = parseCourseListQuery(params);

    // Assert
    expect(query).toEqual({ categoryId: null, searchText: null, sort: null, pageNumber: 1 });
  });

  it('keeps relevance when search text is present', () => {
    // Arrange / Act
    const query = parseCourseListQuery({ search: 'react', sort: 'relevance' });

    // Assert
    expect(query.sort).toBe('relevance');
  });

  it('takes first value and truncates search text to 200 characters', () => {
    // Arrange / Act
    const query = parseCourseListQuery({ search: ['a'.repeat(300), 'b'], page: ['2', '5'] });

    // Assert
    expect(query.searchText).toHaveLength(200);
    expect(query.pageNumber).toBe(2);
  });
});

describe('buildCourseListUrl', () => {
  it('returns /courses when query has only defaults', () => {
    // Arrange
    const query: CourseListQuery = {
      categoryId: null,
      searchText: null,
      sort: null,
      pageNumber: 1,
    };

    // Act / Assert
    expect(buildCourseListUrl(query)).toBe('/courses');
  });

  it('encodes every active parameter and omits page 1', () => {
    // Arrange
    const query: CourseListQuery = {
      categoryId: CATEGORY_ID,
      searchText: 'lập trình',
      sort: 'priceAsc',
      pageNumber: 2,
    };

    // Act
    const url = buildCourseListUrl(query);

    // Assert
    expect(url).toBe(
      `/courses?search=l%E1%BA%ADp+tr%C3%ACnh&category=${CATEGORY_ID}&sort=priceAsc&page=2`,
    );
  });
});

describe('hasActiveFilter', () => {
  it('is true only when category or search text is set', () => {
    // Arrange
    const base: CourseListQuery = {
      categoryId: null,
      searchText: null,
      sort: 'priceAsc',
      pageNumber: 2,
    };

    // Act / Assert
    expect(hasActiveFilter(base)).toBe(false);
    expect(hasActiveFilter({ ...base, searchText: 'a' })).toBe(true);
    expect(hasActiveFilter({ ...base, categoryId: CATEGORY_ID })).toBe(true);
  });
});

describe('getPageCount', () => {
  it.each([
    [0, 1],
    [12, 1],
    [13, 2],
    [36, 3],
  ])('returns page count for %i courses', (totalCount, expected) => {
    // Arrange / Act / Assert
    expect(getPageCount(totalCount)).toBe(expected);
  });
});
