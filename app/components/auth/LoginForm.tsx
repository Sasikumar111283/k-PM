'use client';

import React, { useId, useRef, useState } from 'react';
import { useRouter } from 'next/navigation';
import { loginUser } from '@/lib/api/auth';
import { useAuth } from '@/hooks/useAuth';
import { isApiError, UserRole } from '@/types/auth';
import styles from './LoginForm.module.css';

/** Maps authenticated role to its home route (AC-1, AC-5) */
const ROLE_HOME: Record<UserRole, string> = {
  Patient: '/dashboard',
  Staff: '/staff',
  Admin: '/admin',
};

const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

type FormStatus = 'idle' | 'loading' | 'auth-error' | 'network-error';

interface FieldErrors {
  email?: string;
  password?: string;
}

export default function LoginForm() {
  const router = useRouter();
  const { setAuth } = useAuth();

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [formStatus, setFormStatus] = useState<FormStatus>('idle');

  // Used to re-announce auth errors to screen readers on each new attempt
  const errorRef = useRef<HTMLDivElement>(null);
  const emailId = useId();
  const passwordId = useId();

  /** Client-side validation — returns errors map; empty map means valid (AC-4) */
  function validate(): FieldErrors {
    const errors: FieldErrors = {};
    if (!email.trim()) {
      errors.email = 'Email is required.';
    } else if (!EMAIL_REGEX.test(email.trim())) {
      errors.email = 'Enter a valid email address.';
    }
    if (!password) {
      errors.password = 'Password is required.';
    }
    return errors;
  }

  async function handleSubmit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();

    // Run client-side validation before any network call (AC-4)
    const errors = validate();
    if (Object.keys(errors).length > 0) {
      setFieldErrors(errors);
      setFormStatus('idle');
      return;
    }

    setFieldErrors({});
    setFormStatus('loading');

    try {
      const response = await loginUser({ email: email.trim(), password });
      setAuth(response.accessToken, response.role, response.expiresIn);
      router.push(ROLE_HOME[response.role]);
    } catch (err) {
      if (isApiError(err) && err.status === 0) {
        setFormStatus('network-error');
      } else {
        // Covers 401 and any other server error — generic message (AC-2)
        setFormStatus('auth-error');
      }
      // Shift focus to error region for screen-reader announcement (UXR-201)
      errorRef.current?.focus();
    }
  }

  function handleRetry() {
    setFormStatus('idle');
  }

  const isLoading = formStatus === 'loading';
  const showAuthError = formStatus === 'auth-error';
  const showNetworkError = formStatus === 'network-error';

  return (
    <div className={styles.wrapper}>
      {/* ── Brand ── */}
      <div className={styles.brand} aria-label="ClinIQ">
        <span className={styles.brandPrimary}>Clin</span>
        <span className={styles.brandAccent}>IQ</span>
        <p className={styles.brandTagline}>
          Unified Patient Access &amp; Clinical Intelligence
        </p>
      </div>

      {/* ── Card ── */}
      <div className={styles.card}>
        <h1 className={styles.cardTitle}>Sign in to your account</h1>
        <p className={styles.cardSubtitle}>
          Enter your credentials to access the platform.
        </p>

        {/* ── Auth error (AC-2) — generic, no field disclosure ── */}
        {showAuthError && (
          <div
            ref={errorRef}
            role="alert"
            aria-live="assertive"
            tabIndex={-1}
            className={styles.alertError}
          >
            <AlertIcon />
            <span>
              <strong>Invalid email or password</strong> — please try again.
            </span>
          </div>
        )}

        {/* ── Network error ── */}
        {showNetworkError && (
          <div
            ref={errorRef}
            role="alert"
            aria-live="assertive"
            tabIndex={-1}
            className={styles.alertError}
          >
            <AlertIcon />
            <span>Unable to connect. Please try again.</span>
            <button
              type="button"
              onClick={handleRetry}
              className={styles.retryLink}
            >
              Retry
            </button>
          </div>
        )}

        <form onSubmit={handleSubmit} noValidate aria-label="Sign in form">
          {/* ── Email ── */}
          <div className={styles.formGroup}>
            <label className={styles.formLabel} htmlFor={emailId}>
              Email address
            </label>
            <input
              id={emailId}
              type="email"
              name="email"
              autoComplete="email"
              placeholder="you@cliniq.health"
              value={email}
              onChange={(e) => {
                setEmail(e.target.value);
                if (fieldErrors.email) {
                  setFieldErrors((prev) => ({ ...prev, email: undefined }));
                }
              }}
              aria-required="true"
              aria-invalid={fieldErrors.email ? 'true' : 'false'}
              aria-describedby={fieldErrors.email ? `${emailId}-error` : undefined}
              className={`${styles.formInput} ${fieldErrors.email ? styles.formInputError : ''}`}
              disabled={isLoading}
            />
            {/* Inline validation error adjacent to field (UXR-603) */}
            {fieldErrors.email && (
              <div
                id={`${emailId}-error`}
                role="alert"
                className={styles.fieldError}
              >
                <FieldErrorIcon />
                {fieldErrors.email}
              </div>
            )}
          </div>

          {/* ── Password ── */}
          <div className={styles.formGroup}>
            <div className={styles.passwordLabelRow}>
              <label className={styles.formLabel} htmlFor={passwordId}>
                Password
              </label>
              <a href="/forgot-password" className={styles.forgotLink}>
                Forgot password?
              </a>
            </div>
            <div className={styles.inputWrap}>
              <input
                id={passwordId}
                type={showPassword ? 'text' : 'password'}
                name="password"
                autoComplete="current-password"
                placeholder="••••••••"
                value={password}
                onChange={(e) => {
                  setPassword(e.target.value);
                  if (fieldErrors.password) {
                    setFieldErrors((prev) => ({ ...prev, password: undefined }));
                  }
                }}
                aria-required="true"
                aria-invalid={fieldErrors.password ? 'true' : 'false'}
                aria-describedby={
                  fieldErrors.password ? `${passwordId}-error` : undefined
                }
                className={`${styles.formInput} ${styles.formInputPassword} ${
                  fieldErrors.password ? styles.formInputError : ''
                }`}
                disabled={isLoading}
              />
              <button
                type="button"
                onClick={() => setShowPassword((v) => !v)}
                aria-label={showPassword ? 'Hide password' : 'Show password'}
                className={styles.passwordToggle}
                tabIndex={0}
              >
                {showPassword ? <EyeOffIcon /> : <EyeIcon />}
              </button>
            </div>
            {fieldErrors.password && (
              <div
                id={`${passwordId}-error`}
                role="alert"
                className={styles.fieldError}
              >
                <FieldErrorIcon />
                {fieldErrors.password}
              </div>
            )}
          </div>

          {/* ── Submit (UXR-501: feedback ≤200ms) ── */}
          <button
            type="submit"
            disabled={isLoading}
            aria-busy={isLoading}
            className={styles.submitButton}
          >
            {isLoading ? (
              <>
                <span className={styles.spinner} aria-hidden="true" />
                <span className="sr-only">Signing in…</span>
              </>
            ) : (
              'Sign in'
            )}
          </button>
        </form>

        {/* ── Role divider ── */}
        <div className={styles.divider} aria-hidden="true">
          or continue as
        </div>

        {/* Role hint buttons — decorative, do not bypass credentials */}
        <div className={styles.roleHints}>
          <span className={styles.roleChip}>
            <PersonIcon />
            Patient
          </span>
          <span className={styles.roleChip}>
            <MonitorIcon />
            Staff
          </span>
          <span className={styles.roleChip}>
            <AdminIcon />
            Admin
          </span>
        </div>

        {/* ── Trust badge ── */}
        <div className={styles.trustBadge} aria-label="Security information">
          <LockIcon />
          HIPAA-compliant · TLS 1.3 encrypted · 15-min inactivity timeout
        </div>
      </div>

      <p className={styles.footer}>
        Need help?{' '}
        <a href="#" className={styles.footerLink}>
          Contact support
        </a>
      </p>
    </div>
  );
}

