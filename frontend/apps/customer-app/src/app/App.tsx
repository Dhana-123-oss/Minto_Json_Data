import { useCallback, useEffect, useMemo, useState, type FormEvent, type ReactNode } from 'react';
import { useCustomerCart, type Product } from '../features/cart/store/cart.store';
import { CustomerAccount } from '../features/authentication/CustomerAccount';
import { AddressPicker, type DeliveryCheck, type SavedAddress } from '../features/addresses/AddressPicker';
import productVisuals from '../features/products/data/products.json';

type Page = 'home' | 'shop' | 'cart' | 'checkout' | 'account' | 'orders';
type CustomerSession = { accessToken: string; userId: string; name: string; email: string; role: string };
const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5080/api/v1';
type DeliverySelection = { address: SavedAddress; check: DeliveryCheck };

export default function App() {
  const { cart, count, subtotal, add, update, reconcile, clear } = useCustomerCart();
  const [page, setPage] = useState<Page>('home');
  const [returnPage, setReturnPage] = useState<Page | null>(null);
  const [category, setCategory] = useState('All');
  const [query, setQuery] = useState('');
  const [deliverySelection, setDeliverySelection] = useState<DeliverySelection | null>(() => { try { return JSON.parse(localStorage.getItem('minto_delivery_selection') || 'null'); } catch { return null; } });
  const [deliveryVerifying, setDeliveryVerifying] = useState(false);
  const [addressPickerOpen, setAddressPickerOpen] = useState(false);
  const [message, setMessage] = useState('');
  const [orderId, setOrderId] = useState('');
  const [deliveryOtp, setDeliveryOtp] = useState('');
  const [requiresOpenBoxDelivery, setRequiresOpenBoxDelivery] = useState(false);
  const [cartNotice, setCartNotice] = useState('');
  const [session, setSession] = useState<CustomerSession | null>(() => {
    try { return JSON.parse(localStorage.getItem('minto_session') || 'null'); }
    catch { return null; }
  });
  const [products, setProducts] = useState<Product[]>([]);
  const [catalogError, setCatalogError] = useState('');
  const verifyDeliveryAddress = useCallback(async (address: string): Promise<DeliveryCheck> => {
    const response = await fetch(`${API_BASE}/features/serviceability/address?address=${encodeURIComponent(address)}`);
    const result = await response.json().catch(() => ({}));
    if (!response.ok) throw new Error(result.error || result.detail || result.title || 'Could not verify this delivery address.');
    if (!result.serviceable || !result.store) throw new Error('This address is not serviceable by an open Minto store. Choose another address.');
    return result as DeliveryCheck;
  }, []);

  useEffect(() => {
    if (!deliverySelection) return;
    let cancelled = false;
    setDeliveryVerifying(true);
    void verifyDeliveryAddress(deliverySelection.address.address)
      .then(check => {
        if (cancelled) return;
        const refreshed = { address: deliverySelection.address, check };
        setDeliverySelection(refreshed);
        localStorage.setItem('minto_delivery_selection', JSON.stringify(refreshed));
      })
      .catch(cause => {
        if (cancelled) return;
        setDeliverySelection(null);
        localStorage.removeItem('minto_delivery_selection');
        setMessage(cause instanceof Error ? cause.message : 'Choose a serviceable delivery address again.');
      })
      .finally(() => { if (!cancelled) setDeliveryVerifying(false); });
    return () => { cancelled = true; };
  }, [verifyDeliveryAddress]);

  useEffect(() => {
    let active = true;
    fetch(`${API_BASE}/commerce/products`)
      .then(async response => {
        if (!response.ok) throw new Error('Could not load the live product catalogue. Check that the Minto API is running.');
        return response.json();
      })
      .then((items: { id: string; name: string; category: string; price: number; unit?: string; availableQuantity: number }[]) => {
        if (!active) return;
        const catalog = items.map(item => {
          const visual = productVisuals.find(candidate => item.name.toLowerCase().includes(candidate.name.toLowerCase()) || candidate.name.toLowerCase().includes(item.name.toLowerCase()));
          return {
            id: item.id, name: item.name, category: item.category, price: item.price,
            unit: item.unit && item.unit !== '1 pack' ? item.unit : visual?.unit ?? '1 pack', image: visual?.image ?? (item.category.toLowerCase().includes('electronic') ? 'https://images.unsplash.com/photo-1505740420928-5e560c06d30e?auto=format&fit=crop&w=700&q=85' : 'https://images.unsplash.com/photo-1542838132-92c53300491e?auto=format&fit=crop&w=700&q=85'),
            badge: item.availableQuantity > 0 ? (visual?.badge ?? 'Fresh today') : 'Out of stock',
            availableQuantity: item.availableQuantity,
          };
        });
        reconcile(catalog);
        setProducts(catalog);
        setCatalogError('');
      })
      .catch(cause => { if (active) setCatalogError(cause instanceof Error ? cause.message : 'Could not load products.'); });
    return () => { active = false; };
  }, [reconcile]);
  const categories = ['All', ...new Set(products.map((product) => product.category))];
  const visibleProducts = useMemo(() => products.filter((product) =>
    (category === 'All' || product.category === category) &&
    product.name.toLowerCase().includes(query.toLowerCase())), [category, query]);

  async function placeOrder(event: FormEvent) {
    event.preventDefault();
    if (!products.length) { setMessage('The live product catalogue is not ready. Refresh and try again.'); return; }
    const normalizeName = (value: string) => value.toLocaleLowerCase().replace(/[^a-z0-9]/g, '');
    const orderCart = cart.map(line => ({ ...line, product: products.find(product => product.id === line.product.id) ?? products.find(product => normalizeName(product.name) === normalizeName(line.product.name)) ?? line.product }));
    if (orderCart.some(line => !products.some(product => product.id === line.product.id))) { setMessage('A basket item is no longer in the live catalogue. Remove it and add the current item again.'); return; }
    reconcile(products);
    const unavailable = orderCart.find(line => line.product.availableQuantity < line.quantity);
    if (unavailable) { setMessage(`${unavailable.product.name} no longer has enough stock. Update your basket and try again.`); return; }
    if (!session?.accessToken) { setMessage('Sign in to place your order. Your basket is saved.'); setReturnPage('checkout'); setPage('account'); return; }
    if (!deliverySelection?.check.store) { setMessage('Select a saved delivery address that MINTO serves.'); setAddressPickerOpen(true); return; }
    setDeliveryVerifying(true);
    let currentDelivery: DeliverySelection;
    try {
      const check = await verifyDeliveryAddress(deliverySelection.address.address);
      currentDelivery = { address: deliverySelection.address, check };
      setDeliverySelection(currentDelivery);
      localStorage.setItem('minto_delivery_selection', JSON.stringify(currentDelivery));
    } catch (cause) {
      setDeliverySelection(null);
      localStorage.removeItem('minto_delivery_selection');
      setAddressPickerOpen(true);
      setMessage(cause instanceof Error ? cause.message : 'Choose a serviceable delivery address again.');
      setDeliveryVerifying(false);
      return;
    }
    try {
      const response = await fetch(`${API_BASE}/commerce/orders`, {
        method: 'POST', headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${session.accessToken}` },
        body: JSON.stringify({ address: currentDelivery.address.address, storeId: currentDelivery.check.store!.id, latitude: currentDelivery.check.latitude, longitude: currentDelivery.check.longitude, paymentMethod: 'COD', lines: orderCart.map((line) => ({ productId: line.product.id, quantity: line.quantity })) }),
      });
      if (response.status === 401) {
        localStorage.removeItem('minto_session');
        setSession(null);
        setReturnPage('checkout');
        setMessage('Your sign-in expired. Sign in again to place your order; your basket is saved.');
        setPage('account');
        return;
      }
      if (!response.ok) {
        const result = await response.json().catch(() => ({}));
        throw new Error(result.error || result.detail || result.title || `Order request failed (${response.status}). Please refresh and try again.`);
      }
      const order = await response.json(); clear(); setOrderId(order.id); setDeliveryOtp(order.deliveryOtp || ''); setRequiresOpenBoxDelivery(!!order.requiresOpenBoxDelivery); setMessage(''); setPage('orders');
    } catch (error) { setMessage(error instanceof Error ? error.message : 'Please try again.'); }
    finally { setDeliveryVerifying(false); }
  }

  function selectDeliveryAddress(address: SavedAddress, check: DeliveryCheck) {
    const selection = { address, check }; setDeliverySelection(selection); localStorage.setItem('minto_delivery_selection', JSON.stringify(selection)); setMessage(''); setDeliveryVerifying(false);
  }

  function addProduct(product: Product) {
    const quantity = cart.find(line => line.product.id === product.id)?.quantity ?? 0;
    if (quantity >= product.availableQuantity) {
      setCartNotice(`Only ${product.availableQuantity} ${product.unit} available.`);
      return;
    }
    add(product);
    setCartNotice(`${product.name} added to your basket.`);
    window.setTimeout(() => setCartNotice(''), 2400);
  }

  function ProductCard({ product }: { product: Product }) {
    const quantity = cart.find(line => line.product.id === product.id)?.quantity ?? 0;
    return <article className="product-card"><div className="product-photo"><img src={product.image} alt={product.name}/><span>{product.badge}</span></div><small>{product.category} · {product.unit}</small><h3>{product.name}</h3><div className="product-buy"><b>₹{product.price}</b>{product.availableQuantity < 1 ? <button className="add-button" disabled>Unavailable</button> : quantity > 0 ? <div className="product-quantity" aria-label={`${quantity} ${product.name} in basket`}><button aria-label={`Remove one ${product.name}`} onClick={() => update(product.id, quantity - 1)}>−</button><b>{quantity}</b><button aria-label={`Add one ${product.name}`} disabled={quantity >= product.availableQuantity} onClick={() => addProduct(product)}>＋</button></div> : <button className="add-button" onClick={() => addProduct(product)}>＋ Add</button>}</div></article>;
  }

  return <div className="customer-app">
    <div className="announcement">Fresh groceries, delivered in minutes <span>Now serving Aruppukkottai</span></div>
    <header className="header"><button className="brand" onClick={() => setPage('home')}>minto<small>good things, close by</small></button><button className="address" onClick={() => setAddressPickerOpen(true)}>⌖ <span><small>Delivering to</small><b>{deliverySelection ? `${deliverySelection.address.label} · ${deliverySelection.address.address}` : 'Select delivery address'}</b></span><i>⌄</i></button><label className="search">⌕ <input value={query} onChange={(event) => { setQuery(event.target.value); setPage('shop'); }} placeholder="Search fruits, vegetables, milk..."/></label><button className="plain-button" onClick={() => setPage('account')}>Account</button><button className="plain-button cart-shortcut" onClick={() => setPage('cart')}>Basket <b>{count}</b></button></header>
    <nav className="category-nav">{['🥬 Fresh produce','🥛 Dairy & eggs','🍞 Bakery','🥨 Snacks','🧃 Beverages','🧼 Household'].map((item) => <button key={item} onClick={() => { const label = item.slice(3); setCategory(label === 'Dairy & eggs' ? 'Dairy' : label); setPage('shop'); }}>{item}</button>)}</nav>
    <main className="main-content">
      {catalogError && <p className="form-message" role="alert">{catalogError}</p>}
      {cartNotice && <div className="cart-notice" role="status"><span>✓ {cartNotice}</span><button onClick={() => setPage('cart')}>View basket · {count}</button></div>}
      {page === 'home' && <><section className="hero"><div><small className="kicker">YOUR NEIGHBOURHOOD MARKET</small><h1>Everyday fresh.<br/><em>Everyday easy.</em></h1><p>Farm-picked produce and daily essentials, at your door in minutes.</p><button className="primary-button" onClick={() => setPage('shop')}>Shop fresh picks&nbsp; →</button><div className="proof">★ 4.8 rated locally　 ✓ Freshness guaranteed</div></div><div className="hero-art"><div className="hero-circle"/><i>🥑</i><i>🍅</i><i>🥕</i><i>🍋</i><i>🥬</i><b>FRESH<br/>DAILY</b></div><aside>⚡ <span><strong>Fast, local delivery</strong><small>From a store near you</small></span></aside></section><section className="benefits"><span>🚲　Quick delivery</span><span>🌱　Fresh every day</span><span>♡　Local favourites</span><span>₹　Fair prices</span></section><SectionTitle eyebrow="A LITTLE BIT OF EVERYTHING" title="Shop by category" action="Browse all →" onClick={() => setPage('shop')}/><div className="category-cards">{[['🥬','Fresh produce'],['🥛','Dairy & eggs'],['🍞','Bakery'],['🍌','Fruits']].map(([icon, name])=><button key={name} onClick={() => {setCategory(name === 'Dairy & eggs' ? 'Dairy' : name);setPage('shop');}}><i>{icon}</i><b>{name}</b><small>Explore favourites ↗</small></button>)}</div><SectionTitle eyebrow="GOOD THINGS, PICKED FOR YOU" title="Today’s fresh picks" action="See everything →" onClick={() => setPage('shop')}/><ProductGrid items={products.slice(0,4)} render={(product)=><ProductCard key={product.id} product={product}/>} /></>}
      {page === 'shop' && <><SectionTitle eyebrow="THE GOOD STUFF" title="Shop groceries"/><p className="subheading">Fresh finds and everyday essentials, all in one place.</p><div className="filters">{categories.map((item)=><button className={category===item?'selected':''} key={item} onClick={()=>setCategory(item)}>{item}</button>)}</div><p className="muted">{visibleProducts.length} fresh picks</p><ProductGrid items={visibleProducts} render={(product)=><ProductCard key={product.id} product={product}/>} /></>}
      {page === 'cart' && <><SectionTitle eyebrow="YOUR BASKET" title="Your cart" action="← Keep shopping" onClick={()=>setPage('shop')}/>{cart.length ? <div className="cart-layout"><div className="cart-lines">{cart.map((line)=><article className="cart-line" key={line.product.id}><img src={line.product.image} alt=""/><span><b>{line.product.name}</b><small>{line.product.unit}</small></span><div className="quantity"><button onClick={()=>update(line.product.id,line.quantity-1)}>−</button><b>{line.quantity}</b><button onClick={()=>update(line.product.id,line.quantity+1)}>＋</button></div><strong>₹{line.product.price*line.quantity}</strong></article>)}</div><aside className="summary"><h3>Order summary</h3><p><span>Item total</span><b>₹{subtotal}</b></p><p><span>Delivery</span><b className="free">FREE</b></p><hr/><p><b>Total to pay</b><b>₹{subtotal}</b></p><button className="primary-button full" onClick={()=>setPage('checkout')}>Continue to checkout →</button><small>🔒 Secure checkout</small></aside></div> : <Empty title="Your basket is taking a breather" text="Add a few fresh favourites to get started." action="Browse groceries" onClick={()=>setPage('shop')}/>}</>}
      {page === 'checkout' && <><SectionTitle eyebrow="ALMOST THERE" title="Checkout" action="← Back to cart" onClick={()=>setPage('cart')}/>{cart.length ? <form className="checkout" onSubmit={placeOrder}><section><h2>Where should we deliver?</h2>{deliverySelection ? <div className="checkout-address-card"><span className="saved-address-icon">{deliverySelection.address.label==='Home'?'⌂':deliverySelection.address.label==='Work'?'▦':'⌖'}</span><div><b>{deliverySelection.address.label}</b><p>{deliverySelection.address.address}</p><small>Delivery available from {deliverySelection.check.store?.name}</small></div><button type="button" onClick={()=>setAddressPickerOpen(true)}>Change</button></div> : <button type="button" className="choose-address-button" onClick={()=>setAddressPickerOpen(true)}>＋　Select a delivery address</button>}<label>Delivery speed<select><option>Express · 10–20 min</option><option>Schedule for later</option></select></label><h2>Payment</h2><label className="radio"><input type="radio" checked readOnly/> Cash on delivery</label>{message&&<p className="form-message" role="alert">{message}</p>}<button className="primary-button full" disabled={!deliverySelection?.check.store}>Place order · ₹{subtotal}</button></section><aside className="summary"><h3>Payment summary</h3><p><span>Items</span><b>₹{subtotal}</b></p><p><span>Delivery</span><b className="free">FREE</b></p>{deliverySelection?.check.store&&<p><span>Fulfilled by</span><b>{deliverySelection.check.store.name}</b></p>}<hr/><p><b>Total</b><b>₹{subtotal}</b></p></aside></form>:<Empty title="Your cart is empty" text="Add some fresh picks before checking out." action="Browse groceries" onClick={()=>setPage('shop')}/>}</>}
      {page === 'account' && <CustomerAccount session={session} initialMessage={message} onSignedIn={customer => { localStorage.setItem('minto_session', JSON.stringify(customer)); setSession(customer); setMessage(''); setPage(returnPage ?? 'account'); setReturnPage(null); }} onSignOut={() => { localStorage.removeItem('minto_session'); setSession(null); }} />}
      {page === 'orders' && <section className="empty-state"><span>🧺</span><h2>We’re on it.</h2><p>Order #{orderId} has been received. We’ll keep you updated as it makes its way to you.</p>{requiresOpenBoxDelivery&&deliveryOtp&&<div className="open-box-code"><small>OPEN-BOX DELIVERY CODE</small><b>{deliveryOtp}</b><p>Share this code with the rider at your doorstep to complete the electronics delivery.</p></div>}<button className="primary-button" onClick={()=>setPage('home')}>Back to shopping →</button></section>}
    </main><footer><b>minto</b><span>Fresh picks for your everyday.</span><span>© 2026 Minto</span></footer><nav className="mobile-nav"><button onClick={()=>setPage('home')}>⌂<small>Home</small></button><button onClick={()=>setPage('shop')}>⌕<small>Shop</small></button><button onClick={()=>setPage('cart')}>♧<small>Cart ({count})</small></button><button onClick={()=>setPage('account')}>♙<small>Account</small></button></nav><AddressPicker open={addressPickerOpen} apiBase={API_BASE} session={session} onClose={()=>setAddressPickerOpen(false)} onSelect={selectDeliveryAddress}/>
  </div>;
}

function SectionTitle({eyebrow,title,action,onClick}:{eyebrow:string;title:string;action?:string;onClick?:()=>void}){return <div className="section-title"><div><small className="kicker">{eyebrow}</small><h2>{title}</h2></div>{action&&<button onClick={onClick}>{action}</button>}</div>}
function ProductGrid({items,render}:{items:Product[];render:(product:Product)=>ReactNode}){return <div className="product-grid">{items.map(render)}</div>}
function Empty({title,text,action,onClick}:{title:string;text:string;action:string;onClick:()=>void}){return <section className="empty-state"><span>🧺</span><h2>{title}</h2><p>{text}</p><button className="primary-button" onClick={onClick}>{action} →</button></section>}
