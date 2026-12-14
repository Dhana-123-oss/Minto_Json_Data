import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
import { api } from '../../../services/api';
export function DamagedProductsPanel() {
  const { storeId,products,data,actions } = useManagerPanelContext();
  const { movements } = data;
  const { busy,product,setProduct,quantity,setQuantity,reason,setReason,damaged } = actions;
  return <>
<><form className="form-row" onSubmit={damaged}><select required value={product} onChange={e=>setProduct(e.target.value)}><option value="">Product</option>{products.map(p=><option value={p.id} key={p.id}>{p.name} ({p.available} available)</option>)}</select><input type="number" min="1" value={quantity} onChange={e=>setQuantity(Number(e.target.value))}/><input required placeholder="Damage reason" value={reason} onChange={e=>setReason(e.target.value)}/><button className="primary-button" disabled={busy}>Record damaged stock</button></form><h3 className="subsection-title">Damage and stock movement history</h3><Table rows={movements.filter(x=>String(x.type).toLowerCase().includes('damage'))} columns={ [['productId','Product'],['quantityDelta','Change'],['reason','Reason'],['actorId','Recorded by'],['createdAt','Recorded at']]}/></>
  </>;
}