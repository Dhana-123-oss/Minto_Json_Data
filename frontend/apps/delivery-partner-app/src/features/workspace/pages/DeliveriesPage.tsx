import type { RiderOrder } from '../../../types';
import type { RiderWorkspaceData } from '../types';
import { useState } from 'react';
import { DeliveryMap } from '../../location-tracking/components/DeliveryMap';
import { IncomingOrderDialog } from '../../order-assignment/components/IncomingOrderDialog';

type Props = RiderWorkspaceData & {
  pickupCode: string;
  deliveryOtp: string;
  setPickupCode: (value: string) => void;
  setDeliveryOtp: (value: string) => void;
  onScan: (mode: 'allocation' | 'pickup') => void;
  onAcceptAssignment: (order: RiderOrder) => void;
  onStartDelivery: (order: RiderOrder) => void;
  onReject: (order: RiderOrder) => void;
  onConfirmPickup: () => void;
  onConfirmStoreArrival: () => void;
  onFinishDelivery: () => void;
  onShareLocation: () => void;
  onFailDelivery: (reason: string) => void;
  onStartReturn: () => void;
  onConfirmReturn: () => void;
  sharingLocation: boolean;
  onManageAvailability: () => void;
};

export function DeliveriesPage(props: Props) {
  const { orders, selected, selectedId, setSelectedId, online, loading, busy, pickupCode, deliveryOtp,
    setPickupCode, setDeliveryOtp, onScan, onAcceptAssignment, onStartDelivery, onReject, onConfirmPickup, onConfirmStoreArrival, onFinishDelivery,
    onShareLocation, sharingLocation, onManageAvailability, onFailDelivery, onStartReturn, onConfirmReturn } = props;

  return (
    <div className="delivery-columns">
      <section className="panel">
        <div className="panel-heading"><div><small className="eyebrow">YOUR NEXT RUN</small><h2>Delivery queue</h2></div><span className="pill">{orders.length} active</span></div>
        {online && !orders.some(order => ['Assigned', 'Accepted', 'ArrivedAtStore', 'OutForDelivery'].includes(order.status)) && <button className="button-secondary scan-store" onClick={() => onScan('allocation')}>⌗ Check in at store / receive order</button>}
        {loading && !orders.length ? <p className="muted">Loading delivery queue…</p> : !orders.length ? (
          <div className="empty"><span>☀</span><h3>You’re all caught up</h3><p>At your assigned store, scan its live QR to check in. If a ready order is available, it will be assigned to you.</p>{!online && <button className="button-secondary" onClick={onManageAvailability}>Manage availability</button>}</div>
        ) : (
          <div className="order-list">{orders.map(order => <OrderRow key={order.id} order={order} selected={order.id === selectedId} onClick={() => setSelectedId(order.id)} />)}</div>
        )}
      </section>
      <section className="panel detail-panel">
        {!selected ? <div className="empty"><span>🧭</span><h3>Your next stop starts here</h3><p>Select an order to see its pickup and delivery steps.</p></div> : (
          <OrderDetails order={selected} busy={busy} pickupCode={pickupCode} deliveryOtp={deliveryOtp}
            setPickupCode={setPickupCode} setDeliveryOtp={setDeliveryOtp} onScan={() => onScan('pickup')}
            onAcceptAssignment={() => onAcceptAssignment(selected)} onStartDelivery={() => onStartDelivery(selected)} onReject={() => onReject(selected)} onConfirmPickup={onConfirmPickup}
            onConfirmStoreArrival={onConfirmStoreArrival} onFinishDelivery={onFinishDelivery} onShareLocation={onShareLocation} sharingLocation={sharingLocation} onFailDelivery={onFailDelivery} onStartReturn={onStartReturn} onConfirmReturn={onConfirmReturn} />
        )}
      </section>
    </div>
  );
}

function OrderRow({ order, selected, onClick }: { order: RiderOrder; selected: boolean; onClick: () => void }) {
  return (
    <button className={`order-row ${selected ? 'selected' : ''}`} onClick={onClick}>
      <span className="order-icon">{order.status === 'OutForDelivery' ? '🚲' : '📦'}</span>
      <span className="order-meta"><b>#{order.id.slice(-8).toUpperCase()}</b><small>{order.lines.length} items · ₹{order.total.toFixed(0)}</small><small>{order.address}</small></span>
      <span className="status">{formatStatus(order.status)}</span>
    </button>
  );
}

