import { X } from 'lucide-react';
import type { FormEvent } from 'react';
import type { Row } from '../../types';

export function PickerIncentiveModal({ staff, busy, onClose, onSubmit }: { staff: Row; busy: boolean; onClose: () => void; onSubmit: (event: FormEvent<HTMLFormElement>) => void }) {
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}><form className="modal" role="dialog" aria-modal="true" onSubmit={onSubmit}>
    <div className="modal-head"><div><span className="eyebrow">PICKER PERFORMANCE</span><h2>Set picker incentive</h2><p>{String(staff.fullName || staff.name || staff.email || 'Update monthly incentive')}</p></div><button type="button" className="icon-button" onClick={onClose} aria-label="Close"><X size={18}/></button></div>
    <div className="form-row"><label className="field">Incentive month<input name="period" type="month" defaultValue={new Date().toISOString().slice(0,7)} required/></label><label className="field">Incentive amount (₹)<input name="amount" type="number" min="0" step="0.01" defaultValue={String(staff.currentMonthIncentive || 0)} required/></label></div>
    <label className="field">Reason / note<input name="note" required placeholder="Why is this incentive being awarded?"/></label>
    <div className="modal-actions"><button type="button" className="secondary-button" onClick={onClose}>Cancel</button><button type="submit" className="primary-button compact" disabled={busy}>{busy ? 'Saving…' : 'Save incentive'}</button></div>
  </form></div>;
}
