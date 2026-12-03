import { Button, FormField, Input, showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { useState, type SyntheticEvent } from 'react';
import {
  clearInstructorShareRate,
  setInstructorShareRate,
  type InstructorProfileItem,
} from '../lib/instructors/instructor-api';

export const INVALID_SHARE_RATE_MESSAGE = 'Nhập số nguyên từ 0 đến 100';

export interface InstructorShareRateSectionProps {
  profile: InstructorProfileItem;
  /** Báo trang cập nhật hồ sơ sau khi đặt/xóa thành công. */
  onChanged: (profile: InstructorProfileItem) => void;
}

function parseShareRate(text: string): number | null {
  const trimmed = text.trim();
  if (!/^\d{1,3}$/.test(trimmed)) {
    return null;
  }
  const value = Number(trimmed);
  return value <= 100 ? value : null;
}

/** Admin đặt/xóa Tỷ lệ chia riêng của Instructor (FR-39); hiện Tỷ lệ chia chung khi chưa đặt. */
export function InstructorShareRateSection({
  profile,
  onChanged,
}: InstructorShareRateSectionProps) {
  const [error, setError] = useState<string | undefined>();
  const [isSaving, setIsSaving] = useState(false);
  const [isClearing, setIsClearing] = useState(false);
  const hasOwnRate = profile.instructorShareRate !== null;
  const isBusy = isSaving || isClearing;

  const handleSubmit = async (event: SyntheticEvent<HTMLFormElement>) => {
    event.preventDefault();
    const text = new FormData(event.currentTarget).get('shareRate');
    const shareRate = parseShareRate(typeof text === 'string' ? text : '');
    if (shareRate === null) {
      setError(INVALID_SHARE_RATE_MESSAGE);
      return;
    }
    setError(undefined);
    setIsSaving(true);
    const result = await setInstructorShareRate(profile.instructorProfileId, shareRate);
    setIsSaving(false);
    if (result.isSuccess) {
      showSuccessToast('Đã lưu');
      onChanged(result.value);
      return;
    }
    setError(result.message);
  };

  const handleClear = async () => {
    setError(undefined);
    setIsClearing(true);
    const result = await clearInstructorShareRate(profile.instructorProfileId);
    setIsClearing(false);
    if (result.isSuccess) {
      showSuccessToast('Đã xóa Tỷ lệ chia riêng');
      onChanged(result.value);
      return;
    }
    showErrorToast(result.message);
  };

  return (
    <section aria-labelledby="share-rate-heading" className="flex max-w-md flex-col gap-4">
      <h2 id="share-rate-heading" className="text-lg font-semibold text-text">
        Tỷ lệ chia
      </h2>
      <p className="text-base text-text">
        {hasOwnRate
          ? `Đang dùng Tỷ lệ chia riêng ${String(profile.instructorShareRate)}%.`
          : `Đang dùng Tỷ lệ chia chung ${String(profile.defaultShareRate)}%.`}
      </p>
      <form
        key={profile.instructorShareRate ?? 'default'}
        noValidate
        onSubmit={(event) => {
          void handleSubmit(event);
        }}
        className="flex flex-col gap-4"
      >
        <FormField
          label="Tỷ lệ chia riêng (%)"
          error={error}
          hint="Chỉ áp dụng cho Đơn Đã thanh toán sau lúc đổi."
        >
          {(control) => (
            <Input
              {...control}
              name="shareRate"
              inputMode="numeric"
              defaultValue={
                profile.instructorShareRate === null ? '' : String(profile.instructorShareRate)
              }
            />
          )}
        </FormField>
        <div className="flex gap-3">
          <Button type="submit" isLoading={isSaving} disabled={isBusy}>
            Lưu Tỷ lệ chia riêng
          </Button>
          {hasOwnRate ? (
            <Button
              tone="secondary"
              isLoading={isClearing}
              disabled={isBusy}
              onClick={() => {
                void handleClear();
              }}
            >
              Xóa Tỷ lệ chia riêng
            </Button>
          ) : null}
        </div>
      </form>
    </section>
  );
}
