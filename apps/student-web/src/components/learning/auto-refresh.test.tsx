import { render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AutoRefresh } from './auto-refresh';

const refreshMock = vi.hoisted(() => vi.fn());
vi.mock('next/navigation', () => ({ useRouter: () => ({ refresh: refreshMock }) }));

describe('AutoRefresh', () => {
  afterEach(() => {
    vi.useRealTimers();
    refreshMock.mockClear();
  });

  it('refreshes the page every interval and stops after unmount', () => {
    // Arrange
    vi.useFakeTimers();
    const { unmount } = render(<AutoRefresh intervalMs={5000} />);

    // Act
    vi.advanceTimersByTime(10_000);
    unmount();
    vi.advanceTimersByTime(10_000);

    // Assert
    expect(refreshMock).toHaveBeenCalledTimes(2);
  });
});
