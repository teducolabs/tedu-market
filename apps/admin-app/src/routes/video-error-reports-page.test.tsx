import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  listVideoErrorReports,
  type VideoErrorReport,
  type VideoErrorReportPage,
} from '../lib/video-error-reports/video-error-report-api';
import type { AdminAppRole } from '../lib/sidebar-items';
import { VideoErrorReportsPage } from './video-error-reports-page';

vi.mock('../lib/video-error-reports/video-error-report-api', () => ({
  listVideoErrorReports: vi.fn(),
}));

const report = (id: string, lessonTitle: string): VideoErrorReport => ({
  videoErrorReportId: id,
  lessonId: `l-${id}`,
  lessonTitle,
  courseId: 'c1',
  courseTitle: 'React cơ bản',
  studentEmail: 'hv@example.com',
  videoProcessingStatus: 'Failed',
  createdAt: '2026-12-03T01:00:00Z',
});
const pageOf = (
  items: VideoErrorReport[],
  overrides: Partial<VideoErrorReportPage> = {},
): VideoErrorReportPage => ({
  items,
  pageNumber: 1,
  pageSize: 20,
  totalCount: items.length,
  ...overrides,
});
const succeed = (page: VideoErrorReportPage) => ({ isSuccess: true as const, value: page });

const renderPage = (role: AdminAppRole = 'Admin') =>
  render(
    <MemoryRouter initialEntries={['/video-error-reports']}>
      <Routes>
        <Route element={<Outlet context={{ role }} />}>
          <Route path="/video-error-reports" element={<VideoErrorReportsPage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );

describe('VideoErrorReportsPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('shows the loading skeleton while the list is loading', () => {
    // Arrange
    vi.mocked(listVideoErrorReports).mockReturnValue(new Promise(() => undefined));

    // Act
    renderPage();

    // Assert
    expect(screen.getByRole('heading', { name: 'Báo lỗi video' })).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('lists each report with its lesson, course, student and video status', async () => {
    // Arrange
    vi.mocked(listVideoErrorReports).mockResolvedValue(succeed(pageOf([report('r1', 'Bài 1')])));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Bài 1')).toBeInTheDocument();
    expect(screen.getByText('React cơ bản')).toBeInTheDocument();
    expect(screen.getByText('hv@example.com')).toBeInTheDocument();
    expect(screen.getByText('Lỗi')).toBeInTheDocument();
  });

  it('shows the empty message when there is no report', async () => {
    // Arrange
    vi.mocked(listVideoErrorReports).mockResolvedValue(succeed(pageOf([])));

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Chưa có báo lỗi video nào')).toBeInTheDocument();
  });

  it('shows the error banner and reloads when Thử lại is clicked', async () => {
    // Arrange
    vi.mocked(listVideoErrorReports)
      .mockResolvedValueOnce({ isSuccess: false })
      .mockResolvedValueOnce(succeed(pageOf([report('r1', 'Bài 1')])));
    renderPage();
    expect(await screen.findByText(/Có sự cố khi tải danh sách/)).toBeInTheDocument();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }));

    // Assert
    expect(await screen.findByText('Bài 1')).toBeInTheDocument();
    expect(listVideoErrorReports).toHaveBeenCalledTimes(2);
  });

  it('shows a placeholder status when the video was deleted after the report', async () => {
    // Arrange
    vi.mocked(listVideoErrorReports).mockResolvedValue(
      succeed(pageOf([{ ...report('r1', 'Bài 1'), videoProcessingStatus: null }])),
    );

    // Act
    renderPage();

    // Assert
    expect(await screen.findByText('Chưa có video')).toBeInTheDocument();
  });

  it('requests the next page when Trang sau is clicked', async () => {
    // Arrange
    vi.mocked(listVideoErrorReports)
      .mockResolvedValueOnce(succeed(pageOf([report('r1', 'Bài 1')], { totalCount: 21 })))
      .mockResolvedValueOnce(
        succeed(pageOf([report('r2', 'Bài 2')], { pageNumber: 2, totalCount: 21 })),
      );
    renderPage();
    await screen.findByText('Bài 1');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Trang sau' }));

    // Assert
    await waitFor(() => {
      expect(listVideoErrorReports).toHaveBeenLastCalledWith(2);
    });
    expect(await screen.findByText('Bài 2')).toBeInTheDocument();
  });

  it('shows no permission and does not load the list for Instructor', () => {
    // Arrange / Act
    renderPage('Instructor');

    // Assert
    expect(screen.getByText('Bạn không có quyền vào mục này.')).toBeInTheDocument();
    expect(listVideoErrorReports).not.toHaveBeenCalled();
  });
});
