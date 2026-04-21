import type { Metadata } from 'next';
import './globals.css';
import { AuthProvider } from '@/context/AuthContext';

export const metadata: Metadata = {
  title: {
    template: '%s — ClinIQ',
    default: 'ClinIQ',
  },
  description: 'Unified Patient Access & Clinical Intelligence Platform',
};

export default function RootLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <html lang="en">
      <body>
        {/* AuthProvider wraps all routes so both login and app shell share state */}
        <AuthProvider>{children}</AuthProvider>
      </body>
    </html>
  );
}
