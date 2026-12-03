import type { PropsWithChildren } from 'react';
import type { Session } from '../types';

export function ProtectedRoute({ session, children }: PropsWithChildren<{ session: Session | null }>) {
  if (!session) return <p className="notice">Sign in to access Central Admin.</p>;
  return <>{children}</>;
}
