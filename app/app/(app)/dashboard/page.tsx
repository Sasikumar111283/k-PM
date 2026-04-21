import type { Metadata } from 'next';

export const metadata: Metadata = { title: 'Patient dashboard' };

/** SCR-003 stub — Patient Home / Dashboard (US_001 role redirect target) */
export default function PatientDashboardPage() {
  return (
    <div>
      <h1 style={{ fontSize: '1.875rem', fontWeight: 700, color: 'var(--neutral-800)', marginBottom: 'var(--s2)' }}>
        Welcome back
      </h1>
      <p style={{ color: 'var(--neutral-500)' }}>
        Patient portal — SCR-003 (implementation tracked in subsequent user stories)
      </p>
    </div>
  );
}
