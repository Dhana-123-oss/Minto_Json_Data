import type { RiderOverview } from '../../../types';

export function EarningsPage({ overview }: { overview: RiderOverview | null }) {
  return <div className="two-panels"><section className="panel"><small className="eyebrow">DELIVERY RECORD</small><h2>Completed deliveries</h2><b className="big-number">{overview?.completedOrders ?? '—'}</b><p>Only completed deliveries recorded by the Minto service appear here.</p></section><section className="panel"><small className="eyebrow">PAYOUTS</small><h2>Payout account</h2><p>Payment provider connection is not configured yet. We’ll show payout details here when available.</p></section></div>;
}
