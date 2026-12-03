import type { PropsWithChildren } from 'react';
import { getSession } from '../services/api';
export function ProtectedRoute({ children }: PropsWithChildren) { return getSession() ? children : null; }
