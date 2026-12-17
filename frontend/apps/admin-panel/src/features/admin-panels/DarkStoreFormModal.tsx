import { X } from 'lucide-react';
import type { FormEvent } from 'react';
import type { Row } from '../../types';

type Props = { store: Row; managers: Row[]; managersLoading: boolean; busy: boolean; onClose: () => void; onSubmit: (event: FormEvent<HTMLFormElement>) => void };

export function DarkStoreFormModal({ store, managers, managersLoading, busy, onClose, onSubmit }: Props) {
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}>
    <form className="modal dark-store-modal" role="dialog" aria-modal="true" aria-labelledby="dark-store-title" onSubmit={onSubmit}>
      <div className="modal-head"><div><span className="eyebrow">STORE OPERATIONS</span><h2 id="dark-store-title">Mark as dark store</h2><p>{String(store.name || 'Configure this store for dark-store operations.')}</p></div><button type="button" className="icon-button" onClick={onClose} aria-label="Close"><X size={18}/></button></div>
      <p className="dark-store-intro">Set the order capacity, operating hours, and manager in one step.</p>
      <div className="form-row">
        <label className="field">Maximum active orders<input name="orderCapacity" type="number" min="0" step="1" defaultValue={Number(store.orderCapacity || 20)} required/></label>
        <label className="field">Delivery radius (km)<input name="deliveryRadiusKm" type="number" min="0.1" step="0.1" defaultValue={Number(store.deliveryRadiusKm || 5)} required/></label>
      </div>
      <div className="form-row">
        <label className="field">Opens at<input name="opensAt" type="time" defaultValue={String(store.opensAt || '08:00').slice(0,5)} required/></label>
        <label className="field">Closes at<input name="closesAt" type="time" defaultValue={String(store.closesAt || '22:00').slice(0,5)} required/></label>
      </div>
      <label className="field">Assigned manager <span className="optional-note">Optional</span><select name="managerId" defaultValue={String(store.darkStoreManagerId || '')} disabled={managersLoading}><option value="">{managersLoading ? 'Loading managers…' : 'Select a manager'}</option>{managers.map(manager => <option key={String(manager.id)} value={String(manager.id)}>{String(manager.fullName || manager.name || manager.email || 'Manager')}{manager.email && manager.fullName ? ` · ${String(manager.email)}` : ''}</option>)}</select></label>
      <label className="dark-store-open"><input name="isOpen" type="checkbox" defaultChecked={store.isOpen === true}/><span><b>Accept orders now</b><small>Controls whether the dark store is currently open.</small></span></label>
      <div className="modal-actions"><button type="button" className="secondary-button" onClick={onClose}>Cancel</button><button type="submit" className="primary-button compact" disabled={busy}>{busy ? 'Saving…' : 'Create dark store'}</button></div>
    </form>
  </div>;
}
