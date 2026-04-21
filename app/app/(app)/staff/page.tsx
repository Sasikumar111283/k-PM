import type { Metadata } from 'next';

export const metadata: Metadata = { title: 'Staff dashboard' };

/** SCR-012 stub — Staff Home / Operational Dashboard (US_001 role redirect target) */
export default function StaffDashboardPage() {
  return (
    <div>
      <h1 style={{ fontSize: '1.875rem', fontWeight: 700, color: 'var(--neutral-800)', marginBottom: 'var(--s2)' }}>
        Staff dashboard
      </h1>
      <p style={{ color: 'var(--neutral-500)' }}>
        Staff operations — SCR-012 (implementation tracked in subsequent user stories)
      </p>
    </div>
  );
}
