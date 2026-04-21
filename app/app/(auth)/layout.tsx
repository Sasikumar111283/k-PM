import type { Metadata } from 'next';

export const metadata: Metadata = {
  title: 'Sign in',
};

/** Public auth layout — centred single-column, no app chrome */
export default function AuthLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <main
      style={{
        minHeight: '100vh',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        backgroundColor: 'var(--surface-page)',
        padding: 'var(--s6) var(--s4)',
      }}
    >
      {children}
    </main>
  );
}
