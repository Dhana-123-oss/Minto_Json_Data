import { useEffect, useRef, useState } from 'react';
import type { CustomerSession } from './types';

const API = import.meta.env.VITE_API_URL || 'http://localhost:5080/api/v1';
type Line = { productId: string; productName: string; quantity: number; unitPrice: number };
type Order = { id: string; status: string; paymentMethod: string; paymentCompleted: boolean; total: number; createdAt: string; address: string; storeId?: string; riderId?: string; lines: Line[]; deliveryCharge?: number; handlingCharge?: number; scheduledFor?: string };
type Data = Record<string, unknown>;

export function CustomerHub({ session, initialTab = 'account', initialMessage = '', onSignOut, onReorder, onProfileChange }: { session: CustomerSession; initialTab?: string; initialMessage?: string; onSignOut: () => void; onReorder: (lines: Line[]) => void; onProfileChange: (session: CustomerSession) => void }) {
  const [tab, setTab] = useState(initialTab);
  const [orders, setOrders] = useState<Order[]>([]);
  const [data, setData] = useState<Data>({});
  const [selected, setSelected] = useState<Order | null>(null);
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);
  const [profileName, setProfileName] = useState(session.name);
  const [profileEmail, setProfileEmail] = useState(session.email);
  const [referralInput, setReferralInput] = useState('');
  const [topupAmount, setTopupAmount] = useState('500');
  const [notificationItems, setNotificationItems] = useState<any[]>([]);
  const knownNotifications = useRef<Set<string> | null>(null);
  const headers = { Authorization: `Bearer ${session.accessToken}`, 'Content-Type': 'application/json' };

  async function call<T = Data>(path: string, method = 'GET', body?: unknown): Promise<T> {
    const response = await fetch(`${API}${path}`, { method, headers, ...(body === undefined ? {} : { body: JSON.stringify(body) }) });
    const result = await response.json().catch(() => ({}));
    if (!response.ok) throw new Error(result.error || result.detail || result.title || `Request failed (${response.status})`);
    return result as T;
  }
  async function loadOrders() { setOrders(await call<Order[]>('/commerce/orders')); }
  async function loadTab(next = tab) {
    setMessage(''); setBusy(true);
    try {
      if (next === 'orders' || next === 'tracking' || next === 'ratings' || next === 'refunds') await loadOrders();
      if (next === 'wallet') setData(await call('/features/wallet'));
      if (next === 'referrals') setData(await call('/features/referrals'));
      if (next === 'support') { const [messages] = await Promise.all([call<any[]>('/features/support'), loadOrders()]); setData({ messages }); }
      if (next === 'notifications') setNotificationItems(await call<any[]>('/features/notifications'));
    } catch (error) { setMessage(error instanceof Error ? error.message : 'Could not load this section.'); }
    finally { setBusy(false); }
  }
  useEffect(() => { void loadTab(tab); }, [tab]);
  useEffect(() => { if (initialMessage) setMessage(initialMessage); }, [initialMessage]);
  useEffect(() => {
    if (tab !== 'tracking' || !selected) return;
    const refresh = () => call<any>(`/features/orders/${selected.id}/tracking`).then(result => { setData({ tracking: result }); if (result.order?.status) setSelected(current => current ? { ...current, status: result.order.status, riderId: result.order.riderId } : current); }).catch(() => undefined);
    void refresh(); const timer = window.setInterval(refresh, 6000); return () => window.clearInterval(timer);
  }, [tab, selected?.id]);
  useEffect(() => {
    const refresh = async () => {
      try {
        const current = await call<any[]>('/features/notifications');
        const ids = new Set(current.map(item => String(item.id)));
        if (knownNotifications.current) {
          const added = current.filter(item => !knownNotifications.current?.has(String(item.id)));
          for (const item of added) showBrowserNotification(item.title, item.message);
        }
        knownNotifications.current = ids;
        setNotificationItems(current);
      } catch { /* Keep the current inbox visible during temporary API interruptions. */ }
    };
    void refresh(); const timer = window.setInterval(() => void refresh(), 15000); return () => window.clearInterval(timer);
  }, [session.accessToken]);
  async function act(path: string, method: string, body?: unknown, done = 'Saved.') {
    setBusy(true); setMessage('');
    try { await call(path, method, body); setMessage(done); await loadOrders(); }
    catch (error) { setMessage(error instanceof Error ? error.message : 'Could not complete that action.'); }
    finally { setBusy(false); }
  }
  async function startWalletTopup() {
    const amount = Number(topupAmount);
    if (!Number.isFinite(amount) || amount < 100 || amount > 10000) { setMessage('Choose an amount from ₹100 to ₹10,000.'); return; }
    setBusy(true); setMessage('');
    try { const result = await call<{ url: string }>('/features/wallet/topups', 'POST', { amount }); window.location.assign(result.url); }
    catch (error) { setMessage(error instanceof Error ? error.message : 'Wallet payment could not be started.'); setBusy(false); }
  }
  async function shareReferralCode() {
    const code = String(data.code ?? '');
    const share = { title: 'Join me on Minto', text: `Use my Minto referral code ${code} when you create your account.`, url: window.location.origin };
    try { if (navigator.share) await navigator.share(share); else { await navigator.clipboard?.writeText(`${share.text} ${share.url}`); setMessage('Referral invitation copied.'); } }
    catch { /* The customer dismissed the native share sheet. */ }
  }
  async function claimReferralCode() {
    setBusy(true); setMessage('');
    try { await call('/features/referrals/claim', 'POST', { code: referralInput }); setData(await call('/features/referrals')); setReferralInput(''); setMessage('Referral code applied to your account.'); }
    catch (error) { setMessage(error instanceof Error ? error.message : 'Referral code could not be applied.'); }
    finally { setBusy(false); }
  }
  const unreadCount = notificationItems.filter(item => item.read !== true).length;
  async function markNotificationRead(id: string) {
    try { await call(`/features/notifications/${id}/read`, 'POST', {}); setNotificationItems(current => current.map(item => item.id === id ? { ...item, read: true } : item)); }
    catch (error) { setMessage(error instanceof Error ? error.message : 'Could not mark this notification read.'); }
  }
  async function enableBrowserAlerts() {
    if (!('Notification' in window)) { setMessage('This browser does not support system notifications. Your in-app inbox will still update while open.'); return; }
    const permission = await Notification.requestPermission();
    setMessage(permission === 'granted' ? 'Browser alerts enabled while Minto is open.' : 'Browser alerts were not enabled. You can still read updates in the inbox.');
  }
  const tabs = ['account', 'orders', 'tracking', 'refunds', 'ratings', 'wallet', 'referrals', 'support', 'notifications'];
  return <section className="customer-hub">
    <header className="hub-heading"><div><small className="kicker">YOUR MINTO ACCOUNT</small><h1>Hello, {session.name}</h1></div><button className="plain-button" onClick={onSignOut}>Sign out</button></header>
    <nav className="hub-tabs">{tabs.map(item => <button key={item} className={tab === item ? 'selected' : ''} onClick={() => { setTab(item); setSelected(null); }}>{item[0].toUpperCase() + item.slice(1)}{item === 'notifications' && unreadCount > 0 ? ` (${unreadCount})` : ''}</button>)}</nav>
    {message && <p className="form-message" role="status">{message}</p>}{busy && <p className="muted">Loading…</p>}
    {tab === 'account' && <form className="hub-card" onSubmit={async event => { event.preventDefault(); try { const result = await call<{ name: string; email: string }>('/identity/customer/profile', 'PUT', { fullName: profileName, email: profileEmail }); const updated = { ...session, name: result.name, email: result.email }; localStorage.setItem('minto_session', JSON.stringify(updated)); onProfileChange(updated); setMessage('Profile updated.'); } catch (error) { setMessage(error instanceof Error ? error.message : 'Profile could not be updated.'); } }}><h2>Profile</h2><label>Full name<input required minLength={2} maxLength={100} value={profileName} onChange={e => setProfileName(e.target.value)} /></label><label>Email address<input type="email" value={profileEmail} onChange={e => setProfileEmail(e.target.value)} /></label><p><b>Mobile:</b> verified at sign in · changing your mobile requires OTP re-verification.</p><button>Save profile</button></form>}
    {(tab === 'orders' || tab === 'tracking' || tab === 'ratings' || tab === 'refunds') && !selected && <div className="hub-list">{orders.length ? orders.map(order => <article className="hub-card" key={order.id}><div className="hub-order-title"><div><b>Order {order.id.slice(0, 8)}</b><p>{new Date(order.createdAt).toLocaleString()} · {order.status}</p></div><strong>₹{order.total.toFixed(2)}</strong></div><p>{order.lines.map(line => `${line.quantity} × ${line.productName}`).join(', ')}</p><div className="hub-actions"><button onClick={() => { setSelected(order); if (tab === 'tracking') void call(`/features/orders/${order.id}/tracking`).then(result => setData({ tracking: result })).catch(e => setMessage(String(e))); }}>Details / track</button>{['Placed', 'Picking'].includes(order.status) && <button disabled={busy} onClick={() => void act(`/features/orders/${order.id}/cancel`, 'POST', {}, 'Order cancelled.')}>Cancel order</button>}<button onClick={() => onReorder(order.lines)}>Reorder</button>{tab === 'refunds' && <button onClick={() => { const amount = prompt(`Refund amount (up to ₹${order.total})`); if (amount) void act('/features/refunds', 'POST', { orderId: order.id, amount: Number(amount), complaintId: null }, 'Refund request submitted.'); }}>Request refund</button>}{tab === 'ratings' && order.status === 'Delivered' && <RateOrder order={order} call={call} setMessage={setMessage} />}</div></article>) : <p className="hub-card">No orders yet.</p>}</div>}
    {selected && <div className="hub-card"><button onClick={() => setSelected(null)}>← All orders</button><h2>Order {selected.id.slice(0, 8)}</h2><p>Status: {selected.status} · {selected.address}</p><p>{selected.lines.map(line => `${line.quantity} × ${line.productName} (₹${line.unitPrice})`).join(' · ')}</p><p>Total ₹{selected.total.toFixed(2)}</p><button onClick={() => { setTab('tracking'); void call<any>(`/features/orders/${selected.id}/tracking`).then(result => setData({ tracking: result })).catch(e => setMessage(String(e))); }}>Refresh live tracking</button>{tab === 'tracking' && <TrackingDetails tracking={data.tracking as any} order={selected} />}</div>}
    {tab === 'wallet' && <div className="hub-card"><h2>Wallet</h2><p>Available balance: <b>₹{Number(data.balance || 0).toFixed(2)}</b></p><form className="wallet-topup" onSubmit={event => { event.preventDefault(); void startWalletTopup(); }}><label>Top up with Stripe<input type="number" min="100" max="10000" step="0.01" value={topupAmount} onChange={e => setTopupAmount(e.target.value)} /></label><button disabled={busy}>Continue to secure payment</button><small>Top-ups are credited only after Stripe confirms payment. ₹100 minimum, ₹10,000 maximum.</small></form><button onClick={() => void loadTab('wallet')}>Refresh wallet</button><h3>Wallet activity</h3>{Array.isArray(data.entries) && data.entries.length ? data.entries.map((entry: any) => <p key={entry.id}><b>{entry.amount >= 0 ? '+' : ''}₹{Number(entry.amount).toFixed(2)}</b> · {entry.type} · {entry.description} · {new Date(entry.createdAt).toLocaleString()}</p>) : <p>No wallet activity yet.</p>}</div>}
    {tab === 'referrals' && <div className="hub-card"><h2>Invite friends</h2><p>Your code: <b>{String(data.code ?? 'Loading…')}</b></p><button onClick={() => void shareReferralCode()}>Share invitation</button><button onClick={() => { void navigator.clipboard?.writeText(String(data.code ?? '')); setMessage('Referral code copied.'); }}>Copy code</button><p>{Array.isArray(data.history) ? data.history.length : 0} referral claims. Rewards are added after an eligible first order is delivered.</p>{Array.isArray(data.history) && data.history.map((item: any) => <p key={item.id}>Referral {item.status} · reward ₹{Number(item.rewardAmount || 0).toFixed(2)}</p>)}{data.claimedCode ? <p>You used referral code <b>{String(data.claimedCode)}</b>.</p> : <div><label>Have a referral code?<input value={referralInput} onChange={e => setReferralInput(e.target.value.toUpperCase())} maxLength={30} /></label><button disabled={!referralInput.trim() || busy} onClick={() => void claimReferralCode()}>Apply referral code</button></div>}</div>}
    {tab === 'support' && <SupportPanel call={call} prior={Array.isArray(data.messages) ? data.messages as any[] : []} orders={orders} onRefresh={() => void loadTab('support')} />}
    {tab === 'notifications' && <div className="hub-card"><div className="hub-order-title"><div><h2>Notifications</h2><p>Order updates and customer support replies · inbox refreshes every 15 seconds while this account area is open</p></div><button onClick={() => void enableBrowserAlerts()}>Enable browser alerts</button></div>{notificationItems.length ? notificationItems.map(item => <article className={`notification-row ${item.read ? '' : 'unread'}`} key={item.id}><b>{item.title}</b><p>{item.message}</p><small>{new Date(item.createdAt).toLocaleString()}</small>{!item.read && <button onClick={() => void markNotificationRead(item.id)}>Mark read</button>}</article>) : <p>No notifications yet.</p>}</div>}
  </section>;
}

