import type { FormEvent } from 'react';
import type { DeliverySelection } from '../../workspace/types';
import { EmptyState, SectionTitle } from '../../workspace/components/CustomerPagePrimitives';

function nextDeliverySlot() {
  const value = new Date(Date.now() + 15 * 60 * 1000);
  value.setMinutes(Math.ceil(value.getMinutes() / 15) * 15, 0, 0);
  return new Date(value.getTime() - value.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

function localDateTimeInput(value: Date) {
  return new Date(value.getTime() - value.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

export function CheckoutPage({ hasItems, subtotal, deliverySelection, deliveryVerifying, message, paymentMethod, onPaymentChange, onSubmit, onAddressChange, onBack, onShop, couponCode, onCouponChange, onApplyCoupon, couponDiscount, scheduledFor, onScheduleChange, deliveryCharge, handlingCharge, walletBalance, walletApplied, onWalletChange }: {
  hasItems: boolean; subtotal: number; deliverySelection: DeliverySelection | null; deliveryVerifying: boolean;
  message: string; paymentMethod: 'COD' | 'Stripe'; onPaymentChange: (method: 'COD' | 'Stripe') => void;
  onSubmit: (event: FormEvent) => void; onAddressChange: () => void; onBack: () => void; onShop: () => void;
  couponCode: string; onCouponChange: (code: string) => void; onApplyCoupon: () => void; couponDiscount: number;
  scheduledFor: string; onScheduleChange: (value: string) => void; deliveryCharge: number; handlingCharge: number;
  walletBalance: number; walletApplied: number; onWalletChange: (amount: number) => void;
}) {
  const totalBeforeWallet = Math.max(0, subtotal - couponDiscount) + deliveryCharge + handlingCharge;
  const total = Math.max(0, totalBeforeWallet - walletApplied);
  return <>
    <SectionTitle eyebrow="ALMOST THERE" title="Checkout" action="← Back to cart" onClick={onBack} />
    {hasItems ? <form className="checkout" onSubmit={onSubmit}><section>
      <h2>Where should we deliver?</h2>
      {deliverySelection ? <div className="checkout-address-card"><span className="saved-address-icon">{deliverySelection.address.label === 'Home' ? '⌂' : deliverySelection.address.label === 'Work' ? '▦' : '⌖'}</span><div><b>{deliverySelection.address.label}</b><p>{deliverySelection.address.address}</p><small>Delivery available from {deliverySelection.check.store?.name}</small></div><button type="button" onClick={onAddressChange}>Change</button></div> : <button type="button" className="choose-address-button" onClick={onAddressChange}>＋　Select a delivery address</button>}
      {deliveryVerifying && <p className="muted" role="status">Checking delivery availability…</p>}
      <label>Delivery time<select value={scheduledFor ? 'scheduled' : 'now'} onChange={event => onScheduleChange(event.target.value === 'scheduled' ? nextDeliverySlot() : '')}><option value="now">As soon as possible</option><option value="scheduled">Schedule for later</option></select></label>
      {scheduledFor && <label>Choose delivery date and time<input type="datetime-local" value={scheduledFor} step={900} min={localDateTimeInput(new Date(Date.now() + 15 * 60 * 1000))} onChange={event => onScheduleChange(event.target.value)} /><small>Delivery slots are available in 15-minute intervals.</small></label>}
      <h2>Coupon</h2><div className="coupon-entry"><input value={couponCode} onChange={event => onCouponChange(event.target.value.toUpperCase())} placeholder="Enter offer code"/><button type="button" onClick={onApplyCoupon}>Apply</button></div>{couponDiscount > 0 && <p className="free">Coupon discount −₹{couponDiscount.toFixed(2)}</p>}
      {walletBalance > 0 && <label className="radio"><input type="checkbox" checked={walletApplied > 0} onChange={event => onWalletChange(event.target.checked ? Math.min(walletBalance, totalBeforeWallet) : 0)} /> Apply wallet balance · ₹{walletBalance.toFixed(2)}{walletApplied > 0 ? ` (−₹${walletApplied.toFixed(2)})` : ''}</label>}
      <h2>Payment</h2>
      <label className="radio"><input type="radio" name="paymentMethod" checked={paymentMethod === 'COD'} onChange={() => onPaymentChange('COD')} /> Cash on delivery</label>
      <label className="radio"><input type="radio" name="paymentMethod" checked={paymentMethod === 'Stripe'} onChange={() => onPaymentChange('Stripe')} /> Pay online with Stripe</label>
      {message && <p className="form-message" role="alert">{message}</p>}
      <button className="primary-button full" disabled={!deliverySelection?.check.store || deliveryVerifying}>Place order · ₹{total.toFixed(2)}</button>
    </section><aside className="summary"><h3>Payment summary</h3><p><span>Items</span><b>₹{subtotal.toFixed(2)}</b></p>{couponDiscount > 0 && <p><span>Coupon</span><b>−₹{couponDiscount.toFixed(2)}</b></p>}<p><span>Delivery</span><b>{deliveryCharge ? `₹${deliveryCharge.toFixed(2)}` : 'FREE'}</b></p>{handlingCharge > 0 && <p><span>Handling</span><b>₹{handlingCharge.toFixed(2)}</b></p>}{walletApplied > 0 && <p><span>Wallet</span><b>−₹{walletApplied.toFixed(2)}</b></p>}{scheduledFor && <p><span>Scheduled</span><b>{new Date(scheduledFor).toLocaleString()}</b></p>}{deliverySelection?.check.store && <p><span>Fulfilled by</span><b>{deliverySelection.check.store.name}</b></p>}<hr /><p><b>Total</b><b>₹{total.toFixed(2)}</b></p></aside></form> : <EmptyState title="Your cart is empty" text="Add some fresh picks before checking out." action="Browse groceries" onClick={onShop} />}
  </>;
}
