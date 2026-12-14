import { API_BASE } from '../config/env';

export async function api<T>(path: string, init: RequestInit = {}, token?: string): Promise<T> {
  const isForm = typeof FormData !== 'undefined' && init.body instanceof FormData;
  const response = await fetch(`${API_BASE}${path}`, {
    ...init,
    headers: { ...(!isForm ? { 'Content-Type': 'application/json' } : {}), ...(token ? { Authorization: `Bearer ${token}` } : {}), ...init.headers },
  });
  if (!response.ok) {
    const body = await response.text();
    let message = body || `Request failed (${response.status})`;
    try { const parsed = JSON.parse(body) as { error?: string; message?: string; title?: string; detail?: string }; message = parsed.error || parsed.message || parsed.detail || parsed.title || message; } catch { /* Keep plain text errors readable. */ }
    throw new Error(message);
  }
  return response.status === 204 ? undefined as T : await response.json() as T;
}

export const json = (method: string, body?: unknown): RequestInit => ({ method, ...(body === undefined ? {} : { body: JSON.stringify(body) }) });
