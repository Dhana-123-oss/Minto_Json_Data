import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
import { api } from '../../../services/api';
export function PartnersPanel() {
  const { storeId,stores,data,actions } = useManagerPanelContext();
  const { rows,riders } = data;
  const { busy,act,assignRiderStore } = actions;
  return <>
<><Table rows={riders} columns={ [['name','Partner'],['phone','Phone'],['vehicle','Vehicle'],['kycStatus','KYC'],['isOnline','Online']]}/><h3 className="subsection-title">Branch partner roster</h3><div className="availability-actions">{riders.map(rider=><div className="simple-row" key={`branch-${String(rider.id)}`}><b>{String(rider.name)} · {rider.isOnline?'Online':'Offline'}</b><select aria-label="Partner branch" value={String(rider.storeId||'')} onChange={e=>void assignRiderStore(rider,e.target.value)}><option value="">Unassigned</option>{stores.map(store=><option key={store.id} value={store.id}>{store.name}</option>)}</select></div>)}</div><h3 className="subsection-title">Assign a delivery partner to an order</h3><div className="availability-actions">{rows.filter(o=>['ReadyForPickup','Assigned','Accepted'].includes(String(o.status))).map(o=><div className="simple-row" key={String(o.id)}><b>Order {String(o.id).slice(-8)} · {String(o.status)}</b><select aria-label="Delivery partner" defaultValue={String(o.riderId||'')} onChange={e=>{const riderId=e.target.value;if(riderId)void act(()=>api(`/features/orders/${o.id}/assignment`,{riderId}),'Delivery partner assigned.')}}><option value="">{o.riderId?'Change partner':'Choose partner'}</option>{riders.filter(r=>r.isOnline&&String(r.kycStatus).toLowerCase()==='approved'&&(!r.storeId||r.storeId===storeId)).map(r=><option key={String(r.id)} value={String(r.id)}>{String(r.name)} · Online</option>)}</select></div>)}</div></>
  </>;
}