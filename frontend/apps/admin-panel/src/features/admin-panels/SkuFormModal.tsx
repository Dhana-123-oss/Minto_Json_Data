import { X } from 'lucide-react';
import type { FormEvent } from 'react';
import type { Row } from '../../types';

export function SkuFormModal({ product, busy, onClose, onSubmit }: { product: Row; busy: boolean; onClose: () => void; onSubmit: (event: FormEvent<HTMLFormElement>) => void }) {
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}><form className="modal" role="dialog" aria-modal="true" onSubmit={onSubmit}>
    <div className="modal-head"><div><span className="eyebrow">PRODUCT CATALOG</span><h2>Set global SKU</h2><p>{String(product.productName || product.name || 'Enter a unique SKU code for this product.')}</p></div><button type="button" className="icon-button" onClick={onClose} aria-label="Close"><X size={18}/></button></div>
    <label className="field">SKU code<input name="skuCode" defaultValue={String(product.skuCode || '')} placeholder="e.g. MINTO-APL-001" pattern="[A-Za-z0-9._-]*" title="Use letters, numbers, dots, underscores, or hyphens" autoFocus/></label>
    <small className="sku-help">Use letters, numbers, dots, underscores, or hyphens.</small>
    <div className="modal-actions"><button type="button" className="secondary-button" onClick={onClose}>Cancel</button><button type="submit" className="primary-button compact" disabled={busy}>{busy ? 'Saving…' : 'Save SKU'}</button></div>
  </form></div>;
}
