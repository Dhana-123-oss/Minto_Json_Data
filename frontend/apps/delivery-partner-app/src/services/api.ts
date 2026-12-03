import type { RiderSession } from '../types';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5080/api/v1';
export function getSession(): RiderSession | null {
  try { return JSON.parse(localStorage.getItem('minto_rider_session') || 'null') as RiderSession | null; }
  catch { return null; }
}
export function saveSession(session: RiderSession) { localStorage.setItem('minto_rider_session', JSON.stringify(session)); }
export function clearSession() { localStorage.removeItem('minto_rider_session'); }
export async function api<T>(path: string, body?: unknown, method = body === undefined ? 'GET' : 'POST'): Promise<T> {
  const session = getSession();
  const response = await fetch(`${API_URL}${path}`, { method, headers: { 'Content-Type': 'application/json', ...(session?.accessToken ? { Authorization: `Bearer ${session.accessToken}` } : {}) }, body: body === undefined ? undefined : JSON.stringify(body) });
  if (!response.ok) {
    let message = response.status === 401 ? 'Your session expired. Please sign in again.' : response.status === 403 ? 'This action is not available for your account.' : response.status === 404 && path === '/operations/rider/development-allocate' ? 'The local order code is not enabled in the running API yet. Restart Minto.Api, then try again.' : 'The request could not be completed. Please try again.';
    try { const error = await response.json(); message = error.detail || error.error || error.message || message; } catch { /* retain status message */ }
    if (response.status === 401 && !path.startsWith('/identity/')) {
      clearSession();
      window.dispatchEvent(new CustomEvent('minto:rider-session-expired', { detail: message }));
    }
    throw new Error(message);
  }
  return response.status === 204 ? undefined as T : response.json() as Promise<T>;
}
