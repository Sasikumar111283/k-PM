import { useEffect } from 'react'
import { Navigate, Route, Routes, useLocation } from 'react-router-dom'
import { getDashboardRouteForRole } from '../constants/roleRoutes'
import { useAuthSession } from '../context/AuthSessionContext'
import AuthenticatedLayout from '../layouts/AuthenticatedLayout'
import LoginPage from '../pages/auth/LoginPage'
import RegisterPage from '../pages/auth/RegisterPage'
import VerificationPendingPage from '../pages/auth/VerificationPendingPage'
import AdminDashboardPage from '../pages/admin/AdminDashboardPage'
import ReminderConfigurationPage from '../pages/admin/ReminderConfigurationPage'
import UserAccountPage from '../pages/admin/UserAccountPage'
import AiAgreementReportPage from '../pages/admin/AiAgreementReportPage'
import PatientDashboardPage from '../pages/dashboard/PatientDashboardPage'
import MyAppointmentsPage from '../pages/patient/MyAppointmentsPage'
import StaffDashboardPage from '../pages/dashboard/StaffDashboardPage'
import AppointmentDetailPage from '../pages/staff/AppointmentDetailPage'
import Patient360Page from '../pages/staff/Patient360Page'
import CodeVerificationPage from '../pages/staff/CodeVerificationPage'
import SlotSearchPage from '../pages/booking/SlotSearchPage'
import BookingConfirmPage from '../pages/booking/BookingConfirmPage'
import CalendarAuthCallbackPage from '../pages/booking/CalendarAuthCallbackPage'
import WaitlistStatusPage from '../pages/booking/WaitlistStatusPage'
import ProfilePage from '../pages/profile/ProfilePage'
import AiConversationalIntakePage from '../pages/intake/AiConversationalIntakePage'
import ManualIntakePage from '../pages/intake/ManualIntakePage'
import DocumentUploadPage from '../pages/documents/DocumentUploadPage'
import type { UserRole } from '../types/authSession'

function RequireAuth({ children }: { children: React.ReactElement }) {
  const { isAuthenticated } = useAuthSession()

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />
  }

  return children
}

function RequireRole({ role, children }: { role: UserRole; children: React.ReactElement }) {
  const location = useLocation()
  const { session, signOut } = useAuthSession()

  if (!session) {
    return <Navigate to="/login" replace />
  }

  if (session.role !== role) {
    return <RoleMismatchRedirect signOut={signOut} locationState={location} />
  }

  return <AuthenticatedLayout role={session.role}>{children}</AuthenticatedLayout>
}

function RequireAnyRole({
  roles,
  children,
}: {
  roles: UserRole[]
  children: React.ReactElement
}) {
  const location = useLocation()
  const { session, signOut } = useAuthSession()

  if (!session) {
    return <Navigate to="/login" replace />
  }

  if (!roles.includes(session.role)) {
    return <RoleMismatchRedirect signOut={signOut} locationState={location} />
  }

  return <AuthenticatedLayout role={session.role}>{children}</AuthenticatedLayout>
}

function RoleMismatchRedirect({
  signOut,
  locationState,
}: {
  signOut: (reason?: 'manual' | 'session-expired' | 'unknown-role') => void
  locationState: ReturnType<typeof useLocation>
}) {
  useEffect(() => {
    signOut('unknown-role')
  }, [signOut])

  return <Navigate to="/login?reason=unknown-role" replace state={{ from: locationState }} />
}
export default function AppRouter() {
  const { session, isAuthenticated } = useAuthSession()
  const homeRoute = getDashboardRouteForRole(session?.role)

  return (
    <Routes>
      <Route
        path="/"
        element={<Navigate to={isAuthenticated && homeRoute ? homeRoute : '/login'} replace />}
      />
      <Route path="/register" element={<RegisterPage />} />
      <Route path="/verify-email" element={<VerificationPendingPage />} />
      <Route path="/login" element={<LoginPage />} />

      <Route
        path="/patient/dashboard"
        element={
          <RequireAuth>
            <RequireRole role="Patient">
              <PatientDashboardPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/patient/profile"
        element={
          <RequireAuth>
            <RequireRole role="Patient">
              <ProfilePage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/patient/appointments"
        element={
          <RequireAuth>
            <RequireRole role="Patient">
              <MyAppointmentsPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/documents/upload"
        element={
          <RequireAuth>
            <RequireAnyRole roles={['Patient', 'Staff']}>
              <DocumentUploadPage />
            </RequireAnyRole>
          </RequireAuth>
        }
      />
      <Route
        path="/patient/intake/:appointmentId"
        element={
          <RequireAuth>
            <RequireRole role="Patient">
              <AiConversationalIntakePage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/patient/intake/:appointmentId/manual"
        element={
          <RequireAuth>
            <RequireRole role="Patient">
              <ManualIntakePage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/patient/appointments/slots"
        element={
          <RequireAuth>
            <RequireRole role="Patient">
              <SlotSearchPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/patient/appointments/confirm"
        element={
          <RequireAuth>
            <RequireRole role="Patient">
              <BookingConfirmPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/patient/appointments/confirm/calendar-callback"
        element={
          <RequireAuth>
            <RequireRole role="Patient">
              <CalendarAuthCallbackPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/patient/waitlist"
        element={
          <RequireAuth>
            <RequireRole role="Patient">
              <WaitlistStatusPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/staff/dashboard"
        element={
          <RequireAuth>
            <RequireRole role="Staff">
              <StaffDashboardPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/staff/appointments/:appointmentId"
        element={
          <RequireAuth>
            <RequireRole role="Staff">
              <AppointmentDetailPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/staff/patients/:patientId/360"
        element={
          <RequireAuth>
            <RequireRole role="Staff">
              <Patient360Page />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/staff/patients/:patientId/code-verification"
        element={
          <RequireAuth>
            <RequireRole role="Staff">
              <CodeVerificationPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/staff/reminder-configurations"
        element={
          <RequireAuth>
            <RequireAnyRole roles={['Staff', 'Admin']}>
              <ReminderConfigurationPage />
            </RequireAnyRole>
          </RequireAuth>
        }
      />
      <Route
        path="/admin/dashboard"
        element={
          <RequireAuth>
            <RequireRole role="Admin">
              <AdminDashboardPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/admin/reminder-configurations"
        element={
          <RequireAuth>
            <RequireAnyRole roles={['Admin', 'Staff']}>
              <ReminderConfigurationPage />
            </RequireAnyRole>
          </RequireAuth>
        }
      />
      <Route
        path="/admin/users/new"
        element={
          <RequireAuth>
            <RequireRole role="Admin">
              <UserAccountPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/admin/users/:userId"
        element={
          <RequireAuth>
            <RequireRole role="Admin">
              <UserAccountPage />
            </RequireRole>
          </RequireAuth>
        }
      />
      <Route
        path="/admin/ai-report"
        element={
          <RequireAuth>
            <RequireRole role="Admin">
              <AiAgreementReportPage />
            </RequireRole>
          </RequireAuth>
        }
      />

      <Route
        path="*"
        element={<Navigate to={isAuthenticated && homeRoute ? homeRoute : '/login'} replace />}
      />
    </Routes>
  )
}
