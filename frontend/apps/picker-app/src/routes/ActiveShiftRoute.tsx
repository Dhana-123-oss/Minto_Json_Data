import type { PropsWithChildren } from 'react';
export function ActiveShiftRoute({ active, children }: PropsWithChildren<{ active: boolean }>) { return active ? children : <p role="status">Start your shift to access active picking tools.</p>; }