function OrderDetails({ order, busy, pickupCode, deliveryOtp, setPickupCode, setDeliveryOtp, onScan, onAcceptAssignment, onStartDelivery, onReject,
  onConfirmPickup, onConfirmStoreArrival, onFinishDelivery, onShareLocation, sharingLocation, onFailDelivery, onStartReturn, onConfirmReturn }: {
  order: RiderOrder; busy: boolean; pickupCode: string; deliveryOtp: string;
  setPickupCode: (value: string) => void; setDeliveryOtp: (value: string) => void;
  onScan: () => void; onAcceptAssignment: () => void; onStartDelivery: () => void; onReject: () => void; onConfirmPickup: () => void; onConfirmStoreArrival: () => void;
  onFinishDelivery: () => void; onShareLocation: () => void; sharingLocation: boolean;
  onFailDelivery: (reason: string) => void; onStartReturn: () => void; onConfirmReturn: () => void;
}) {
  const [failedReason, setFailedReason] = useState('Customer unavailable');
  return <>
    <div className="panel-heading"><div><small className="eyebrow">DELIVERY DETAILS</small><h2>Order #{order.id.slice(-8).toUpperCase()}</h2></div><span className="pill">{formatStatus(order.status)}</span></div>
    <div className="destination"><small>DELIVER TO</small><b>⌖ {order.address}</b><span>{order.lines.length} items · {order.paymentMethod} · ₹{order.total.toFixed(0)}</span></div>
    {['Assigned', 'Accepted', 'ArrivedAtStore'].includes(order.status) && <DeliveryMap address={order.pickupAddress || 'Assigned pickup store'} latitude={order.pickupLatitude} longitude={order.pickupLongitude} title="Pickup navigation" />}
    {order.status === 'ReadyForPickup' && <IncomingOrderDialog order={order} busy={busy} onAccept={onAcceptAssignment} onReject={onReject} />}
    {order.status === 'Assigned' && <div className="next-step"><span>01</span><div><b>Confirm this delivery</b><p>Review the order and accept it to begin your pickup.</p></div><button className="button-primary" disabled={busy} onClick={onStartDelivery}>Accept delivery</button><button className="button-secondary" disabled={busy} onClick={onReject}>Pass on</button></div>}
    {order.status === 'Accepted' && <div className="next-step"><span>02</span><div><b>Confirm arrival at the pickup store</b><p>When you reach the store, confirm your location. Arrival is checked within 500 metres of the store.</p></div><button className="button-primary" disabled={busy} onClick={onConfirmStoreArrival}>Confirm store arrival</button></div>}
    {order.status === 'ArrivedAtStore' && <div className="next-step"><span>03</span><div><b>Verify the package at pickup</b><p>Your store arrival is recorded. The picker can now hand over your assigned order. Scan its QR or enter the six-digit pickup code.</p></div><button className="button-primary" disabled={busy} onClick={onScan}>Scan order pickup QR →</button><label className="pickup-code-entry">Six-digit pickup code<input type="text" inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength={6} value={pickupCode} onChange={event => setPickupCode(event.target.value.replace(/\D/g, '').slice(0, 6))} placeholder="Enter code from store" /></label><button className="button-secondary" disabled={busy || pickupCode.length !== 6} onClick={onConfirmPickup}>Confirm pickup code</button></div>}
    {order.status === 'OutForDelivery' && <div className="next-step"><span>04</span><div><b>Complete the doorstep handoff</b><p>Ask the customer for their delivery OTP to verify the handoff.</p></div><DeliveryMap address={order.address} onShare={onShareLocation} busy={sharingLocation} />{sharingLocation && <p className="hint" role="status">Live location sharing is on for this delivery.</p>}<label>Customer delivery OTP<input inputMode="numeric" autoComplete="one-time-code" value={deliveryOtp} onChange={event => setDeliveryOtp(event.target.value)} placeholder="Enter customer code" /></label><button className="button-primary" disabled={busy || !deliveryOtp.trim()} onClick={onFinishDelivery}>Verify OTP and finish delivery ✓</button><hr/><label>Unable to deliver? Select a reason<select value={failedReason} onChange={event => setFailedReason(event.target.value)}><option>Customer unavailable</option><option>Customer refused the order</option><option>Address inaccessible or incorrect</option><option>Unsafe delivery location</option><option>Vehicle or package issue</option><option>Other</option></select></label><button className="button-secondary" disabled={busy} onClick={() => onFailDelivery(failedReason)}>Report failed delivery and return package</button></div>}
    {order.status === 'FailedDelivery' && <div className="next-step"><span>!</span><div><b>Delivery attempt recorded</b><p>Follow the return instructions and bring the package back to {order.pickupAddress || 'the pickup store'}.</p></div><button className="button-primary" disabled={busy} onClick={onStartReturn}>Start return to store</button></div>}
    {order.status === 'ReturningToStore' && <div className="next-step"><span>↩</span><div><b>Return package to the pickup store</b><p>Navigation opens the store. Confirm the package return when you are within 500 metres.</p></div><DeliveryMap address={order.pickupAddress || 'Assigned pickup store'} latitude={order.pickupLatitude} longitude={order.pickupLongitude} title="Return-to-store navigation"/><button className="button-primary" disabled={busy} onClick={onConfirmReturn}>Confirm package returned to store</button></div>}
    {order.status !== 'ReadyForPickup' && <div className="items-list"><b>PACKAGE CONTENTS</b>{order.lines.map(item => <div key={item.productId}><span>{item.productName}</span><b>× {item.quantity}</b></div>)}</div>}
  </>;
}

function formatStatus(status: string) { return status.replace(/([a-z])([A-Z])/g, '$1 $2'); }
