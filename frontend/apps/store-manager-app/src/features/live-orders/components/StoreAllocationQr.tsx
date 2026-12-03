import { useCallback, useEffect, useState } from 'react';
import { api } from '../../../services/api';
import { QrCode } from './QrCode';

type AllocationQr = { payload: string; expiresAt: string; refreshAfterSeconds: number };

export function StoreAllocationQr({ storeId, storeName, isOpen }: { storeId: string; storeName: string; isOpen: boolean }) {
  const [qr, setQr] = useState<AllocationQr | null>(null);
  const [error, setError] = useState('');
  const refresh = useCallback(async () => {
    if (!storeId) return;
    try { setQr(await api<AllocationQr>(`/features/stores/${storeId}/allocation-qr`)); setError(''); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not refresh the store QR.'); }
  }, [storeId]);
  useEffect(() => { setQr(null); void refresh(); const timer = window.setInterval(() => void refresh(), 3_000); return () => window.clearInterval(timer); }, [refresh]);

  return <section className="content-panel allocation-panel">
    <div className="section-heading"><div><small>LIVE RIDER ALLOCATION</small><h2>Store allocation QR</h2><p>Keep this QR visible at the store entrance or handoff counter. A rider scans it to receive one ready order.</p></div></div>
    {!storeId ? <p>Select a branch to display its rider QR.</p> : <div className="allocation-card">
      <div className="allocation-qr-frame">{qr ? <QrCode value={qr.payload}/> : <span>Loading QR…</span>}</div>
      <div className="allocation-copy"><small>MINTO FRESH HUB · LIVE STORE QR</small><h3>{storeName}</h3><p>{isOpen ? 'Rider must be online and KYC approved. The oldest ready order for this branch is assigned after the scan.' : 'This branch is closed. The QR will not assign orders until the branch reopens.'}</p><span className={isOpen ? 'qr-live' : 'qr-closed'}><i/>{isOpen ? 'Live · refreshes after assignment' : 'Branch closed'}</span><button className="outline-button" disabled={!isOpen} onClick={() => void refresh()}>↻ Refresh QR</button></div>
    </div>}
    {error && <p className="qr-error" role="alert">{error}</p>}
    <small className="qr-footnote">The store QR only allocates an order. The picker’s package QR is scanned separately at pickup.</small>
  </section>;
}
