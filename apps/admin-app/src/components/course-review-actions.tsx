import {
  ConfirmDialog,
  Button,
  FormField,
  Textarea,
  showErrorToast,
  showSuccessToast,
} from '@tedu-market/ui';
import { useState } from 'react';
import {
  REJECTION_REASON_MAX_LENGTH,
  approveCourse,
  rejectCourse,
  type TransitionFailure,
} from '../lib/courses/course-approval-api';

export const REJECTION_REASON_REQUIRED_MESSAGE = 'Bạn cần nhập Lý do từ chối';
export const ALREADY_HANDLED_MESSAGE =
  'Khóa học này đã được Admin khác xử lý. Danh sách đã được làm mới.';
const GENERIC_ERROR_MESSAGE = 'Có sự cố khi xử lý khóa học. Bạn thử lại sau ít phút.';

export interface CourseReviewActionsProps {
  courseId: string;
  title: string;
  /** Gọi sau khi khóa đã rời hàng đợi: duyệt/từ chối xong hoặc đã bị Admin khác xử lý. */
  onProcessed: () => void;
}

function failureMessage(failure: TransitionFailure): string {
  return failure === 'InvalidStatus' ? ALREADY_HANDLED_MESSAGE : GENERIC_ERROR_MESSAGE;
}

/** Nút Duyệt và Từ chối (modal bắt buộc Lý do từ chối) của một khóa Chờ duyệt (khóa học), FR-36, FR-49. */
export function CourseReviewActions({ courseId, title, onProcessed }: CourseReviewActionsProps) {
  const [isApproving, setIsApproving] = useState(false);
  const [isRejectOpen, setIsRejectOpen] = useState(false);
  const [isRejecting, setIsRejecting] = useState(false);
  const [reason, setReason] = useState('');
  const [reasonError, setReasonError] = useState<string | undefined>();

  const approve = async () => {
    setIsApproving(true);
    const result = await approveCourse(courseId);
    setIsApproving(false);
    if (result.isSuccess) {
      showSuccessToast('Đã duyệt khóa học');
      onProcessed();
      return;
    }
    showErrorToast(failureMessage(result.failure));
    if (result.failure === 'InvalidStatus') {
      onProcessed();
    }
  };

  const openReject = () => {
    setReason('');
    setReasonError(undefined);
    setIsRejectOpen(true);
  };

  const reject = async () => {
    if (reason.trim() === '') {
      setReasonError(REJECTION_REASON_REQUIRED_MESSAGE);
      return;
    }
    setIsRejecting(true);
    const result = await rejectCourse(courseId, reason.trim());
    setIsRejecting(false);
    if (result.isSuccess) {
      setIsRejectOpen(false);
      showSuccessToast('Đã từ chối khóa học');
      onProcessed();
      return;
    }
    if (result.rejectionReasonError !== undefined) {
      setReasonError(result.rejectionReasonError);
      return;
    }
    setIsRejectOpen(false);
    showErrorToast(failureMessage(result.failure));
    if (result.failure === 'InvalidStatus') {
      onProcessed();
    }
  };

  return (
    <>
      <Button
        aria-label={`Duyệt Khóa học ${title}`}
        isLoading={isApproving}
        disabled={isRejecting}
        onClick={() => void approve()}
      >
        Duyệt
      </Button>
      <Button
        tone="danger"
        aria-label={`Từ chối Khóa học ${title}`}
        disabled={isApproving}
        onClick={openReject}
      >
        Từ chối
      </Button>
      <ConfirmDialog
        isOpen={isRejectOpen}
        onOpenChange={setIsRejectOpen}
        title="Từ chối khóa học này?"
        description={`Khóa "${title}" sẽ ẩn với Khách. Instructor xem được Lý do từ chối và có thể Gửi lại.`}
        confirmLabel="Từ chối khóa"
        isDangerous
        isSubmitting={isRejecting}
        onConfirm={() => void reject()}
      >
        <FormField label="Lý do từ chối" isRequired error={reasonError}>
          {(control) => (
            <Textarea
              {...control}
              maxLength={REJECTION_REASON_MAX_LENGTH}
              value={reason}
              onChange={(event) => {
                setReason(event.target.value);
              }}
            />
          )}
        </FormField>
      </ConfirmDialog>
    </>
  );
}
