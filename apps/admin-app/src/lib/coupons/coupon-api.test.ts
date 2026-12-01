import * as apiClient from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createCoupon, deleteCoupon, listCoupons, updateCoupon } from './coupon-api';

vi.mock('@tedu-market/api-client', () => ({
  getApiV1Coupons: vi.fn(),
  postApiV1Coupons: vi.fn(),
  putApiV1CouponsByCouponId: vi.fn(),
  deleteApiV1CouponsByCouponId: vi.fn(),
}));

const ok = { ok: true, status: 200 };
const asResult = (value: unknown) => value as never;
const input = {
  code: 'SALE',
  discountPercent: 20,
  expiresAt: '2026-12-31T16:59:00.000Z',
  appliesToAllCourses: false,
  courseIds: ['k1'],
};

describe('coupon-api', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('returns coupons with numeric discount percent when listing succeeds', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1Coupons).mockResolvedValue(
      asResult({
        response: ok,
        data: [
          {
            couponId: 'c1',
            code: 'SALE',
            discountPercent: '20',
            expiresAt: '2026-12-31T16:59:00+00:00',
            appliesToAllCourses: false,
            courses: [{ courseId: 'k1', title: 'React' }],
          },
        ],
      }),
    );

    // Act
    const result = await listCoupons();

    // Assert
    expect(result).toEqual({
      isSuccess: true,
      value: [
        {
          couponId: 'c1',
          code: 'SALE',
          discountPercent: 20,
          expiresAt: '2026-12-31T16:59:00+00:00',
          appliesToAllCourses: false,
          courses: [{ courseId: 'k1', title: 'React' }],
        },
      ],
    });
  });

  it('returns failure when listing responds with an error', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1Coupons).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    // Act
    const result = await listCoupons();

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });

  it('posts the input and returns success when creating', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1Coupons).mockResolvedValue(asResult({ response: ok }));

    // Act
    const result = await createCoupon(input);

    // Assert
    expect(result).toEqual({ isSuccess: true });
    expect(apiClient.postApiV1Coupons).toHaveBeenCalledWith({ body: input });
  });

  it('maps every 400 field error to its field when saving', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1Coupons).mockResolvedValue(
      asResult({
        response: { ok: false, status: 400 },
        error: {
          errors: {
            code: ['Mã Coupon đã tồn tại'],
            discountPercent: ['Từ 1 đến 100'],
            expiresAt: ['Hạn dùng phải sau thời điểm hiện tại'],
            courseIds: ['Chọn ít nhất 1 Khóa học'],
          },
        },
      }),
    );

    // Act
    const result = await createCoupon(input);

    // Assert
    expect(result).toEqual({
      isSuccess: false,
      message: null,
      fieldErrors: {
        code: 'Mã Coupon đã tồn tại',
        discountPercent: 'Từ 1 đến 100',
        expiresAt: 'Hạn dùng phải sau thời điểm hiện tại',
        courseIds: 'Chọn ít nhất 1 Khóa học',
      },
    });
  });

  it('returns a generic message when saving fails without field errors', async () => {
    // Arrange
    vi.mocked(apiClient.putApiV1CouponsByCouponId).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    // Act
    const result = await updateCoupon('c1', input);

    // Assert
    expect(result).toEqual({
      isSuccess: false,
      fieldErrors: {},
      message: 'Có sự cố khi lưu Coupon. Bạn thử lại sau ít phút.',
    });
    expect(apiClient.putApiV1CouponsByCouponId).toHaveBeenCalledWith({
      path: { couponId: 'c1' },
      body: input,
    });
  });

  it('reports whether deleting succeeded', async () => {
    // Arrange
    vi.mocked(apiClient.deleteApiV1CouponsByCouponId)
      .mockResolvedValueOnce(asResult({ response: { ok: true, status: 204 } }))
      .mockResolvedValueOnce(asResult({ response: { ok: false, status: 404 } }));

    // Act
    const deleted = await deleteCoupon('c1');
    const failed = await deleteCoupon('c2');

    // Assert
    expect(deleted).toEqual({ isSuccess: true });
    expect(failed).toEqual({ isSuccess: false });
  });
});
