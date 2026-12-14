import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
export function ReceivingPanel() {
  const { storeId,purchaseOrders,products,data,actions } = useManagerPanelContext();
  const { rows } = data;
  const { busy, purchase, setPurchase, receive, receiptQuantities, setReceiptQuantities } = actions;
  return <>
<><form className="form-row" onSubmit={receive}><select required value={purchase} onChange={e=>{setPurchase(e.target.value);setReceiptQuantities({})}}><option value="">Select purchase order for this store</option>{purchaseOrders.filter(x=>x.storeId===storeId&&x.status!=='Received').map(x=><option value={x.id} key={x.id}>PO {x.id.slice(-8)} · {x.status}</option>)}</select><button className="primary-button" disabled={busy||!storeId}>Post selected receipt quantities</button></form><Table rows={purchaseOrders.filter(x=>x.storeId===storeId) as unknown as Row[]} columns={ [['id','Purchase order'],['supplierId','Supplier'],['storeId','Store'],['status','Status'],['createdAt','Created']]}/>{purchaseOrders.filter(x=>x.id===purchase).flatMap(po=>po.lines.map(line=>{const remaining=line.quantity-(line.receivedQuantity||0);return <div className="simple-row" key={line.productId}><b>{products.find(p=>p.id===line.productId)?.name||line.productId}</b><span>{line.receivedQuantity||0} / {line.quantity} received · receive now <input type="number" min="0" max={remaining} value={receiptQuantities[line.productId]??remaining} onChange={e=>setReceiptQuantities(cur=>({...cur,[line.productId]:Number(e.target.value)}))}/></span></div>}))}</>
  </>;
}