function TrackingDetails({ tracking, order }: { tracking?: any; order: Order }) {
  const location = tracking?.location;
  const rider = tracking?.rider;
  if (!location?.latitude || !location?.longitude) return <div className="tracking-status"><h3>{tracking?.order?.status ?? order.status}</h3><p>{rider?.name ? `Delivery partner: ${rider.name}${rider.vehicle ? ` · ${rider.vehicle}` : ''}` : 'A delivery partner will appear here after assignment.'}</p><p>Live location will appear after the rider starts sharing GPS.</p></div>;
  const lat = Number(location.latitude), lon = Number(location.longitude);
  const map = `https://www.openstreetmap.org/export/embed.html?bbox=${lon - .008},${lat - .006},${lon + .008},${lat + .006}&layer=mapnik&marker=${lat},${lon}`;
  return <div className="tracking-status"><h3>{tracking?.order?.status ?? order.status}</h3><p>{rider?.name ? `Delivery partner: ${rider.name}${rider.vehicle ? ` · ${rider.vehicle}` : ''}` : 'Delivery partner en route'}</p><iframe className="tracking-map" title="Delivery partner live location" src={map}/><small>Location updated {location.recordedAt ? new Date(location.recordedAt).toLocaleTimeString() : 'recently'} · map © OpenStreetMap</small></div>;
}

