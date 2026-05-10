import { FormEvent, useMemo, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuthSession } from '../../context/AuthSessionContext'
import '../../styles/accessibility.css'
import './auth.css'

export default function LoginPage() {
  const navigate = useNavigate()
  const { signIn } = useAuthSession()
  const [searchParams] = useSearchParams()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [isLocked, setIsLocked] = useState(false)

  const isActivated = useMemo(() => searchParams.get('activated') === '1', [searchParams])
  const activationMessage = useMemo(
    () => searchParams.get('message') ?? 'Account activated. You can now sign in.',
    [searchParams],
  )
  const loginReason = useMemo(() => searchParams.get('reason') ?? '', [searchParams])

  const reasonMessage = useMemo(() => {
    if (loginReason === 'session-expired') {
      return 'Session expired. Please sign in again.'
    }

    if (loginReason === 'unknown-role') {
      return 'Access denied. Your role could not be validated. Please sign in again.'
    }

    return null
  }, [loginReason])

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    if (isLocked || isSubmitting) {
      return
    }

    setErrorMessage(null)
    setIsSubmitting(true)

    const result = await signIn({
      email,
      password,
    })

    setIsSubmitting(false)

    if (result.ok) {
      navigate(result.redirectTo, { replace: true })
      return
    }

    if (result.error.type === 'locked-account') {
      setIsLocked(true)
    }

    setErrorMessage(result.error.message)
  }

  return (
    <main className="public-page">
      <section className="auth-panel" aria-labelledby="login-title">
        <h1 id="login-title">Sign in</h1>
        <p className="auth-subtitle">Access your appointments and health records.</p>

        {isActivated && (
          <div className="status-banner success" role="status" aria-live="polite">
            <p>{activationMessage}</p>
          </div>
        )}

        {reasonMessage && (
          <div className="status-banner info" role="status" aria-live="polite">
            <p>{reasonMessage}</p>
          </div>
        )}

        {isLocked && (
          <div className="status-banner error" role="alert" aria-live="assertive">
            <p>
              <strong>Account locked.</strong> Too many failed attempts. Try again in 15 minutes.
            </p>
          </div>
        )}

        {errorMessage && !isLocked && (
          <div className="status-banner error" role="alert" aria-live="assertive">
            <p>{errorMessage}</p>
          </div>
        )}

        <form className="auth-form" onSubmit={handleSubmit} noValidate>
          <div className="form-group">
            <label htmlFor="loginEmail">Email address</label>
            <input
              id="loginEmail"
              type="email"
              autoComplete="email"
              value={email}
              disabled={isLocked || isSubmitting}
              onChange={(event) => setEmail(event.target.value)}
              required
            />
          </div>

          <div className="form-group">
            <label htmlFor="loginPassword">Password</label>
            <input
              id="loginPassword"
              type="password"
              autoComplete="current-password"
              value={password}
              disabled={isLocked || isSubmitting}
              onChange={(event) => setPassword(event.target.value)}
              required
            />
          </div>

          <div className="login-row">
            <label htmlFor="rememberMe" className="remember-me">
              <input id="rememberMe" type="checkbox" disabled={isLocked || isSubmitting} />
              Remember me
            </label>
            <a href="#" className="forgot-link" aria-disabled="true" onClick={(event) => event.preventDefault()}>
              Forgot password?
            </a>
          </div>

          <button type="submit" className="primary-button" disabled={isLocked || isSubmitting}>
            {isSubmitting ? 'Signing in...' : 'Sign in'}
          </button>
        </form>

        <p className="auth-footnote">
          Need an account? <Link to="/register">Create one</Link>
        </p>
      </section>
    </main>
  )
}
