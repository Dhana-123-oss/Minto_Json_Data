export type SessionInfo = { accessToken: string; userId?: string; name: string; role: string };
export type LiveOrder = { id: string; status: string; address: string; total: number; paymentMethod: string; paymentCompleted: boolean; riderId?: string; pickerId?: string; pickupCode?: string; createdAt: string; lines: { productId: string; productName: string; quantity: number; unitPrice: number }[] };
export function currentSession(): SessionInfo {
    return JSON.parse(localStorage.getItem('minto_session') || '{}');
}
export async function request<T>(path: string, body?: unknown, method = body === undefined ? 'GET' : 'POST'): Promise<T> {
    const response = await fetch(`${import.meta.env.VITE_API_URL || 'http://localhost:5080/api/v1'}${path}`, {
        method, headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${currentSession().accessToken}` },
        body: body === undefined ? undefined : JSON.stringify(body)
    });
    if (!response.ok) {
        let message = response.status === 403 ? 'You do not have permission for this action.' : response.status === 401 ? 'Your session has expired. Please sign in again.' : 'The request could not be completed. Please retry.';
        try { const error = await response.json(); message = error.error || error.detail || error.message || message; } catch { /* preserve safe status message */ }
        throw new Error(message);
    }
    return response.status === 204 ? undefined as T : response.json();
}
export const money = (value: number) => new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value);
export const label = (value: string) => value.replace(/([a-z])([A-Z])/g, '$1 $2');
