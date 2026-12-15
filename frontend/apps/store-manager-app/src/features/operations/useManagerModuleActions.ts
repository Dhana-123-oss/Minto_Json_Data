import { useState, type FormEvent } from 'react';
import { api } from '../../services/api';
import type { Product, PurchaseOrder, Shift, Store } from '../../types';
import type { ModuleRow as Row } from './useManagerModuleData';
import type { useManagerModuleData } from './useManagerModuleData';

type ModuleData = ReturnType<typeof useManagerModuleData>;
type ModuleActionsOptions = {
  data: ModuleData;
  storeId: string;
  stores: Store[];
  products: Product[];
  purchaseOrders: PurchaseOrder[];
  shifts: Shift[];
  onRefresh: () => void;
  ask: (title: string, initial?: string) => Promise<string | null>;
};

export function useManagerModuleActions({ data, storeId, stores, products, purchaseOrders, shifts, onRefresh, ask }: ModuleActionsOptions) {
  const { rows, setRows, setError, load, loadExtra, batchEdits, setBatchEdits, price, setPrice, capacity, setCapacity } = data;
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState('');
  const [purchase, setPurchase] = useState('');
  const [product, setProduct] = useState('');
  const [quantity, setQuantity] = useState(1);
  const [reason, setReason] = useState('');
  const [staffId, setStaffId] = useState('');
  const [staffName, setStaffName] = useState('');
  const [staffEmail, setStaffEmail] = useState('');
  const [staffPhone, setStaffPhone] = useState('');
  const [staffPassword, setStaffPassword] = useState('');
  const [role, setRole] = useState('Picker');
  const [start, setStart] = useState('');
  const [end, setEnd] = useState('');
  const [batchQuantity, setBatchQuantity] = useState(1);
  const [reorderAt, setReorderAt] = useState(5);
  const [expiryDate, setExpiryDate] = useState('');
  const [priceReason, setPriceReason] = useState<Record<string, string>>({});
  const [orderDeadline, setOrderDeadline] = useState<Record<string, string>>({});
  const [reviewNote, setReviewNote] = useState('');
  const [receiptQuantities, setReceiptQuantities] = useState<Record<string, number>>({});

 async function updateShift(shift:Shift){const startsAt=await ask('Shift start (ISO date/time)',shift.startsAt);if(!startsAt)return;const endsAt=await ask('Shift end (ISO date/time)',shift.endsAt);if(!endsAt)return;await act(()=>api(`/manager/shifts/${shift.id}`,{role:shift.role,startsAt,endsAt},'PUT'),'Scheduled shift updated.')}
 async function attendance(shift:Shift){const status=shift.status==='CheckedIn'?'CheckedOut':'CheckedIn';await act(()=>api(`/features/shifts/${shift.id}/attendance`,{status}),'Attendance recorded.')}
 async function act(fn:()=>Promise<unknown>,msg:string){setBusy(true);setError('');setNote('');try{await fn();setNote(msg);await load();await loadExtra();onRefresh()}catch(e){setError(e instanceof Error?e.message:'Action failed.')}finally{setBusy(false)}}
 async function assignPicker(order:Row,pickerId:string){await act(()=>api('/manager/orders/'+order.id+'/assignment',{storeId,pickerId:pickerId||null,isPriority:Boolean(order.isPriority),deliveryDeadline:orderDeadline[String(order.id)]?new Date(orderDeadline[String(order.id)]).toISOString():null}),'Order assignment saved.')}
 async function createBatch(e:FormEvent){e.preventDefault();if(!product||!storeId)return;await act(()=>api('/manager/batches',{productId:product,storeId,quantity:batchQuantity,reorderAt,expiryDate:expiryDate||null}),'Inventory batch recorded.')}
 async function savePrice(e:FormEvent,productId:string){e.preventDefault();if(!storeId||!priceReason[productId]?.trim())return;await act(()=>api('/manager/prices/'+productId,{storeId,price:Number(price[productId]),reason:priceReason[productId].trim()},'PUT'),'Store price saved with authorization reason.')}
 async function saveCapacity(e:FormEvent){e.preventDefault();await act(()=>api('/manager/capacity',{storeId,capacity},'PUT'),'Store order capacity updated.')}
 async function reviewPacking(order:Row,passed:boolean){await act(()=>api('/manager/orders/'+order.id+'/packing-review',{passed,note:reviewNote.trim()|| (passed?'Supervisor approved packing':'Supervisor flagged packing for correction')}),'Packing supervision decision recorded.')}
 async function receive(e:FormEvent){e.preventDefault();if(!purchase||!storeId)return;const po=purchaseOrders.find(x=>x.id===purchase);if(!po)return;await act(()=>api('/manager/receipts',{purchaseOrderId:purchase,storeId,lines:po.lines.map(line=>({productId:line.productId,quantity:receiptQuantities[line.productId]??line.quantity-(line.receivedQuantity||0)})).filter(line=>line.quantity>0)}),'Received quantities posted to branch stock.')}
 async function damaged(e:FormEvent){e.preventDefault();if(!product)return;await act(()=>api('/manager/damaged-stock',{productId:product,storeId,quantity,note:reason}),'Damaged units removed from available stock.')}
 async function createShift(e:FormEvent){e.preventDefault();if(!staffId||!start||!end)return;await act(()=>api('/features/shifts',{staffId,role,storeId,startsAt:new Date(start).toISOString(),endsAt:new Date(end).toISOString()}),'Shift scheduled.')}
 async function assignStaff(e:FormEvent){e.preventDefault();if(!staffName.trim()||!staffEmail.trim()||staffPassword.length<12||!storeId)return;await act(()=>api('/manager/staff/accounts',{name:staffName.trim(),email:staffEmail.trim(),phone:staffPhone.trim(),password:staffPassword,role,storeId}),'Employee login and store assignment created.');setStaffName('');setStaffEmail('');setStaffPhone('');setStaffPassword('')}
 async function editStaff(member:Row){const name=await ask('Employee name',String(member.name||''));if(!name?.trim())return;const email=await ask('Work email',String(member.email||''));if(!email?.trim())return;const nextRole=await ask('Role: Picker, Store Staff, or Supervisor',String(member.role||'Picker'));if(!nextRole)return;const phone=await ask('Mobile number for OTP sign-in',String(member.phone||''));if(phone===null)return;const password=await ask('New password (leave blank to keep current password)')||'';await act(()=>api(`/manager/staff/accounts/${member.id}`,{name,email,phone,role:nextRole,password,active:member.accountActive??member.active},'PUT'),'Employee account updated.')}
 async function setStaffActive(member:Row,active:boolean){await act(()=>api(`/manager/staff/accounts/${member.id}`,{name:member.name,email:member.email,phone:member.phone,role:member.role,password:'',active},'PUT'),active?'Employee account reactivated.':'Employee account deactivated.')}
 async function cancelOrder(order:Row){const reason=await ask('Enter the cancellation reason');if(!reason?.trim())return;await act(()=>api(`/manager/orders/${order.id}/cancel`,{storeId,reason:reason.trim()}),'Order cancelled with reason and inventory restored.')}
 async function assignRiderStore(rider:Row,nextStoreId:string){await act(()=>api(`/manager/riders/${rider.id}/store`,{storeId:nextStoreId||null},'PUT'),'Delivery partner store assignment updated.')}

  return {
    busy, note, purchase, setPurchase, product, setProduct, quantity, setQuantity, reason, setReason,
    staffId, setStaffId, staffName, setStaffName, staffEmail, setStaffEmail, staffPhone, setStaffPhone, staffPassword, setStaffPassword,
    role, setRole, start, setStart, end, setEnd, batchQuantity, setBatchQuantity, reorderAt, setReorderAt,
    expiryDate, setExpiryDate, priceReason, setPriceReason, orderDeadline, setOrderDeadline, reviewNote, setReviewNote,
    receiptQuantities, setReceiptQuantities, act, updateShift, attendance, assignPicker, createBatch, savePrice,
    saveCapacity, reviewPacking, receive, damaged, createShift, assignStaff, editStaff, setStaffActive, cancelOrder, assignRiderStore,
  };
}
