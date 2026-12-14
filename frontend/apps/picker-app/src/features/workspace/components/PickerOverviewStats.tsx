import type { PickerStore, PickerWorkspace } from '../../../types';

type PickerOverviewStatsProps = {
  orderCount: number;
  workspace: PickerWorkspace | null;
  online: boolean;
  stores: PickerStore[];
  activeShift: PickerWorkspace['shifts'][number] | undefined;
};

export function PickerOverviewStats({ orderCount, workspace, online, stores, activeShift }: PickerOverviewStatsProps) {
  return (
    <section className="stats">
      <article><small>Orders to prepare</small><b>{orderCount}</b><span>Assigned and waiting in your queue</span></article>
      <article><small>Completed orders</small><b>{workspace?.completedOrders ?? '—'}</b><span>Recorded by Minto</span></article>
      <article className={online ? 'shift-on' : ''}>
        <small>Current shift</small>
        <b>{online ? 'Checked in' : 'Not started'}</b>
        <span>{online ? stores.find(store => store.id === activeShift?.storeId)?.name : 'Select store and start shift'}</span>
      </article>
    </section>
  );
}
