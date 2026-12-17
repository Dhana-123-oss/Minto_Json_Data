import { X } from 'lucide-react';
import type { FormEvent } from 'react';
import type { Row } from '../../types';

export function StaffFormModal({ role, stores, storesLoading, busy, onClose, onSubmit }: { role: 'Picker' | 'Manager'; stores: Row[]; storesLoading: boolean; busy: boolean; onClose: () => void; onSubmit: (event: FormEvent<HTMLFormElement>) => void }) {
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}><form className="modal" role="dialog" aria-modal="true" onSubmit={onSubmit}>
    <div className="modal-head"><div><span className="eyebrow">CENTRAL ADMIN</span><h2>Add {role.toLowerCase()}</h2><p>Enter the staff account details below.</p></div><button type="button" className="icon-button" onClick={onClose} aria-label="Close"><X size={18}/></button></div>
    <label className="field">Full name<input name="name" required autoFocus/></label><label className="field">Work email<input name="email" type="email" required/></label><label className="field">Assigned store<select name="storeId" required disabled={storesLoading}><option value="">{storesLoading ? 'Loading stores…' : 'Select a store'}</option>{stores.map(store=><option key={String(store.id)} value={String(store.id)}>{String(store.name || store.address || 'Store')}</option>)}</select></label><label className="field">Initial password<input name="password" type="password" minLength={12} required/><small className="optional-note">At least 12 characters</small></label>
    <div className="modal-actions"><button type="button" className="secondary-button" onClick={onClose}>Cancel</button><button type="submit" className="primary-button compact" disabled={busy}>{busy ? 'Saving…' : `Create ${role.toLowerCase()}`}</button></div>
  </form></div>;
}
