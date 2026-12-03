import type { PropsWithChildren } from 'react';
import type { Session } from '../types';

export function PermissionRoute({ session, children }: PropsWithChildren<{ session: Session | null }>) {
  return session?.role.toLowerCase() === 'admin' ? <>{children}</> : <section className="panel"><h2>Administrator access required</h2><p>Your signed-in role cannot open this area.</p></section>;
}
