import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { listManagedCourses } from '../lib/courses/course-api';
import {
  createCoupon,
  deleteCoupon,
  listCoupons,
  updateCoupon,
  type CouponItem,
} from '../lib/coupons/coupon-api';
import type { AdminAppRole } from '../lib/sidebar-items';
import {
  CouponsPage,
  INVALID_DISCOUNT_PERCENT_MESSAGE,
  REQUIRED_CODE_MESSAGE,
  REQUIRED_COURSES_MESSAGE,
  REQUIRED_EXPIRES_AT_MESSAGE,
} from './coupons-page';

vi.mock('../lib/coupons/coupon-api', () => ({
  listCoupons: vi.fn(),
  createCoupon: vi.fn(),
  updateCoupon: vi.fn(),
  deleteCoupon: vi.fn(),
}));
vi.mock('../lib/courses/course-api', () => ({
  listManagedCourses: vi.fn(),
}));
vi.mock('@tedu-market/ui', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tedu-market/ui')>()),
  showSuccessToast: vi.fn(),
  showErrorToast: vi.fn(),
}));

const allCourses: CouponItem = {
  couponId: 'c1',
  code: 'TET-2027',
  discountPercent: 20,
  expiresAt: '2099-12-31T16:59:00Z',
  appliesToAllCourses: true,
  courses: [],
};
const limited: CouponItem = {
  couponId: 'c2',
  code: 'ONLY-REACT',
  discountPercent: 50,
  expiresAt: '2020-01-01T00:00:00Z',
  appliesToAllCourses: false,
  courses: [{ courseId: 'k1', title: 'React cơ bản' }],
};
const listOf = (items: CouponItem[]) => ({ isSuccess: true as const, value: items });
const coursePage = (titles: [string, string][]) =>
  ({
    isSuccess: true,
    value: {
      items: titles.map(([courseId, title]) => ({ courseId, title })),
      pageNumber: 1,
      pageSize: 20,
      totalCount: titles.length,
    },
  }) as never;

