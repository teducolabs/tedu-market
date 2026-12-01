import { Banner, Button, Input } from '@tedu-market/ui';
import { useEffect, useId, useState, type KeyboardEvent } from 'react';
import { listManagedCourses } from '../lib/courses/course-api';
import type { CouponCourse } from '../lib/coupons/coupon-api';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải danh sách Khóa học. Bạn thử lại sau ít phút.';

type SearchState =
  { kind: 'Loading' } | { kind: 'Error' } | { kind: 'Success'; courses: CouponCourse[] };

export interface CouponCoursePickerProps {
  selectedCourses: CouponCourse[];
  onChange: (courses: CouponCourse[]) => void;
  error?: string | undefined;
}

/** Chọn các Khóa học áp dụng cho Coupon: tìm theo Tiêu đề khóa học trong các khóa Đã đăng, tick để thêm, bấm "Bỏ" để gỡ. */
export function CouponCoursePicker({ selectedCourses, onChange, error }: CouponCoursePickerProps) {
  const searchInputId = useId();
  const errorId = useId();
  const [draftText, setDraftText] = useState('');
  const [searchText, setSearchText] = useState('');
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<SearchState>({ kind: 'Loading' });

  useEffect(() => {
    let isCancelled = false;
    setState({ kind: 'Loading' });
    void listManagedCourses({ pageNumber: 1, status: 'Published', searchText, sort: null }).then(
      (result) => {
        if (!isCancelled) {
          setState(
            result.isSuccess
              ? {
                  kind: 'Success',
                  courses: result.value.items.map(({ courseId, title }) => ({ courseId, title })),
                }
              : { kind: 'Error' },
          );
        }
      },
    );
    return () => {
      isCancelled = true;
    };
  }, [searchText, reloadCount]);

  const isSelected = (courseId: string) =>
    selectedCourses.some((course) => course.courseId === courseId);

  const toggle = (course: CouponCourse) => {
    onChange(
      isSelected(course.courseId)
        ? selectedCourses.filter((item) => item.courseId !== course.courseId)
        : [...selectedCourses, course],
    );
  };

  const search = () => {
    setSearchText(draftText.trim());
  };

  const handleSearchKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === 'Enter') {
      event.preventDefault();
      search();
    }
  };

  const renderResults = () => {
    if (state.kind === 'Loading') {
      return <p className="text-sm text-text-muted">Đang tải…</p>;
    }
    if (state.kind === 'Error') {
      return (
        <div className="flex flex-col gap-2">
          <Banner tone="error">{LOAD_ERROR_MESSAGE}</Banner>
          <div>
            <Button
              tone="secondary"
              onClick={() => {
                setReloadCount((count) => count + 1);
              }}
            >
              Thử lại
            </Button>
          </div>
        </div>
      );
    }
    if (state.courses.length === 0) {
      return <p className="text-sm text-text-muted">Không có Khóa học Đã đăng phù hợp.</p>;
    }
    return (
      <ul className="flex max-h-48 flex-col gap-1 overflow-y-auto">
        {state.courses.map((course) => (
          <li key={course.courseId}>
            <label className="flex items-center gap-2 text-sm text-text">
              <input
                type="checkbox"
                checked={isSelected(course.courseId)}
                onChange={() => {
                  toggle(course);
                }}
              />
              {course.title}
            </label>
          </li>
        ))}
      </ul>
    );
  };

  return (
    <div
      role="group"
      aria-label="Khóa học áp dụng"
      aria-describedby={error === undefined ? undefined : errorId}
      className="flex flex-col gap-3"
    >
      {selectedCourses.length === 0 ? (
        <p className="text-sm text-text-muted">Chưa chọn Khóa học nào.</p>
      ) : (
        <ul className="flex flex-wrap gap-2" aria-label="Khóa học đã chọn">
          {selectedCourses.map((course) => (
            <li
              key={course.courseId}
              className="flex items-center gap-2 rounded-lg border border-border bg-bg px-2 py-1 text-sm text-text"
            >
              {course.title}
              <button
                type="button"
                aria-label={`Bỏ Khóa học ${course.title}`}
                className="text-primary underline"
                onClick={() => {
                  toggle(course);
                }}
              >
                Bỏ
              </button>
            </li>
          ))}
        </ul>
      )}
      <div className="flex flex-col gap-1">
        <label htmlFor={searchInputId} className="text-sm font-medium text-text">
          Tìm Khóa học
        </label>
        <div className="flex gap-2">
          <Input
            id={searchInputId}
            value={draftText}
            maxLength={200}
            placeholder="Nhập Tiêu đề khóa học"
            onChange={(event) => {
              setDraftText(event.target.value);
            }}
            onKeyDown={handleSearchKeyDown}
          />
          <Button tone="secondary" onClick={search}>
            Tìm
          </Button>
        </div>
      </div>
      {renderResults()}
      {error === undefined ? null : (
        <p id={errorId} role="alert" className="text-sm text-error">
          {error}
        </p>
      )}
    </div>
  );
}
