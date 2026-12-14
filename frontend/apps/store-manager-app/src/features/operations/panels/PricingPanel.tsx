import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
import { api } from '../../../services/api';
export function PricingPanel() {
  const { storeId,products,data,actions } = useManagerPanelContext();
  const { rows,price,setPrice } = data;
  const { busy,priceReason,setPriceReason,savePrice,act } = actions;
  return <>
<div className="pricing-list">{products.map(p=>{const override=rows.find(x=>String(x.productId)===p.id);return <form className="pricing-row" key={p.id} onSubmit={e=>void savePrice(e,p.id)}><div><b>{p.name}</b><small>Base price ₹{p.price} · Current store price ₹{String(override?.price??p.price)}</small></div><label>Authorized price<input type="number" min="0" step="0.01" required value={price[p.id]??String(override?.price??p.price)} onChange={e=>setPrice(cur=>({...cur,[p.id]:e.target.value}))}/></label><label>Reason<input required placeholder="Promotion, local cost update…" value={priceReason[p.id]??String(override?.reason??'')} onChange={e=>setPriceReason(cur=>({...cur,[p.id]:e.target.value}))}/></label><button className="primary-button" disabled={busy}>Save authorized price</button>{Boolean(override)&&<button type="button" className="small-action" disabled={busy} onClick={()=>void act(()=>api('/manager/prices/'+p.id+'?storeId='+encodeURIComponent(storeId),undefined,'DELETE'),'Store price override removed.')}>Reset to base</button>}</form>})}</div>
  </>;
}