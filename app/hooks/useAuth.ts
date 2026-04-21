/**
 * Thin re-export so callers import from the canonical hooks path.
 * State is managed by AuthContext; this hook provides convenient access.
 */
export { useAuthContext as useAuth } from '@/context/AuthContext';
