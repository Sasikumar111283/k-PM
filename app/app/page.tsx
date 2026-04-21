import { redirect } from 'next/navigation';

/** Root redirect — unauthenticated users go to login */
export default function RootPage() {
  redirect('/login');
}
