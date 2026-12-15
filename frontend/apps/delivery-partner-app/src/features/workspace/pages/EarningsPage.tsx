import { useCallback, useEffect, useState } from 'react';
import type { RiderOverview } from '../../../types';
import { api } from '../../../services/api';

type Finance = {
  delivered: { id: string; riderPay: number; paymentMethod: string; deliveredAt: string }[];
  performance: { period: string; ordersCompleted: number; earnings: number }[];
  settlements: { id: string; collectedAmount: number; settledAmount: number; createdAt: string; settledAt?: string | null }[];
  cashInHand: number; settledCash: number; financeProviderSetupRequired: boolean;
};
type PayoutAccount = { connected: boolean; stripeAccountId?: string | null; detailsSubmitted: boolean; payoutsEnabled: boolean };
type Payout = { id: string; amount: number; status: string; periodType: string; periodStart: string; periodEnd: string; createdAt: string; confirmedAt?: string | null; note?: string | null };
const money = (amount: number) => `₹${amount.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;

export function EarningsPage({ overview }: { overview: RiderOverview | null }) {
  const [finance, setFinance] = useState<Finance | null>(null); const [account, setAccount] = useState<PayoutAccount | null>(null); const [payouts, setPayouts] = useState<Payout[]>([]);
  const [email, setEmail] = useState(''); const [error, setError] = useState(''); const [notice, setNotice] = useState(''); const [loading, setLoading] = useState(true); const [busy, setBusy] = useState(false);
  const refresh = useCallback(async () => { const [summary, accountStatus, history, application] = await Promise.all([api<Finance>('/features/riders/me/finance'), api<PayoutAccount>('/features/riders/me/payout-account'), api<Payout[]>('/features/riders/me/payouts'), api<{ email?: string | null }>('/rider-application')]); setFinance(summary); setAccount(accountStatus); setPayouts(history); setEmail(current => current || application.email || ''); }, []);
  useEffect(() => { void refresh().catch(cause => setError(cause instanceof Error ? cause.message : 'Could not load your finance details.')).finally(() => setLoading(false)); }, [refresh]);
  const now = new Date(); const today = now.toDateString(); const monday = new Date(now); monday.setHours(0, 0, 0, 0); monday.setDate(monday.getDate() - ((monday.getDay() + 6) % 7));
  const delivered = finance?.delivered ?? [];
  const daily = delivered.filter(row => new Date(row.deliveredAt).toDateString() === today).reduce((total, row) => total + row.riderPay, 0);
  const weekly = delivered.filter(row => new Date(row.deliveredAt) >= monday).reduce((total, row) => total + row.riderPay, 0);
  async function connectPayoutAccount() {
    setBusy(true); setError(''); setNotice('');
    try { const result = await api<{ onboardingUrl: string }>('/features/riders/me/payout-account/onboarding', { email: email.trim() }); window.location.assign(result.onboardingUrl); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not open bank account setup.'); setBusy(false); }
  }
  async function requestPayout(period: 'daily' | 'weekly') {
    setBusy(true); setError(''); setNotice('');
    try { const result = await api<{ payout: Payout; alreadyRequested: boolean }>(`/features/riders/me/payouts/${period}`, {}); setNotice(result.alreadyRequested ? `${period === 'daily' ? 'Daily' : 'Weekly'} payout for this period was already requested.` : `${period === 'daily' ? 'Daily' : 'Weekly'} payout submitted: ${money(result.payout.amount)} · ${result.payout.status}.`); await refresh(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Payout could not be requested.'); }
    finally { setBusy(false); }
  }
  async function retryPayout(id: string) {
    setBusy(true); setError(''); setNotice('');
    try { const result = await api<Payout>(`/features/riders/me/payouts/${id}/retry`, {}); setNotice(`Payout retry submitted: ${result.status}.`); await refresh(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Payout retry failed.'); }
    finally { setBusy(false); }
  }
  return <div className="rider-finance-page">
    <section className="stats" aria-label="Earnings summary"><article><small>Today’s delivery pay</small><b>{loading ? '…' : money(daily)}</b><span>From completed deliveries</span></article><article><small>This week</small><b>{loading ? '…' : money(weekly)}</b><span>Monday to today</span></article><article><small>Completed deliveries</small><b>{overview?.completedOrders ?? '—'}</b><span>Recorded by Minto</span></article></section>
    {error && <div className="alert" role="alert">{error}</div>}{notice && <div className="notice" role="status">{notice}</div>}
    <section className="panel"><small className="eyebrow">BANK ACCOUNT & PAYOUT SETUP</small><h2>Stripe payout account</h2>{account?.payoutsEnabled ? <p>Your payout account is connected and enabled. Use Manage bank details to review or update the bank details on Stripe.</p> : <p>Complete secure Stripe Connect setup to receive bank payouts. Your bank details are collected and managed by Stripe.</p>}<label>Email for your payout account<input type="email" autoComplete="email" value={email} onChange={event => setEmail(event.target.value)} placeholder="name@example.com" required /></label><p>Account status: {account?.detailsSubmitted ? 'Details submitted' : 'Setup incomplete'} · Payouts: {account?.payoutsEnabled ? 'Enabled' : 'Not enabled'}</p><button className="button-primary" disabled={busy || !email.includes('@')} onClick={() => void connectPayoutAccount()}>{busy ? 'Opening secure setup…' : account?.connected ? 'Manage bank details' : 'Set up bank payouts'}</button></section>
    <section className="panel"><small className="eyebrow">DAILY & WEEKLY PAYOUTS</small><h2>Request a payout</h2><p>Daily requests cover the previous UTC calendar day. Weekly requests cover the previous complete UTC week. Only completed delivery pay is included.</p><div className="step-navigation"><button className="button-secondary" disabled={busy || !account?.payoutsEnabled} onClick={() => void requestPayout('daily')}>Request previous-day payout</button><button className="button-primary" disabled={busy || !account?.payoutsEnabled} onClick={() => void requestPayout('weekly')}>Request previous-week payout</button></div>{!account?.payoutsEnabled && <p className="hint">Finish Stripe payout account setup before requesting funds.</p>}<h3>Payout history</h3>{payouts.length ? <div className="items-list">{payouts.map(payout => <div key={payout.id}><span>{payout.periodType} · {payout.periodStart} – {payout.periodEnd} · {new Date(payout.createdAt).toLocaleString()} · {payout.status}</span><b>{money(payout.amount)}</b>{(payout.status === 'Prepared' || payout.status === 'Stripe:failed' || payout.status === 'Stripe:canceled') && <button className="button-secondary" disabled={busy} onClick={() => void retryPayout(payout.id)}>Retry payout</button>}</div>)}</div> : <p className="muted">Daily and weekly payout requests will appear here.</p>}</section>
    <div className="two-panels"><section className="panel"><small className="eyebrow">DELIVERY EARNINGS</small><h2>Recent completed orders</h2>{loading ? <p>Loading earnings…</p> : !delivered.length ? <p className="muted">Completed delivery earnings will appear here.</p> : <div className="items-list">{delivered.slice(0, 30).map(row => <div key={row.id}><span>#{row.id.slice(-8).toUpperCase()} · {new Date(row.deliveredAt).toLocaleString()} · {row.paymentMethod}</span><b>{money(row.riderPay)}</b></div>)}</div>}</section>
      <section className="panel"><small className="eyebrow">CASH RECONCILIATION</small><h2>COD settlement</h2><p>Cash to hand over: <b>{money(finance?.cashInHand ?? 0)}</b></p><p>Cash settled: <b>{money(finance?.settledCash ?? 0)}</b></p><h3>Recent handovers</h3>{finance?.settlements.length ? finance.settlements.slice(0, 8).map(row => <p key={row.id}>{new Date(row.createdAt).toLocaleDateString()} · collected {money(row.collectedAmount)} · {row.settledAt ? `settled ${money(row.settledAmount)}` : 'awaiting store confirmation'}</p>) : <p className="muted">No cash handovers recorded.</p>}</section></div>
  </div>;
}
