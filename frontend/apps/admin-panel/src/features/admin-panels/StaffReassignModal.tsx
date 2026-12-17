import { X } from 'lucide-react';
import type { FormEvent } from 'react';
import type { Row } from '../../types';

export function StaffReassignModal({ staff, stores, storesLoading, busy, onClose, onSubmit }: { staff: Row; stores: Row[]; storesLoading: boolean; busy: boolean; onClose: () => void; onSubmit: (event: FormEvent<HTMLFormElement>) => void }) {
  const staffName = String(staff.fullName || staff.name || staff.email || 'Staff member');
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}><form className="modal" role="dialog" aria-modal="true" onSubmit={onSubmit}>
    <div className="modal-head"><div><span className="eyebrow">STAFF ASSIGNMENT</span><h2>Reassign {staffName}</h2><p>Select the store this staff member should work at.</p></div><button type="button" className="icon-button" onClick={onClose} aria-label="Close"><X size={18}/></button></div>
    <label className="field">New store<select name="storeId" defaultValue={String(staff.storeId || '')} required disabled={storesLoading}><option value="">{storesLoading ? 'Loading stores…' : 'Select a store'}</option>{stores.map(store=><option key={String(store.id)} value={String(store.id)}>{String(store.name || store.address || 'Store')}</option>)}</select></label>
    <div className="modal-actions"><button type="button" className="secondary-button" onClick={onClose}>Cancel</button><button type="submit" className="primary-button compact" disabled={busy || storesLoading}>{busy ? 'Saving…' : 'Save assignment'}</button></div>
  </form></div>;
}
