import type { PropsWithChildren } from 'react';
export function StoreAccessRoute({ hasStore, children }: PropsWithChildren<{ hasStore: boolean }>) { return hasStore ? children : <p role="status">Select a store to continue.</p>; }
