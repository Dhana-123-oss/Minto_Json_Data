import type { PropsWithChildren } from 'react';

export function MfaRequiredRoute({ children, configured = false, verified = false }: PropsWithChildren<{ configured?: boolean; verified?: boolean }>) {
  if (!configured) return <section className="panel unavailable"><h2>MFA provider is not configured</h2><p>Connect an identity provider with MFA support before marking this route as protected.</p></section>;
  if (!verified) return <section className="panel unavailable"><h2>Additional verification required</h2><p>Complete the identity provider's MFA challenge to continue.</p></section>;
  return <>{children}</>;
}
