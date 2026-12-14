import type { PickerOrder } from '../../../types';
import { PackingChecklist, type QualityState } from '../components/PackingChecklist';
import { PackageCreator, type PickerPackage } from '../components/PackageCreator';
import { QrCode } from '../components/QrCode';

type Details = { handover?: { riderId: string }; packages?: PickerPackage[]; rider?: {id:string;name:string;phone:string} | null } | null;
type Props = { order: PickerOrder; items: import('../../../types').PickerItem[]; quality: QualityState; setQuality: (value: QualityState) => void; packages: PickerPackage[]; setPackages: (value: PickerPackage[]) => void; details: Details; onSaveQuality: () => void; onSavePackages: () => void; onHandover: (riderId:string,code:string)=>void; busy: boolean };

export function PackingPage({ order, items, quality, setQuality, packages, setPackages, details, onSaveQuality, onSavePackages, onHandover, busy }: Props) {
  const complete = quality.freshnessPassed && quality.damageFree && quality.packingComplete;
  return <section className="packing-panel">
    <header className="work-section-heading"><div><small className="eyebrow">ORDER #{order.id.slice(-8).toUpperCase()}</small><h2>{order.status === 'ReadyForPickup' ? 'Ready for rider pickup' : order.status === 'Assigned' ? 'Rider assigned · prepare handoff' : order.status === 'Accepted' ? 'Rider is at the store' : 'Pack with care'}</h2></div><span className="step-badge">{['ReadyForPickup', 'Assigned', 'Accepted'].includes(order.status) ? 'ORDER HANDOFF' : 'FINAL CHECKS'}</span></header>
    {!['ReadyForPickup', 'Assigned', 'Accepted'].includes(order.status) && <><p>Assign each picked item to a labeled bag and check the package before marking the order ready.</p><PackageCreator packages={packages} items={items} onChange={setPackages} disabled={busy}/><div className="package-labels">{packages.map(pack=><div key={pack.id}><QrCode value={`MINTO:BAG:${order.id}:${pack.id}`} size={72}/><span><b>{pack.label}</b><small>{pack.itemIds.length} products · {pack.id.slice(0,8)}</small></span></div>)}</div><div className="packing-actions"><button className="button-secondary" disabled={busy||items.some(item=>item.picked>0&&!packages.some(pack=>pack.itemIds.includes(item.id)))} onClick={onSavePackages}>Save package assignments</button></div><PackingChecklist value={quality} onChange={setQuality} disabled={busy}/><div className="packing-actions"><button className="button-secondary" disabled={busy || !complete} onClick={onSaveQuality}>Save quality check</button></div></>}
    {['ReadyForPickup', 'Assigned', 'Accepted'].includes(order.status) && <>
      <div className="pickup-code-card">
        <div><small>ORDER PICKUP QR · ATTACH TO THE ORDER</small><strong>Confirm the assigned rider at handover</strong><p>Verify the rider account below and confirm the code they provide before the packages leave.</p>{order.pickupCode && <div className="pickup-manual-code"><small>PICKUP VERIFICATION CODE</small><b>{order.pickupCode}</b></div>}<div className="package-labels">{packages.map(pack=><div key={pack.id}><QrCode value={`MINTO:BAG:${order.id}:${pack.id}`} size={72}/><span><b>{pack.label}</b><small>{pack.itemIds.length} products · {pack.id.slice(0,8)}</small></span></div>)}</div></div>
        {order.pickupCode && <QrCode value={`MINTO:PICKUP:${order.id}:${order.pickupCode}`} size={154}/>}
        <button type="button" className="button-secondary print-pickup-qr" disabled={!order.pickupCode} onClick={() => window.print()}>Print package QR</button>
      </div>
      <div className="handover"><b>Rider handover verification</b>{order.riderId ? <><p>Assigned rider: <strong>{details?.rider?.name||order.riderId}</strong>{details?.rider?.phone?` · ${details.rider.phone}`:''}</p>{details?.handover ? <small>Pickup verified and handover recorded.</small> : <form className="handover-form" onSubmit={event=>{event.preventDefault();const form=new FormData(event.currentTarget);onHandover(String(form.get('riderId')),String(form.get('code')))}}><input type="hidden" name="riderId" value={order.riderId}/><label>Rider pickup code<input name="code" inputMode="numeric" pattern="[0-9]{6}" maxLength={6} required placeholder="6-digit code"/></label><button className="button-primary" disabled={busy||order.status!=='Accepted'}>{busy?'Verifying…':'Verify rider & record handover'}</button>{order.status!=='Accepted'&&<small>Handover opens when the assigned rider accepts the delivery.</small>}</form>}</> : <p>Waiting for a delivery partner to accept this order.</p>}</div>
    </>}
  </section>;
}
