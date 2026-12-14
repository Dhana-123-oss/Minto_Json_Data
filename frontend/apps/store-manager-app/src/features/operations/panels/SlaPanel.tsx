import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { date } from '../operationsUtils';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
import { api } from '../../../services/api';
export function SlaPanel() {
  const { data,actions } = useManagerPanelContext();
  const { rows } = data;
  const { busy,act } = actions;
  return <>
<div className="manager-order-list">{rows.map(order=><article className="manager-order-card" key={String(order.id)}><b>Order #{String(order.id).slice(-8)} · {String(order.status)}</b><p>Deadline {date(order.deliveryDeadline)} · {order.overdue?'OVERDUE':'Within SLA'} · {order.acknowledged?'Acknowledged':order.escalated?'Escalated':'Not escalated'}</p><div className="packing-actions"><button className="primary-button" disabled={busy||!order.overdue||Boolean(order.escalated)} onClick={()=>void act(()=>api(`/manager/sla/${order.id}/escalate`,{}),'SLA escalation raised and logged.')}>Escalate</button>{Boolean(order.escalated)&&!Boolean(order.acknowledged)&&<button className="small-action" disabled={busy} onClick={()=>void act(()=>api(`/manager/sla/${order.id}/acknowledge`,{}),'SLA escalation acknowledged.')}>Acknowledge</button>}</div></article>)}{!rows.length&&<p className="empty-note">No active orders have a delivery deadline.</p>}</div>
  </>;
}