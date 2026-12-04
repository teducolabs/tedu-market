import { Toaster } from '@tedu-market/ui';
import type { UserManager } from 'oidc-client-ts';
import { AuthProvider } from 'react-oidc-context';
import { useMemo } from 'react';
import {
  Navigate,
  Route,
  RouterProvider,
  createBrowserRouter,
  createRoutesFromElements,
} from 'react-router';
import { AuthenticatedLayout } from './components/authenticated-layout';
import { ErrorBoundary } from './components/error-boundary';
import { AUTH_CALLBACK_PATH, SIGN_IN_PATH } from './lib/auth/auth-settings';
import { SIDEBAR_ITEMS } from './lib/sidebar-items';
import { AuthCallbackPage } from './routes/auth-callback-page';
import { CategoriesPage } from './routes/categories-page';
import { ChangePasswordPage } from './routes/change-password-page';
import { CouponsPage } from './routes/coupons-page';
import { CourseApprovalDetailPage } from './routes/course-approval-detail-page';
import { CourseApprovalsPage } from './routes/course-approvals-page';
import { CourseFormPage } from './routes/course-form-page';
import { CoursesPage } from './routes/courses-page';
import { OrdersPage } from './routes/orders-page';
import { LessonsPage } from './routes/lessons-page';
import { InstructorProfilePage } from './routes/instructor-profile-page';
import { InstructorProfileEditPage } from './routes/instructor-profile-edit-page';
import { InstructorsPage } from './routes/instructors-page';
import { PayoutsPage } from './routes/payouts-page';
import { RevenuePage } from './routes/revenue-page';
import { PendingSharesPage } from './routes/pending-shares-page';
import { PlaceholderPage } from './routes/placeholder-page';
import { VideoErrorReportsPage } from './routes/video-error-reports-page';
import { SignInPage } from './routes/sign-in-page';

export interface AppProps {
  userManager: UserManager;
}

/** Điều hướng sau đăng nhập do `AuthCallbackPage` xử lý nên không cần làm gì ở đây. */
function keepRouterInControl(): void {
  // Cố ý để trống: thư viện vẫn giữ nguyên URL callback cho tới khi AuthCallbackPage điều hướng.
}

/** Router dữ liệu (không phải `BrowserRouter`) để form dùng được `useBlocker` hỏi khi rời trang chưa lưu. */
function createAppRouter() {
  return createBrowserRouter(
    createRoutesFromElements(
      <>
        <Route path={SIGN_IN_PATH} element={<SignInPage />} />
        <Route path={AUTH_CALLBACK_PATH} element={<AuthCallbackPage />} />
        <Route element={<AuthenticatedLayout />}>
          <Route index element={<Navigate to="/revenue" replace />} />
          <Route path="/change-password" element={<ChangePasswordPage />} />
          <Route path="/instructor-profile" element={<InstructorProfilePage />} />
          <Route path="/categories" element={<CategoriesPage />} />
          <Route path="/coupons" element={<CouponsPage />} />
          <Route path="/orders" element={<OrdersPage />} />
          <Route path="/video-error-reports" element={<VideoErrorReportsPage />} />
          <Route path="/pending-shares" element={<PendingSharesPage />} />
          <Route path="/payouts" element={<PayoutsPage />} />
          <Route path="/revenue" element={<RevenuePage />} />
          <Route path="/courses" element={<CoursesPage />} />
          <Route path="/courses/new" element={<CourseFormPage />} />
          <Route path="/courses/:courseId" element={<CourseFormPage />} />
          <Route path="/courses/:courseId/lessons" element={<LessonsPage />} />
          <Route path="/course-approvals" element={<CourseApprovalsPage />} />
          <Route path="/course-approvals/:courseId" element={<CourseApprovalDetailPage />} />
          <Route path="/instructors" element={<InstructorsPage />} />
          <Route path="/instructors/:instructorProfileId" element={<InstructorProfileEditPage />} />
          {SIDEBAR_ITEMS.filter(
            (item) =>
              item.path !== '/instructors' &&
              item.path !== '/instructor-profile' &&
              item.path !== '/categories' &&
              item.path !== '/coupons' &&
              item.path !== '/orders' &&
              item.path !== '/video-error-reports' &&
              item.path !== '/pending-shares' &&
              item.path !== '/payouts' &&
              item.path !== '/revenue' &&
              item.path !== '/courses' &&
              item.path !== '/course-approvals',
          ).map((item) => (
            <Route key={item.path} path={item.path} element={<PlaceholderPage />} />
          ))}
        </Route>
      </>,
    ),
  );
}

export function App({ userManager }: AppProps) {
  const router = useMemo(createAppRouter, []);
  return (
    <ErrorBoundary>
      <AuthProvider userManager={userManager} onSigninCallback={keepRouterInControl}>
        <RouterProvider router={router} />
        <Toaster />
      </AuthProvider>
    </ErrorBoundary>
  );
}
