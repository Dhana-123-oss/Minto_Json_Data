import type { FormEvent } from 'react';
import type { DeliverySelection } from '../../workspace/types';
import { EmptyState, SectionTitle } from '../../workspace/components/CustomerPagePrimitives';

export function CheckoutPage({ hasItems, subtotal, deliverySelection, deliveryVerifying, message, paymentMethod, onPaymentChange, onSubmit, onAddressChange, onBack, onShop }: {
  hasItems: boolean; subtotal: number; deliverySelection: DeliverySelection | null; deliveryVerifying: boolean;
  message: string; paymentMethod: 'COD' | 'Stripe'; onPaymentChange: (method: 'COD' | 'Stripe') => void;
  onSubmit: (event: FormEvent) => void; onAddressChange: () => void; onBack: () => void; onShop: () => void;
}) {
  return <>
    <SectionTitle eyebrow="ALMOST THERE" title="Checkout" action="← Back to cart" onClick={onBack} />
    {hasItems ? <form className="checkout" onSubmit={onSubmit}><section>
      <h2>Where should we deliver?</h2>
      {deliverySelection ? <div className="checkout-address-card"><span className="saved-address-icon">{deliverySelection.address.label === 'Home' ? '⌂' : deliverySelection.address.label === 'Work' ? '▦' : '⌖'}</span><div><b>{deliverySelection.address.label}</b><p>{deliverySelection.address.address}</p><small>Delivery available from {deliverySelection.check.store?.name}</small></div><button type="button" onClick={onAddressChange}>Change</button></div> : <button type="button" className="choose-address-button" onClick={onAddressChange}>＋　Select a delivery address</button>}
      {deliveryVerifying && <p className="muted" role="status">Checking delivery availability…</p>}
      <label>Delivery speed<select><option>Express · 10–20 min</option><option>Schedule for later</option></select></label>
      <h2>Payment</h2>
      <label className="radio"><input type="radio" name="paymentMethod" checked={paymentMethod === 'COD'} onChange={() => onPaymentChange('COD')} /> Cash on delivery</label>
      <label className="radio"><input type="radio" name="paymentMethod" checked={paymentMethod === 'Stripe'} onChange={() => onPaymentChange('Stripe')} /> Pay online with Stripe</label>
      {message && <p className="form-message" role="alert">{message}</p>}
      <button className="primary-button full" disabled={!deliverySelection?.check.store || deliveryVerifying}>Place order · ₹{subtotal}</button>
    </section><aside className="summary"><h3>Payment summary</h3><p><span>Items</span><b>₹{subtotal}</b></p><p><span>Delivery</span><b className="free">FREE</b></p>{deliverySelection?.check.store && <p><span>Fulfilled by</span><b>{deliverySelection.check.store.name}</b></p>}<hr /><p><b>Total</b><b>₹{subtotal}</b></p></aside></form> : <EmptyState title="Your cart is empty" text="Add some fresh picks before checking out." action="Browse groceries" onClick={onShop} />}
  </>;
}
