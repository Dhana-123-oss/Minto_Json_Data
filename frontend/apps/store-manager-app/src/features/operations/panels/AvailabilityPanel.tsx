import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
import { api } from '../../../services/api';
export function AvailabilityPanel() {
  const { storeId, products, actions } = useManagerPanelContext();
  const { busy,act } = actions;
  return <>
<Table rows={products.map(p=>({...p,action:''}))} columns={ [['name','Product'],['category','Category'],['available','Stock'],['isActive','Currently available']]}/>
<div className="availability-actions">{products.map(p=><div className="simple-row" key={p.id}><b>{p.name}</b><button className="small-action" disabled={busy} onClick={()=>void act(()=>api(`/manager/products/${p.id}/availability`,{storeId,available:!p.isActive},'PUT'),`${p.name} availability updated.`)}>{p.isActive?'Mark unavailable':'Make available'}</button></div>)}</div>
  </>;
}