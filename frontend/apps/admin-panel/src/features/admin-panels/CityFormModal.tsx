import { useState } from 'react';
import { X } from 'lucide-react';
import type { FormEvent } from 'react';

export function CityFormModal({ busy, onClose, onSubmit }: { busy: boolean; onClose: () => void; onSubmit: (event: FormEvent<HTMLFormElement>) => void }) {
  const [name, setName] = useState('');
  const [code, setCode] = useState('');
  const [codeEdited, setCodeEdited] = useState(false);
  function changeName(value: string) {
    setName(value);
    if (!codeEdited) setCode(value.replace(/[^a-z0-9]/gi, '').slice(0, 8).toUpperCase());
  }
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}><form className="modal" role="dialog" aria-modal="true" onSubmit={onSubmit}>
    <div className="modal-head"><div><span className="eyebrow">GEOGRAPHY</span><h2>Create city</h2><p>Add a city for store and delivery coverage.</p></div><button type="button" className="icon-button" onClick={onClose} aria-label="Close"><X size={18}/></button></div>
    <label className="field">City name<input name="name" value={name} onChange={event => changeName(event.target.value)} required autoFocus/></label>
    <label className="field">City code<input name="code" value={code} onChange={event => { setCodeEdited(true); setCode(event.target.value.toUpperCase()); }} minLength={2} maxLength={12} pattern="[A-Z0-9-]{2,12}" title="Use 2–12 letters, numbers, or hyphens" required/><small className="optional-note">2–12 letters, numbers, or hyphens</small></label>
    <label className="field">Time zone<input name="timeZoneId" defaultValue="Asia/Kolkata" required placeholder="e.g. Asia/Kolkata"/></label>
    <div className="modal-actions"><button type="button" className="secondary-button" onClick={onClose}>Cancel</button><button type="submit" className="primary-button compact" disabled={busy}>{busy ? 'Saving…' : 'Create city'}</button></div>
  </form></div>;
}
