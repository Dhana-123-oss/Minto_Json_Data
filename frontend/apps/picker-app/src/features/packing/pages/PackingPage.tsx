import type { PickerOrder } from '../../../types';
import { PackingChecklist, type QualityState } from '../components/PackingChecklist';
import { PackageCreator } from '../components/PackageCreator';
import { QrCode } from '../components/QrCode';

type Details = { handover?: { riderId: string }; quality?: QualityState } | null;
type Props = { order: PickerOrder; quality: QualityState; setQuality: (value: QualityState) => void; packages: number; setPackages: (value: number) => void; details: Details; onSaveQuality: () => void; busy: boolean };

export function PackingPage({ order, quality, setQuality, packages, setPackages, details, onSaveQuality, busy }: Props) {
  const complete = Object.values(quality).every(Boolean);
  return <section className="packing-panel">
    <header className="work-section-heading"><div><small className="eyebrow">ORDER #{order.id.slice(-8).toUpperCase()}</small><h2>{order.status === 'ReadyForPickup' ? 'Ready for rider pickup' : order.status === 'Assigned' ? 'Rider assigned · prepare handoff' : order.status === 'Accepted' ? 'Rider is at the store' : 'Pack with care'}</h2></div><span className="step-badge">{['ReadyForPickup', 'Assigned', 'Accepted'].includes(order.status) ? 'ORDER HANDOFF' : 'FINAL CHECKS'}</span></header>
    {!['ReadyForPickup', 'Assigned', 'Accepted'].includes(order.status) && <><p>Check each package before marking this order ready for pickup.</p><PackageCreator count={packages} onChange={setPackages}/><PackingChecklist value={quality} onChange={setQuality} disabled={busy}/><div className="packing-actions"><button className="button-secondary" disabled={busy || !complete} onClick={onSaveQuality}>Save quality check</button></div></>}
    {['ReadyForPickup', 'Assigned', 'Accepted'].includes(order.status) && <>
      <div className="pickup-code-card">
        <div><small>ORDER PICKUP QR · ATTACH TO THIS PACKAGE</small><strong>Scan to confirm the correct order</strong><p>Ask the assigned rider to scan this package QR before it leaves the store.</p>{order.pickupCode && <div className="pickup-manual-code"><small>LOCAL PICKUP CODE · TELL THE RIDER</small><b>{order.pickupCode}</b></div>}</div>
        {order.pickupCode && <QrCode value={`MINTO:PICKUP:${order.id}:${order.pickupCode}`} size={154}/>}
        <button type="button" className="button-secondary print-pickup-qr" disabled={!order.pickupCode} onClick={() => window.print()}>Print package QR</button>
      </div>
      <div className="handover"><b>Rider handover</b>{order.riderId ? <><p>Assigned rider: {order.riderId}</p>{details?.handover ? <small>Pickup verified. Handover recorded.</small> : <small>Ask the assigned rider to scan the package QR or enter the six-digit pickup code in the Rider app.</small>}</> : <p>Waiting for a delivery partner to scan the live store allocation QR.</p>}</div>
    </>}
  </section>;
}
