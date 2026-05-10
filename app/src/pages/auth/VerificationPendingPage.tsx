import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { resendVerification, verifyEmail } from '../../services/authRegistrationApi'
import { verifyEmailStatuses } from '../../types/authRegistration'
import '../../styles/accessibility.css'
import './auth.css'

type VerificationViewState = 'pending' | 'checking' | 'expired' | 'resent'

export default function VerificationPendingPage() {
  const [searchParams] = useSearchParams()
  const navigate = useNavigate()

  const [viewState, setViewState] = useState<VerificationViewState>('pending')
  const [isResending, setIsResending] = useState(false)
  const [statusMessage, setStatusMessage] = useState<string | null>(null)
  const [emailInput, setEmailInput] = useState('')

  const email = useMemo(() => searchParams.get('email') ?? '', [searchParams])
  const userId = useMemo(() => searchParams.get('userId') ?? '', [searchParams])
  const token = useMemo(() => searchParams.get('token') ?? '', [searchParams])

  useEffect(() => {
    if (!userId || !token) {
      setViewState('pending')
      setStatusMessage(null)
      return
    }

    let isCurrent = true

    async function runVerification() {
      setViewState('checking')
      const response = await verifyEmail(userId, token)

      if (!isCurrent) {
        return
      }

      if (!response) {
        setViewState('expired')
        setStatusMessage('Verification link is invalid or has expired.')
        return
      }

      if (
        response.status === verifyEmailStatuses.activated ||
        response.status === verifyEmailStatuses.alreadyVerified
      ) {
        const message = response.message || 'Account activated. You can now sign in.'
        const query = new URLSearchParams({ activated: '1', message })
        navigate(`/login?${query.toString()}`, { replace: true })
        return
      }

      setViewState('expired')
      setStatusMessage(response.message)
    }

    runVerification()

    return () => {
      isCurrent = false
    }
  }, [navigate, token, userId])

  async function handleResend(): Promise<void> {
    const targetEmail = (email || emailInput).trim()

    if (!targetEmail) {
      setStatusMessage('Enter your email to resend verification.')
      return
    }

    setIsResending(true)
    setStatusMessage(null)

    const response = await resendVerification({ email: targetEmail })

    setIsResending(false)

    if (!response) {
      setStatusMessage('Could not resend the verification link. Please try again.')
      return
    }

    setViewState('resent')
    setStatusMessage(response.message)
  }

  return (
    <main className="public-page">
      <section className="auth-panel centered" aria-labelledby="verify-title">
        <div className="mail-icon" aria-hidden="true">
          ✉
        </div>

        <h1 id="verify-title">
          {viewState === 'expired' ? 'Link expired' : 'Check your email'}
        </h1>

        {viewState === 'checking' && (
          <p className="auth-subtitle" role="status" aria-live="polite">
            Verifying your email link...
          </p>
        )}

        {viewState !== 'checking' && (
          <>
            <p className="auth-subtitle">
              {viewState === 'expired'
                ? 'Your verification link is no longer valid. Request a new one to continue.'
                : 'We sent a verification link to'}{' '}
              {email && viewState !== 'expired' ? <strong>{email}</strong> : null}
            </p>

            <div className={`status-banner ${viewState === 'expired' ? 'error' : 'info'}`}>
              <p>
                {statusMessage ||
                  'The verification link expires in 24 hours. Check your spam folder if needed.'}
              </p>
            </div>

            {!email && (
              <div className="form-group compact">
                <label htmlFor="verificationEmail">Email address</label>
                <input
                  id="verificationEmail"
                  type="email"
                  value={emailInput}
                  onChange={(event) => setEmailInput(event.target.value)}
                  placeholder="you@example.com"
                  disabled={isResending}
                />
              </div>
            )}

            <button type="button" className="primary-button" onClick={handleResend} disabled={isResending}>
              {isResending ? 'Resending...' : 'Resend verification email'}
            </button>

            <div className="inline-links">
              <Link to="/login">Go to sign in</Link>
              <Link to="/register">Back to registration</Link>
            </div>
          </>
        )}
      </section>
    </main>
  )
}
