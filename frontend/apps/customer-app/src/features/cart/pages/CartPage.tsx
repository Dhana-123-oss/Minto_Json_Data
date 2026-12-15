import type { CartLine } from '../store/cart.store';
import { EmptyState, SectionTitle } from '../../workspace/components/CustomerPagePrimitives';

export function CartPage({ cart, subtotal, onUpdate, onCheckout, onShop }: {
  cart: CartLine[]; subtotal: number; onUpdate: (id: string, quantity: number) => void;
  onCheckout: () => void; onShop: () => void;
}) {
  return <>
    <SectionTitle eyebrow="YOUR BASKET" title="Your cart" action="← Keep shopping" onClick={onShop} />
    {cart.length ? <div className="cart-layout"><div className="cart-lines">{cart.map(line => <article className="cart-line" key={line.product.id}><img src={line.product.image} alt={line.product.name} /><span><b>{line.product.name}</b><small>{line.product.unit}</small></span><div className="quantity"><button aria-label={`Remove one ${line.product.name}`} onClick={() => onUpdate(line.product.id, line.quantity - 1)}>−</button><b>{line.quantity}</b><button aria-label={`Add one ${line.product.name}`} onClick={() => onUpdate(line.product.id, line.quantity + 1)}>＋</button></div><strong>₹{line.product.price * line.quantity}</strong></article>)}</div><aside className="summary"><h3>Order summary</h3><p><span>Item total</span><b>₹{subtotal}</b></p><p><span>Delivery</span><b className="free">FREE</b></p><hr /><p><b>Total to pay</b><b>₹{subtotal}</b></p><button className="primary-button full" onClick={onCheckout}>Continue to checkout →</button><small>🔒 Secure checkout</small></aside></div> : <EmptyState title="Your basket is taking a breather" text="Add a few fresh favourites to get started." action="Browse groceries" onClick={onShop} />}
  </>;
}
