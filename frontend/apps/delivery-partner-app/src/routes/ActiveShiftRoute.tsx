import type { PropsWithChildren } from 'react';
export function ActiveShiftRoute({ active, children }: PropsWithChildren<{ active: boolean }>) { return active ? children : <p role="status">Go online to access active shift tools.</p>; }