function RateOrder({ order, call, setMessage }: { order: Order; call: (path: string, method?: string, body?: unknown) => Promise<any>; setMessage: (s: string) => void }) {
  const [score, setScore] = useState(5);
  const submit = async () => {
    try {
      for (const line of order.lines) await call('/features/reviews', 'POST', { orderId: order.id, productId: line.productId, score, comment: '' });
      if (order.riderId) await call('/features/rider-ratings', 'POST', { orderId: order.id, riderId: order.riderId, score, feedback: '' });
      setMessage('Ratings submitted.');
    } catch (error) { setMessage(error instanceof Error ? error.message : 'Rating failed.'); }
  };
  return <span className="rating-control"><select value={score} onChange={e => setScore(Number(e.target.value))}>{[5,4,3,2,1].map(n => <option key={n} value={n}>{n} stars</option>)}</select><button onClick={() => void submit()}>Rate delivery and items</button></span>;
}

function SupportPanel({ call, prior, orders, onRefresh }: { call: (path: string, method?: string, body?: unknown) => Promise<any>; prior: any[]; orders: Order[]; onRefresh: () => void }) {
  const [text, setText] = useState('');
  const [topic, setTopic] = useState('General question');
  const [orderId, setOrderId] = useState('');
  const [replyTo, setReplyTo] = useState('');
  const [reply, setReply] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const threads = new Map<string, any[]>();
  for (const item of prior) { const key = item.orderId || 'general'; threads.set(key, [...(threads.get(key) || []), item]); }
  async function submit() {
    setBusy(true); setError('');
    try { await call('/features/support', 'POST', { orderId: orderId || null, message: `[${topic}] ${text.trim()}` }); setText(''); onRefresh(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not send support request.'); }
    finally { setBusy(false); }
  }
  async function sendReply(anchorId: string) {
    setBusy(true); setError('');
    try { await call(`/features/support/${anchorId}/reply`, 'POST', { message: reply.trim() }); setReply(''); setReplyTo(''); onRefresh(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not send your reply.'); }
    finally { setBusy(false); }
  }
  return <div className="hub-card"><h2>Customer support</h2><p>Send a request and continue the conversation here. Support replies also appear in Notifications.</p><label>Request type<select value={topic} onChange={event => setTopic(event.target.value)}>{['General question','Order problem','Delivery issue','Payment issue','Product issue','Account issue'].map(item => <option key={item}>{item}</option>)}</select></label><label>Related order (optional)<select value={orderId} onChange={event => setOrderId(event.target.value)}><option value="">No specific order</option>{orders.map(order => <option key={order.id} value={order.id}>Order {order.id.slice(0, 8)} · {order.status}</option>)}</select></label><label>How can we help?<textarea value={text} onChange={event => setText(event.target.value)} maxLength={3900} /></label><button disabled={!text.trim() || busy} onClick={() => void submit()}>Send support request</button>{error && <p className="form-message" role="alert">{error}</p>}<h3>Your conversations</h3>{threads.size ? Array.from(threads.entries()).map(([key, messages]) => { const last = messages[messages.length - 1]; return <article className="support-thread" key={key}><div className="hub-order-title"><b>{key === 'general' ? 'General request' : `Order ${String(key).slice(0, 8)}`}</b><small>{last.fromAgent ? 'Support replied' : 'Waiting for support'}</small></div>{messages.map(item => <div className={`support-message ${item.fromAgent ? 'from-agent' : ''}`} key={item.id}><b>{item.fromAgent ? 'Minto Support' : 'You'}</b><p>{item.message}</p><small>{new Date(item.sentAt).toLocaleString()}</small></div>)}{replyTo === key ? <div><textarea aria-label="Reply to support" value={reply} maxLength={4000} onChange={event => setReply(event.target.value)} /><div className="hub-actions"><button disabled={!reply.trim() || busy} onClick={() => void sendReply(last.id)}>Send reply</button><button onClick={() => { setReplyTo(''); setReply(''); }}>Cancel</button></div></div> : <button onClick={() => { setReplyTo(key); setReply(''); }}>Reply to this conversation</button>}</article>; }) : <p>No support requests yet.</p>}</div>;
}

function showBrowserNotification(title: string, body: string) {
  if (!('Notification' in window) || Notification.permission !== 'granted') return;
  if ('serviceWorker' in navigator) void navigator.serviceWorker.ready.then(registration => registration.showNotification(title, { body, icon: '/icons/icon-192.png' })).catch(() => undefined);
  else new Notification(title, { body });
}
