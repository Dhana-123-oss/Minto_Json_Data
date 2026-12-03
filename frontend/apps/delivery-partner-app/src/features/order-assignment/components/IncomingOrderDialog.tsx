import type { RiderOrder } from '../../../types';
import { AssignmentTimer } from './AssignmentTimer';
import { AcceptOrderButton } from './AcceptOrderButton';
import { RejectOrderButton } from './RejectOrderButton';
export function IncomingOrderDialog({ order, busy, onAccept, onReject }: { order: RiderOrder; busy?: boolean; onAccept: () => void; onReject: () => void }) { return <section className="incoming-order"><div className="dialog-icon">📦</div><small className="eyebrow">NEW DELIVERY ASSIGNMENT</small><h2>Ready for a quick run?</h2><p>{order.lines.length} items · ₹{order.total.toFixed(0)} order value</p><div className="address-box"><b>Pickup & delivery details</b><span>{order.address}</span></div><AssignmentTimer/><div className="dialog-actions"><RejectOrderButton disabled={busy} onClick={onReject}/><AcceptOrderButton disabled={busy} onClick={onAccept}/></div></section>; }
