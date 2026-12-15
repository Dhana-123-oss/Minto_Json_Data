import type { RiderOrder, RiderOverview } from '../../../types';

export function RiderOverviewStats({ orders, overview, online }: {
  orders: RiderOrder[];
  overview: RiderOverview | null;
  online: boolean;
}) {
  return (
    <section className="stats" aria-label="Delivery overview">
      <article><small>In your queue</small><b>{orders.length}</b><span>Current delivery assignments</span></article>
      <article><small>Completed deliveries</small><b>{overview?.completedOrders ?? '—'}</b><span>Recorded by Minto</span></article>
      <article className={online ? 'online-stat' : ''}><small>Your availability</small><b>{online ? 'Online' : 'Offline'}</b><span>{online ? 'Ready for assignments' : 'Not receiving new work'}</span></article>
    </section>
  );
}
