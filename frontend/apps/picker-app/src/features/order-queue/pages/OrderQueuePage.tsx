import type { PickerOrder } from '../../../types';
import { AssignedOrderCard } from '../components/AssignedOrderCard';
export function OrderQueuePage({ orders, selectedId, onSelect }: { orders:PickerOrder[]; selectedId:string; onSelect:(id:string)=>void }) { return <div className="order-list">{orders.map(order=><AssignedOrderCard key={order.id} order={order} active={selectedId===order.id} onClick={()=>onSelect(order.id)}/>)}</div>; }
