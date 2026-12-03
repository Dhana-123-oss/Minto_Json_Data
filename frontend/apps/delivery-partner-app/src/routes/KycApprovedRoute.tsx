import type { PropsWithChildren } from 'react';
export function KycApprovedRoute({ approved, children }: PropsWithChildren<{ approved: boolean }>) { return approved ? children : <p role="status">KYC approval is required for this action.</p>; }
