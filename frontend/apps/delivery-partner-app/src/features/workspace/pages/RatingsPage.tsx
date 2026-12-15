import { useEffect, useState } from 'react';
import { api } from '../../../services/api';

type Rating = { id: string; orderId: string; score: number; feedback?: string | null };
type Summary = { average: number; total: number; ratings: Rating[] };
export function RatingsPage() {
  const [summary, setSummary] = useState<Summary | null>(null); const [error, setError] = useState('');
  useEffect(() => { void api<Summary>('/features/riders/me/ratings').then(setSummary).catch(cause => setError(cause instanceof Error ? cause.message : 'Could not load ratings.')); }, []);
  return <section className="panel"><small className="eyebrow">CUSTOMER FEEDBACK</small><h2>Your ratings</h2>{error && <div className="alert" role="alert">{error}</div>}<div className="rating-summary"><b>{summary?.average.toFixed(2) ?? '—'} / 5</b><span>{summary?.total ?? 0} customer ratings</span></div>{summary?.ratings.length ? <div className="delivery-history-list">{summary.ratings.map(rating => <article className="incentive-card" key={rating.id}><b>{'★'.repeat(rating.score)}{'☆'.repeat(5 - rating.score)}</b><p>Order #{rating.orderId.slice(-8).toUpperCase()}</p><p>{rating.feedback || 'No written feedback.'}</p></article>)}</div> : <p className="muted">Customer ratings will appear here after completed deliveries are reviewed.</p>}</section>;
}
