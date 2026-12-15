import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { useCustomerCart, type Product } from '../features/cart/store/cart.store';
import { CustomerAccount } from '../features/authentication/CustomerAccount';
import { AddressPicker, type DeliveryCheck, type SavedAddress } from '../features/addresses/AddressPicker';
import { HomePage } from '../features/home/pages/HomePage';
import { ShopPage } from '../features/products/pages/ShopPage';
import { CartPage } from '../features/cart/pages/CartPage';
import { CheckoutPage } from '../features/checkout/pages/CheckoutPage';
import { OrderConfirmationPage } from '../features/order-tracking/pages/OrderConfirmationPage';
import { CustomerProductCard } from '../features/products/components/CustomerProductCard';
import type { CustomerPage as Page, CustomerSession, DeliverySelection, OrderReplacement, PublicBanner } from '../features/workspace/types';
import { useCustomerCatalog } from '../features/workspace/hooks/useCustomerCatalog';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5080/api/v1';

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
  const [paymentMethod, setPaymentMethod] = useState<'COD' | 'Stripe'>('COD');
  const [orderId, setOrderId] = useState('');
  const [orderReplacements, setOrderReplacements] = useState<OrderReplacement[]>([]);
  const [reviewingReplacement, setReviewingReplacement] = useState('');
  const [deliveryOtp, setDeliveryOtp] = useState('');
  const [requiresOpenBoxDelivery, setRequiresOpenBoxDelivery] = useState(false);
  const [cartNotice, setCartNotice] = useState('');
  const [session, setSession] = useState<CustomerSession | null>(() => {
    try { return JSON.parse(localStorage.getItem('minto_session') || 'null'); }
    catch { return null; }
  });
  useEffect(() => {
    const url = new URL(window.location.href); const sessionId = url.searchParams.get('stripe_session_id'); const completedOrderId = url.searchParams.get('order_id'); const cancelled = url.searchParams.get('stripe_cancelled');
    if (cancelled) { window.history.replaceState({}, document.title, window.location.pathname); setPage('checkout'); setMessage('Stripe checkout was canceled. Your basket is still saved; you can try again or choose cash on delivery.'); return; }
    if (!sessionId || !completedOrderId || !session?.accessToken) return;
    void (async () => {
      try {
        const response = await fetch(`${API_BASE}/features/payments/stripe-complete`, { method: 'POST', headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${session.accessToken}` }, body: JSON.stringify({ orderId: completedOrderId, checkoutSessionId: sessionId }) });
        const result = await response.json().catch(() => ({})); if (!response.ok) throw new Error(result.error || result.detail || result.title || 'Stripe has not confirmed this payment yet.');
        window.history.replaceState({}, document.title, window.location.pathname); localStorage.removeItem('minto_pending_stripe_order'); clear(); setOrderId(completedOrderId); setMessage('Payment confirmed securely by Stripe.'); setPage('orders');
      } catch (cause) { setPage('checkout'); setMessage(cause instanceof Error ? cause.message : 'Could not verify the Stripe payment yet.'); }
    })();
  }, [session?.accessToken, clear]);
  const verifyDeliveryAddress = useCallback(async (address: string): Promise<DeliveryCheck> => {
    const response = await fetch(`${API_BASE}/features/serviceability/address?address=${encodeURIComponent(address)}`);
    const result = await response.json().catch(() => ({}));
    if (!response.ok) throw new Error(result.error || result.detail || result.title || 'Could not verify this delivery address.');
    if (!result.serviceable || !result.store) throw new Error('This address is not serviceable by an open Minto store. Choose another address.');
    return result as DeliveryCheck;
  }, []);
  const { products, banners, catalogError, categories, visibleProducts } = useCustomerCatalog({
    storeId: deliverySelection?.check.store?.id,
    category,
    query,
    reconcile,
  });

  useEffect(() => {
    if (page !== 'orders' || !orderId || !session?.accessToken) return;
    let active = true;
    const loadReplacements = async () => {
      try {
        const response = await fetch(`${API_BASE}/features/orders/${orderId}/details`, { headers: { Authorization: `Bearer ${session.accessToken}` } });
        if (!response.ok) return;
        const data = await response.json();
        if (active) setOrderReplacements(data.replacements ?? []);
      } catch { /* Keep order tracking usable if replacement status is temporarily unavailable. */ }
    };
    void loadReplacements();
    const timer = window.setInterval(loadReplacements, 12000);
    return () => { active = false; window.clearInterval(timer); };
  }, [page, orderId, session?.accessToken]);

  async function reviewReplacement(id: string, approved: boolean) {
    if (!session?.accessToken) return;
    setReviewingReplacement(id);
    try {
      const response = await fetch(`${API_BASE}/features/replacements/${id}/review`, { method: 'POST', headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${session.accessToken}` }, body: JSON.stringify({ approved }) });
      const result = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(result.error || result.detail || 'Could not save your replacement decision.');
      setOrderReplacements(current => current.map(item => item.id === id ? { ...item, status: approved ? 'Approved' : 'Rejected' } : item));
    } catch (cause) { setMessage(cause instanceof Error ? cause.message : 'Could not save your replacement decision.'); }
    finally { setReviewingReplacement(''); }
  }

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
      const pendingOrderId = paymentMethod === 'Stripe' ? localStorage.getItem('minto_pending_stripe_order') : null;
      let order: { id: string; deliveryOtp?: string; requiresOpenBoxDelivery?: boolean };
      if (pendingOrderId) order = { id: pendingOrderId };
      else {
        const response = await fetch(`${API_BASE}/commerce/orders`, {
          method: 'POST', headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${session.accessToken}` },
          body: JSON.stringify({ address: currentDelivery.address.address, storeId: currentDelivery.check.store!.id, latitude: currentDelivery.check.latitude, longitude: currentDelivery.check.longitude, paymentMethod, lines: orderCart.map((line) => ({ productId: line.product.id, quantity: line.quantity })) }),
        });
        if (response.status === 401) { localStorage.removeItem('minto_session'); setSession(null); setReturnPage('checkout'); setMessage('Your sign-in expired. Sign in again to place your order; your basket is saved.'); setPage('account'); return; }
        if (!response.ok) { const result = await response.json().catch(() => ({})); throw new Error(result.error || result.detail || result.title || `Order request failed (${response.status}). Please refresh and try again.`); }
        order = await response.json();
        if (paymentMethod === 'Stripe') localStorage.setItem('minto_pending_stripe_order', order.id);
      }
      if (paymentMethod === 'Stripe') {
        const response = await fetch(`${API_BASE}/features/payments/stripe-checkout`, { method: 'POST', headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${session.accessToken}` }, body: JSON.stringify({ orderId: order.id }) });
        const result = await response.json().catch(() => ({})); if (!response.ok) throw new Error(result.error || result.detail || result.title || 'Could not start secure Stripe checkout.');
        window.location.assign(result.url); return;
      }
      clear(); setOrderId(order.id); setDeliveryOtp(order.deliveryOtp || ''); setRequiresOpenBoxDelivery(!!order.requiresOpenBoxDelivery); setMessage(''); setPage('orders');
    } catch (error) { setMessage(error instanceof Error ? error.message : 'Please try again.'); }
    finally { setDeliveryVerifying(false); }
  }

  function selectDeliveryAddress(address: SavedAddress, check: DeliveryCheck) {
    const selection = { address, check }; setDeliverySelection(selection); localStorage.setItem('minto_delivery_selection', JSON.stringify(selection)); setMessage(''); setDeliveryVerifying(false);
  }

  function openBanner(banner:PublicBanner) {
    if(banner.targetUrl?.startsWith('https://')) { window.location.assign(banner.targetUrl); return; }
    const requested=banner.targetUrl?.split(/[?#]/,1)[0].split('/').filter(Boolean)[0] as Page|undefined;
    setPage(requested&&['home','shop','cart','checkout','account','orders'].includes(requested)?requested:'shop');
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

  function selectCategory(value: string) {
    setCategory(value === 'Dairy & eggs' ? 'Dairy' : value);
    setPage('shop');
  }

  function renderProduct(product: Product) {
    const quantity = cart.find(line => line.product.id === product.id)?.quantity ?? 0;
    return <CustomerProductCard key={product.id} product={product} quantity={quantity} onAdd={() => addProduct(product)} onUpdate={next => update(product.id, next)} />;
  }

  return <div className="customer-app">
    <div className="announcement">Fresh groceries, delivered in minutes <span>Now serving Aruppukkottai</span></div>
    <header className="header"><button className="brand" onClick={() => setPage('home')}>minto<small>good things, close by</small></button><button className="address" onClick={() => setAddressPickerOpen(true)}>⌖ <span><small>Delivering to</small><b>{deliverySelection ? `${deliverySelection.address.label} · ${deliverySelection.address.address}` : 'Select delivery address'}</b></span><i>⌄</i></button><label className="search">⌕ <input value={query} onChange={(event) => { setQuery(event.target.value); setPage('shop'); }} placeholder="Search fruits, vegetables, milk..."/></label><button className="plain-button" onClick={() => setPage('account')}>Account</button><button className="plain-button cart-shortcut" onClick={() => setPage('cart')}>Basket <b>{count}</b></button></header>
    <nav className="category-nav">{['🥬 Fresh produce','🥛 Dairy & eggs','🍞 Bakery','🥨 Snacks','🧃 Beverages','🧼 Household'].map(item => <button key={item} onClick={() => selectCategory(item.slice(3))}>{item}</button>)}</nav>
    <main className="main-content">
      {catalogError && <p className="form-message" role="alert">{catalogError}</p>}
      {cartNotice && <div className="cart-notice" role="status"><span>✓ {cartNotice}</span><button onClick={() => setPage('cart')}>View basket · {count}</button></div>}
      {page === 'home' && <HomePage banners={banners} products={products} onSelectBanner={openBanner} onShop={() => setPage('shop')} onSelectCategory={selectCategory} renderProduct={renderProduct} />}
      {page === 'shop' && <ShopPage banners={banners} categories={categories} category={category} products={visibleProducts} onSelectBanner={openBanner} onCategoryChange={setCategory} renderProduct={renderProduct} />}
      {page === 'cart' && <CartPage cart={cart} subtotal={subtotal} onUpdate={update} onCheckout={() => setPage('checkout')} onShop={() => setPage('shop')} />}
      {page === 'checkout' && <CheckoutPage hasItems={cart.length > 0} subtotal={subtotal} deliverySelection={deliverySelection} deliveryVerifying={deliveryVerifying} message={message} paymentMethod={paymentMethod} onPaymentChange={setPaymentMethod} onSubmit={placeOrder} onAddressChange={() => setAddressPickerOpen(true)} onBack={() => setPage('cart')} onShop={() => setPage('shop')} />}
      {page === 'account' && <CustomerAccount session={session} initialMessage={message} onSignedIn={customer => { localStorage.setItem('minto_session', JSON.stringify(customer)); setSession(customer); setMessage(''); setPage(returnPage ?? 'account'); setReturnPage(null); }} onSignOut={() => { localStorage.removeItem('minto_session'); setSession(null); }} />}
      {page === 'orders' && <OrderConfirmationPage orderId={orderId} requiresOpenBoxDelivery={requiresOpenBoxDelivery} deliveryOtp={deliveryOtp} replacements={orderReplacements} reviewingReplacement={reviewingReplacement} message={message} onReview={(id, approved) => void reviewReplacement(id, approved)} onBack={() => setPage('home')} />}
    </main><footer><b>minto</b><span>Fresh picks for your everyday.</span><span>© 2026 Minto</span></footer><nav className="mobile-nav"><button onClick={()=>setPage('home')}>⌂<small>Home</small></button><button onClick={()=>setPage('shop')}>⌕<small>Shop</small></button><button onClick={()=>setPage('cart')}>♧<small>Cart ({count})</small></button><button onClick={()=>setPage('account')}>♙<small>Account</small></button></nav><AddressPicker open={addressPickerOpen} apiBase={API_BASE} session={session} onClose={()=>setAddressPickerOpen(false)} onSelect={selectDeliveryAddress}/>
  </div>;
}
