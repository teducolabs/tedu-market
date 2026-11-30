import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ConfirmDialog } from './dialog';

function renderDialog(overrides: { isSubmitting?: boolean } = {}) {
  const onOpenChange = vi.fn();
  const onConfirm = vi.fn();
  render(
    <ConfirmDialog
      isOpen
      onOpenChange={onOpenChange}
      title="Hủy đơn này?"
      description="Đơn chuyển sang Đã hủy."
      confirmLabel="Hủy đơn"
      isDangerous
      onConfirm={onConfirm}
      {...overrides}
    />,
  );
  return { onOpenChange, onConfirm };
}

describe('ConfirmDialog', () => {
  it('names the buttons with a verb and "Quay lại"', () => {
    // Arrange / Act
    renderDialog();

    // Assert
    expect(screen.getByRole('dialog', { name: 'Hủy đơn này?' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Hủy đơn' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Quay lại' })).toBeInTheDocument();
  });

  it('closes on Esc when idle', async () => {
    // Arrange
    const { onOpenChange } = renderDialog();

    // Act
    await userEvent.keyboard('{Escape}');

    // Assert
    expect(onOpenChange).toHaveBeenCalledWith(false);
  });

  it('does not close on Esc while submitting', async () => {
    // Arrange
    const { onOpenChange } = renderDialog({ isSubmitting: true });

    // Act
    await userEvent.keyboard('{Escape}');

    // Assert
    expect(onOpenChange).not.toHaveBeenCalled();
  });

  it('calls onConfirm when the action button is pressed', async () => {
    // Arrange
    const { onConfirm } = renderDialog();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Hủy đơn' }));

    // Assert
    expect(onConfirm).toHaveBeenCalledOnce();
  });

  it('renders a field passed as children between the description and the buttons', () => {
    // Arrange / Act
    render(
      <ConfirmDialog
        isOpen
        onOpenChange={vi.fn()}
        title="Từ chối khóa học này?"
        description="Instructor sẽ xem được lý do."
        confirmLabel="Từ chối khóa"
        onConfirm={vi.fn()}
      >
        <label>
          Lý do từ chối
          <input />
        </label>
      </ConfirmDialog>,
    );

    // Assert
    expect(screen.getByRole('dialog', { name: 'Từ chối khóa học này?' })).toContainElement(
      screen.getByLabelText('Lý do từ chối'),
    );
  });
});
