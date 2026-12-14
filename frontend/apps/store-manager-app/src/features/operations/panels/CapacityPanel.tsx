import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
export function CapacityPanel() {
  const { storeId, data, actions } = useManagerPanelContext();
  const { rows,capacity,setCapacity } = data;
  const { busy,saveCapacity } = actions;
  return <>
<><form className="form-row capacity-form" onSubmit={saveCapacity}><label>Maximum active orders<input type="number" min="1" max="10000" required value={capacity} onChange={e=>setCapacity(Number(e.target.value))}/></label><button className="primary-button" disabled={busy||!storeId}>Save capacity</button></form>{rows[0]&&<div className="capacity-summary"><b>{String(rows[0].activeOrders)} active orders</b><span>{String(rows[0].availableSlots)} available slots</span><strong>{rows[0].atCapacity?'At capacity':'Accepting orders'}</strong></div>}</>
  </>;
}