import type { Metadata } from 'next';

export const metadata: Metadata = { title: 'Admin panel' };

/** SCR-018 stub — User Management / Admin Panel (US_001 role redirect target) */
export default function AdminPage() {
  return (
    <div>
      <h1 style={{ fontSize: '1.875rem', fontWeight: 700, color: 'var(--neutral-800)', marginBottom: 'var(--s2)' }}>
        Admin panel
      </h1>
      <p style={{ color: 'var(--neutral-500)' }}>
        Admin management — SCR-018 (implementation tracked in subsequent user stories)
      </p>
    </div>
  );
}
