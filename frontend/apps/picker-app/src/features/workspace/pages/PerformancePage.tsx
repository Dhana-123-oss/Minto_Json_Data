import type { PickerPerformance } from '../../../types';

export function PerformancePage({ performance }: { performance: PickerPerformance | null }) {
  const incentive = performance?.currentMonthIncentive ?? 0;

  return (
    <div className="panel performance-panel">
      <small className="eyebrow">YOUR FULFILLMENT RECORD</small>
      <h2>Picker performance</h2>
      <div className="stats performance-stats">
        <article><small>Orders picked</small><b>{performance?.ordersCompleted ?? 0}</b></article>
        <article><small>Pick accuracy</small><b>{performance?.accuracyPercent ?? 100}%</b></article>
        <article><small>Average pick time</small><b>{performance?.averageMinutes ?? 0} min</b></article>
        <article><small>Items missed</small><b>{performance?.itemsMissed ?? 0}</b></article>
        <article className="incentive-stat">
          <small>{new Date().toLocaleDateString(undefined, { month: 'long', year: 'numeric' })} incentive</small>
          <b>₹{incentive.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</b>
          <span>{performance?.currentMonthIncentiveNote || 'Amount recorded by your manager'}</span>
        </article>
      </div>
      <section className="incentive-history">
        <h3>Monthly incentives</h3>
        {performance?.incentives?.length ? performance.incentives.map(item => (
          <article key={item.id}>
            <b>{new Date(`${item.period}T00:00:00`).toLocaleDateString(undefined, { month: 'long', year: 'numeric' })}</b>
            <strong>₹{item.amount.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</strong>
            <small>{item.note || 'Manager configured'}</small>
          </article>
        )) : <p className="muted">No incentive amount has been recorded yet. Your manager can add the amount for each month.</p>}
      </section>
    </div>
  );
}
