import type { ReactNode } from 'react'
import PrimaryNav from '../components/navigation/PrimaryNav'
import SessionTimeoutModal from '../components/session/SessionTimeoutModal'
import { useAuthSession } from '../context/AuthSessionContext'
import type { UserRole } from '../types/authSession'

interface AuthenticatedLayoutProps {
  role: UserRole
  children: ReactNode
}

export default function AuthenticatedLayout({ role, children }: AuthenticatedLayoutProps) {
  const { sessionTimeout } = useAuthSession()

  return (
    <div className="role-layout">
      <PrimaryNav role={role} />
      <div className="role-content">
        {sessionTimeout.draftWarning && (
          <div className="draft-warning-banner" role="status" aria-live="polite">
            <p>{sessionTimeout.draftWarning}</p>
          </div>
        )}
        {children}
      </div>

      <SessionTimeoutModal
        isOpen={sessionTimeout.isWarningVisible}
        countdownSeconds={sessionTimeout.countdownSeconds}
        isSaving={sessionTimeout.isSavingDraft}
        onStaySignedIn={sessionTimeout.staySignedIn}
        onSaveAndSignOut={sessionTimeout.saveAndSignOut}
      />
    </div>
  )
}
