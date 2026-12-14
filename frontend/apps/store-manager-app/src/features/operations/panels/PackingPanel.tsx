import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { date } from '../operationsUtils';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
export function PackingPanel() {
  const { data,actions } = useManagerPanelContext();
  const { rows } = data;
  const { busy,reviewNote,setReviewNote,reviewPacking } = actions;
  return <>
<><label className="review-note">Supervisor note<input value={reviewNote} onChange={e=>setReviewNote(e.target.value)} placeholder="Add a packing review note"/></label><div className="manager-order-list">{rows.map(order=>{const qc=order.qualityCheck as Row|undefined;const passed=Boolean(qc?.freshnessPassed&&qc?.damageFree&&qc?.packingComplete);return <article className="manager-order-card packing-review-card" key={String(order.id)}><b>Order #{String(order.id).slice(-8).toUpperCase()} · {String(order.status)}</b><small>Picker {String(order.pickerId||'Unassigned')} · {date(order.createdAt)}</small><p>{Array.isArray(order.lines)?(order.lines as Row[]).map(x=>String(x.productName)+' × '+String(x.pickedQuantity)+'/'+String(x.quantity)).join(' · '):'No line details'}</p><p>Packages: {String(order.packagesJson||'Not recorded')}</p><p>Picker checks: {qc?'Freshness '+String(qc.freshnessPassed)+' · Damage free '+String(qc.damageFree)+' · Packing complete '+String(qc.packingComplete):'Pending'}</p><div className="packing-actions"><button className="primary-button" disabled={busy||!order.packagesJson||!passed} onClick={()=>void reviewPacking(order,true)}>Approve packing</button><button className="small-action" disabled={busy} onClick={()=>void reviewPacking(order,false)}>Flag for correction</button></div></article>})}{!rows.length&&<p className="empty-note">No orders are currently in packing or quality review.</p>}</div></>
  </>;
}