import type { PickerStore, PickerWorkspace } from '../../../types';

type ShiftPageProps = {
  stores: PickerStore[];
  storeId: string;
  onStoreChange: (id: string) => void;
  online: boolean;
  activeShift: PickerWorkspace['shifts'][number] | undefined;
  workspace: PickerWorkspace | null;
  busy: boolean;
  onToggleShift: () => void;
};

export function ShiftPage({ stores, storeId, onStoreChange, online, activeShift, workspace, busy, onToggleShift }: ShiftPageProps) {
  return (
    <section className="panel shift-panel">
      <small className="eyebrow">STORE ACCESS</small>
      <h2>Start your picker shift</h2>
      <p>Choose your branch before checking in. Your active store is saved to the team schedule.</p>
      <label>
        Store location
        <select value={storeId} disabled={online} onChange={event => onStoreChange(event.target.value)}>
          <option value="">Choose a store</option>
          {stores.map(store => <option key={store.id} value={store.id}>{store.name} · {store.address}</option>)}
        </select>
      </label>
      <button className={online ? 'button-secondary' : 'button-primary'} disabled={busy || !storeId} onClick={onToggleShift}>
        {busy ? 'Saving…' : online ? 'Check out and end shift' : 'Check in and start shift'}
      </button>
      <h3>Recent shifts</h3>
      {workspace?.shifts.length ? workspace.shifts.slice(0, 8).map(shift => (
        <div className="shift-row" key={shift.id}>
          <b>{stores.find(store => store.id === shift.storeId)?.name || shift.storeId}</b>
          <span>{new Date(shift.startsAt).toLocaleString()} · {shift.status}</span>
        </div>
      )) : <p className="muted">No picker shifts recorded yet.</p>}
    </section>
  );
}
