'use client';

import React from 'react';
import Link from 'next/link';
import { usePathname, useRouter } from 'next/navigation';
import { useAuth } from '@/hooks/useAuth';
import { UserRole } from '@/types/auth';
import styles from './AppShell.module.css';

interface NavItem {
  label: string;
  href: string;
}

/** Role-scoped navigation items — mutually exclusive per AC-5 and NFR-005 */
const NAV_ITEMS: Record<UserRole, NavItem[]> = {
  Patient: [
    { label: 'Dashboard', href: '/dashboard' },
    { label: 'Book appointment', href: '/dashboard/book' },
    { label: 'My appointments', href: '/dashboard/appointments' },
    { label: 'Documents', href: '/dashboard/documents' },
  ],
  Staff: [
    { label: 'Dashboard', href: '/staff' },
    { label: 'Same-day queue', href: '/staff/queue' },
    { label: 'Patient search', href: '/staff/patients' },
    { label: 'Coding workspace', href: '/staff/coding' },
  ],
  Admin: [
    { label: 'User management', href: '/admin' },
    { label: 'Audit log', href: '/admin/audit' },
  ],
};

export default function AppShell({ children }: { children: React.ReactNode }) {
  const { role, clearAuth } = useAuth();
  const pathname = usePathname();
  const router = useRouter();

  // Unauthenticated users are redirected by the (app) layout; this is a safety guard
  if (!role) {
    return null;
  }

  const navItems = NAV_ITEMS[role];

  function handleSignOut() {
    clearAuth();
    router.push('/login');
  }

  return (
    <div className={styles.shell}>
      {/* ── Sidebar navigation (desktop) ── */}
      <nav
        className={styles.sidebar}
        aria-label={`${role} navigation`}
      >
        {/* Brand */}
        <div className={styles.sidebarBrand} aria-label="ClinIQ">
          <span className={styles.brandPrimary}>Clin</span>
          <span className={styles.brandAccent}>IQ</span>
        </div>

        {/* Role badge */}
        <span className={styles.roleBadge} aria-label={`Signed in as ${role}`}>
          {role}
        </span>

        <ul className={styles.navList} role="list">
          {navItems.map((item) => {
            const isActive = pathname === item.href;
            return (
              <li key={item.href}>
                <Link
                  href={item.href}
                  className={`${styles.navLink} ${isActive ? styles.navLinkActive : ''}`}
                  aria-current={isActive ? 'page' : undefined}
                >
                  {item.label}
                </Link>
              </li>
            );
          })}
        </ul>

        <button
          type="button"
          onClick={handleSignOut}
          className={styles.signOutButton}
        >
          Sign out
        </button>
      </nav>

      {/* ── Main content area ── */}
      <main className={styles.main} id="main-content">
        {children}
      </main>
    </div>
  );
}