const renderPage = (role: AdminAppRole = 'Admin') =>
  render(
    <MemoryRouter initialEntries={['/coupons']}>
      <Routes>
        <Route element={<Outlet context={{ role }} />}>
          <Route path="/coupons" element={<CouponsPage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );

describe('CouponsPage', () => {
  beforeEach(() => {
    vi.mocked(listCoupons).mockReset();
    vi.mocked(createCoupon).mockReset();
    vi.mocked(updateCoupon).mockReset();
    vi.mocked(deleteCoupon).mockReset();
    vi.mocked(listManagedCourses).mockReset();
    vi.mocked(showSuccessToast).mockReset();
    vi.mocked(showErrorToast).mockReset();
    vi.mocked(listManagedCourses).mockResolvedValue(
      coursePage([
        ['k1', 'React cơ bản'],
        ['k2', 'Vue nâng cao'],
      ]),
    );
  });

  it('shows no permission for Instructor without calling the api', () => {
    // Arrange / Act
    renderPage('Instructor');

    // Assert
    expect(screen.getByText('Bạn không có quyền vào mục này.')).toBeInTheDocument();
    expect(listCoupons).not.toHaveBeenCalled();
  });

  it('shows the loading skeleton after the delay while coupons are loading', async () => {
    // Arrange
    vi.mocked(listCoupons).mockReturnValue(new Promise(() => undefined));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Đang tải…')).toBeInTheDocument();
  });

  it('lists coupons with scope, expired badge and row actions', async () => {
    // Arrange
    vi.mocked(listCoupons).mockResolvedValue(listOf([allCourses, limited]));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('TET-2027')).toBeInTheDocument();
    expect(screen.getByText('20%')).toBeInTheDocument();
    expect(screen.getByText('Mọi khóa học')).toBeInTheDocument();
    expect(screen.getByText('React cơ bản')).toBeInTheDocument();
    expect(screen.getAllByText('Hết hạn')).toHaveLength(1);
    expect(screen.getByRole('button', { name: 'Sửa Coupon ONLY-REACT' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Xóa Coupon TET-2027' })).toBeInTheDocument();
  });

  it('shows empty state with a create action when there are no coupons', async () => {
    // Arrange
    vi.mocked(listCoupons).mockResolvedValue(listOf([]));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Chưa có Coupon nào.')).toBeInTheDocument();
    expect(screen.getAllByRole('button', { name: 'Tạo Coupon' })).toHaveLength(2);
  });

  it('shows error and retries when loading fails', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValueOnce({ isSuccess: false });
    vi.mocked(listCoupons).mockResolvedValueOnce(listOf([allCourses]));
    renderPage();

    // Act
    await user.click(await screen.findByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByText('TET-2027')).toBeInTheDocument();
  });

  it('creates a coupon for all courses with the expiry converted from GMT+7', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValueOnce(listOf([]));
    vi.mocked(listCoupons).mockResolvedValueOnce(listOf([allCourses]));
    vi.mocked(createCoupon).mockResolvedValue({ isSuccess: true });
    renderPage();
    await screen.findByText('Chưa có Coupon nào.');
    await user.click(screen.getAllByRole('button', { name: 'Tạo Coupon' })[0] as HTMLElement);

    // Act
    await user.type(screen.getByLabelText(/Mã Coupon/), 'tet-2027');
    await user.type(screen.getByLabelText(/Phần trăm giảm/), '20');
    await user.type(screen.getByLabelText(/Hạn dùng/), '2026-12-31T23:59');
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(createCoupon).toHaveBeenCalledWith({
        code: 'tet-2027',
        discountPercent: 20,
        expiresAt: '2026-12-31T16:59:00.000Z',
        appliesToAllCourses: true,
        courseIds: [],
      });
    });
    expect(showSuccessToast).toHaveBeenCalledWith('Đã lưu');
    expect(await screen.findByText('TET-2027')).toBeInTheDocument();
    expect(screen.queryByRole('form', { name: 'Tạo Coupon' })).not.toBeInTheDocument();
  });

  it('creates a coupon limited to the picked courses', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValue(listOf([allCourses]));
    vi.mocked(createCoupon).mockResolvedValue({ isSuccess: true });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Tạo Coupon' }));
    await user.type(screen.getByLabelText(/Mã Coupon/), 'VUE10');
    await user.type(screen.getByLabelText(/Phần trăm giảm/), '10');
    await user.type(screen.getByLabelText(/Hạn dùng/), '2026-12-31T23:59');

    // Act
    await user.click(screen.getByRole('radio', { name: 'Một số khóa học' }));
    await user.click(await screen.findByRole('checkbox', { name: 'Vue nâng cao' }));
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(createCoupon).toHaveBeenCalledWith(
        expect.objectContaining({ appliesToAllCourses: false, courseIds: ['k2'] }),
      );
    });
  });

  it('shows required errors under the inputs without calling the api when the form is empty', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValue(listOf([allCourses]));
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Tạo Coupon' }));

    // Act
    await user.click(screen.getByRole('radio', { name: 'Một số khóa học' }));
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText(REQUIRED_CODE_MESSAGE)).toBeInTheDocument();
    expect(screen.getByText(INVALID_DISCOUNT_PERCENT_MESSAGE)).toBeInTheDocument();
    expect(screen.getByText(REQUIRED_EXPIRES_AT_MESSAGE)).toBeInTheDocument();
    expect(screen.getByText(REQUIRED_COURSES_MESSAGE)).toBeInTheDocument();
    expect(screen.getByLabelText(/Mã Coupon/)).toHaveFocus();
    expect(createCoupon).not.toHaveBeenCalled();
  });

  it('rejects a discount percent above 100 without calling the api', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValue(listOf([allCourses]));
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Tạo Coupon' }));
    await user.type(screen.getByLabelText(/Mã Coupon/), 'SALE');
    await user.type(screen.getByLabelText(/Phần trăm giảm/), '101');
    await user.type(screen.getByLabelText(/Hạn dùng/), '2026-12-31T23:59');

    // Act
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText(INVALID_DISCOUNT_PERCENT_MESSAGE)).toBeInTheDocument();
    expect(createCoupon).not.toHaveBeenCalled();
  });

  it('shows field errors under the inputs when the server returns 400', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValue(listOf([allCourses]));
    vi.mocked(createCoupon).mockResolvedValue({
      isSuccess: false,
      fieldErrors: {
        code: 'Mã Coupon đã tồn tại',
        expiresAt: 'Hạn dùng phải sau thời điểm hiện tại',
      },
      message: null,
    });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Tạo Coupon' }));
    await user.type(screen.getByLabelText(/Mã Coupon/), 'TET-2027');
    await user.type(screen.getByLabelText(/Phần trăm giảm/), '20');
    await user.type(screen.getByLabelText(/Hạn dùng/), '2026-12-31T23:59');

    // Act
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    expect(await screen.findByText('Mã Coupon đã tồn tại')).toBeInTheDocument();
    expect(screen.getByText('Hạn dùng phải sau thời điểm hiện tại')).toBeInTheDocument();
    expect(showErrorToast).not.toHaveBeenCalled();
  });

  it('shows error toast when saving fails without a field error', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValue(listOf([allCourses]));
    vi.mocked(createCoupon).mockResolvedValue({
      isSuccess: false,
      fieldErrors: {},
      message: 'Có sự cố khi lưu Coupon. Bạn thử lại sau ít phút.',
    });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Tạo Coupon' }));
    await user.type(screen.getByLabelText(/Mã Coupon/), 'SALE');
    await user.type(screen.getByLabelText(/Phần trăm giảm/), '5');
    await user.type(screen.getByLabelText(/Hạn dùng/), '2026-12-31T23:59');

    // Act
    await user.click(screen.getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith(
        'Có sự cố khi lưu Coupon. Bạn thử lại sau ít phút.',
      );
    });
  });

  it('edits a coupon by its id with the fields and courses prefilled', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValue(listOf([limited]));
    vi.mocked(updateCoupon).mockResolvedValue({ isSuccess: true });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Sửa Coupon ONLY-REACT' }));
    const form = screen.getByRole('form', { name: 'Sửa Coupon' });

    // Act
    expect(within(form).getByLabelText(/Mã Coupon/)).toHaveValue('ONLY-REACT');
    expect(within(form).getByLabelText(/Hạn dùng/)).toHaveValue('2020-01-01T07:00');
    const percent = within(form).getByLabelText(/Phần trăm giảm/);
    await user.clear(percent);
    await user.type(percent, '35');
    await user.click(within(form).getByRole('button', { name: 'Lưu' }));

    // Assert
    await waitFor(() => {
      expect(updateCoupon).toHaveBeenCalledWith('c2', {
        code: 'ONLY-REACT',
        discountPercent: 35,
        expiresAt: '2020-01-01T00:00:00.000Z',
        appliesToAllCourses: false,
        courseIds: ['k1'],
      });
    });
  });

  it('deletes a coupon only after confirmation and reloads the list', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValueOnce(listOf([allCourses]));
    vi.mocked(listCoupons).mockResolvedValueOnce(listOf([]));
    vi.mocked(deleteCoupon).mockResolvedValue({ isSuccess: true });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Xóa Coupon TET-2027' }));
    expect(deleteCoupon).not.toHaveBeenCalled();

    // Act
    await user.click(await screen.findByRole('button', { name: 'Xóa Coupon' }));

    // Assert
    await waitFor(() => {
      expect(deleteCoupon).toHaveBeenCalledWith('c1');
    });
    expect(showSuccessToast).toHaveBeenCalledWith('Đã xóa Coupon');
    expect(await screen.findByText('Chưa có Coupon nào.')).toBeInTheDocument();
  });

  it('shows error toast when deleting fails', async () => {
    // Arrange
    const user = userEvent.setup();
    vi.mocked(listCoupons).mockResolvedValue(listOf([allCourses]));
    vi.mocked(deleteCoupon).mockResolvedValue({ isSuccess: false });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Xóa Coupon TET-2027' }));

    // Act
    await user.click(await screen.findByRole('button', { name: 'Xóa Coupon' }));

    // Assert
    await waitFor(() => {
      expect(showErrorToast).toHaveBeenCalledWith('Không thể xóa Coupon. Bạn thử lại sau ít phút.');
    });
  });
});