/* ── Inline SVG icons (zero external dependency) ── */

function AlertIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth={2}
      aria-hidden="true"
      style={{ flexShrink: 0 }}
    >
      <circle cx="12" cy="12" r="10" />
      <line x1="12" y1="8" x2="12" y2="12" />
      <line x1="12" y1="16" x2="12.01" y2="16" />
    </svg>
  );
}

function FieldErrorIcon() {
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth={2}
      aria-hidden="true"
      style={{ flexShrink: 0 }}
    >
      <circle cx="12" cy="12" r="10" />
      <line x1="12" y1="8" x2="12" y2="12" />
    </svg>
  );
}

function EyeIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
      <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z" />
      <circle cx="12" cy="12" r="3" />
    </svg>
  );
}

function EyeOffIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
      <path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94" />
      <path d="M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19" />
      <line x1="1" y1="1" x2="23" y2="23" />
    </svg>
  );
}

function LockIcon() {
  return (
    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
      <rect x="3" y="11" width="18" height="11" rx="2" ry="2" />
      <path d="M7 11V7a5 5 0 0 1 10 0v4" />
    </svg>
  );
}

function PersonIcon() {
  return (
    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
      <path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2" />
      <circle cx="12" cy="7" r="4" />
    </svg>
  );
}

function MonitorIcon() {
  return (
    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
      <rect x="2" y="3" width="20" height="14" rx="2" />
      <line x1="8" y1="21" x2="16" y2="21" />
      <line x1="12" y1="17" x2="12" y2="21" />
    </svg>
  );
}

function AdminIcon() {
  return (
    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
      <circle cx="12" cy="12" r="3" />
      <path d="M19.07 4.93a10 10 0 0 1 0 14.14M4.93 4.93a10 10 0 0 0 0 14.14" />
    </svg>
  );
}
