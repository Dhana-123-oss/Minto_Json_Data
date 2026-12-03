import type { PickerSession } from '../types';
const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5080/api/v1';
export function getSession(): PickerSession | null { try { return JSON.parse(localStorage.getItem('minto_picker_session') || 'null') as PickerSession | null; } catch { return null; } }
export function saveSession(session: PickerSession) { localStorage.setItem('minto_picker_session', JSON.stringify(session)); }
export function clearSession() { localStorage.removeItem('minto_picker_session'); localStorage.removeItem('minto_session'); }
export async function api<T>(path: string, body?: unknown, method = body === undefined ? 'GET' : 'POST'): Promise<T> {
  const session = getSession();
  const response = await fetch(`${API_URL}${path}`, { method, headers: { 'Content-Type': 'application/json', ...(session?.accessToken ? { Authorization: `Bearer ${session.accessToken}` } : {}) }, body: body === undefined ? undefined : JSON.stringify(body) });
  if (!response.ok) { let message = response.status === 401 ? 'Your session expired. Please sign in again.' : response.status === 403 ? 'This action is not available for your account.' : 'The request could not be completed. Please try again.'; try { const result = await response.json(); message = result.detail || result.error || result.message || message; } catch { /* preserve status message */ } throw new Error(message); }
  return response.status === 204 ? undefined as T : response.json() as Promise<T>;
}
