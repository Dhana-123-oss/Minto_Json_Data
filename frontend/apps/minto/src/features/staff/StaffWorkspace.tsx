import { useEffect, useRef, useState } from 'react';
import { PackageCheck, Truck, Bell, LogOut, RefreshCw, ClipboardCheck, MapPin, ShieldCheck, UserRound } from 'lucide-react';
import { currentSession, label, LiveOrder, money, request } from '../../shared/api/minto-api';

type Shift = { id: string; storeId: string; startsAt: string; endsAt: string; status: string };
type Overview = { completedOrders: number; activeOrders: number; shifts: Shift[]; rider?: { isOnline: boolean; kycStatus: string }; documents: { id: string; type: string; status: string }[] };
type Item = { id: string; productId: string; productName: string; quantity: number; picked: number; barcode: string };
type Details = { quality?: { freshnessPassed: boolean; damageFree: boolean; packingComplete: boolean }; handover?: { riderId: string }; timeline: { id: string; status: string; occurredAt: string }[] };
const pickerNext: Record<string, string> = { Placed: 'Picking', Picking: 'Picked', Picked: 'Packed', Packed: 'ReadyForPickup' };
const riderNext: Record<string, string> = { ReadyForPickup: 'Assigned', Assigned: 'Accepted', Accepted: 'OutForDelivery', OutForDelivery: 'Delivered' };

export function StaffWorkspace({ role, onLogout }: { role: 'picker' | 'rider'; onLogout: () => void }) {
    const session = currentSession();
    const [tab, setTab] = useState('queue');
    const [orders, setOrders] = useState<LiveOrder[]>([]);
    const [selected, setSelected] = useState<string>('');
    const [overview, setOverview] = useState<Overview | null>(null);
    const [stores, setStores] = useState<{ id: string; name: string; address: string }[]>([]);
    const [store, setStore] = useState('');
    const [notes, setNotes] = useState<{ id: string; title: string; message: string; read: boolean }[]>([]);
    const [items, setItems] = useState<Item[]>([]);
    const [details, setDetails] = useState<Details | null>(null);
    const [codes, setCodes] = useState<Record<string, string>>({});
    const [pickQuantities, setPickQuantities] = useState<Record<string, string>>({});
    const [pickup, setPickup] = useState('');
    const [otp, setOtp] = useState('');
    const [quality, setQuality] = useState({ freshnessPassed: false, damageFree: false, packingComplete: false });
    const [issue, setIssue] = useState('');
    const [documentReference, setDocumentReference] = useState('');
    const [replacementProduct, setReplacementProduct] = useState('');
    const [replacementLine, setReplacementLine] = useState('');
    const [reason, setReason] = useState('');
    const [products, setProducts] = useState<{ id: string; name: string }[]>([]);
    const [notice, setNotice] = useState('');
    const [error, setError] = useState('');
    const [loading, setLoading] = useState(true);
    const [busy, setBusy] = useState(false);
    const locked = useRef(false);
    const order = orders.find(item => item.id === selected);
    const online = role === 'picker' ? overview?.shifts.some(shift => shift.status === 'CheckedIn') : overview?.rider?.isOnline;
    async function load() {
        setLoading(true); setError('');
        try {
            const [queue, info, branches, notifications, catalogue] = await Promise.all([
                request<LiveOrder[]>(`/operations/${role}/queue`), request<Overview>('/features/workspace'),
                request<typeof stores>('/features/stores'), request<typeof notes>('/features/notifications'), role === 'picker' ? request<typeof products>('/features/replacement-products') : Promise.resolve([])
            ]);
            setOrders(queue); setOverview(info); setStores(branches); setNotes(notifications); setProducts(catalogue);
            setStore(current => current || info.shifts.find(item => item.status === 'CheckedIn')?.storeId || branches[0]?.id || '');
        } catch (e) { setError((e as Error).message); } finally { setLoading(false); }
    }
    async function loadDetails(id: string) {
        setDetails(null); setItems([]); setError('');
        try {
            const value = await request<Details>(`/features/orders/${id}/details`); setDetails(value);
            setQuality({ freshnessPassed: value.quality?.freshnessPassed || false, damageFree: value.quality?.damageFree || false, packingComplete: value.quality?.packingComplete || false });
            if (role === 'picker') {
                const checklist = await request<Item[]>(`/features/orders/${id}/picking-checklist`);
                setItems(checklist);
                setPickQuantities(Object.fromEntries(checklist.map(item => [item.id, String(Math.max(0, item.quantity - item.picked))])));
            }
        } catch (e) { setError((e as Error).message); }
    }
    useEffect(() => { void load(); }, [role]);
    useEffect(() => { setCodes({}); setPickQuantities({}); setPickup(''); setOtp(''); if (selected) void loadDetails(selected); }, [selected]);
    async function run(work: () => Promise<unknown>, success: string) {
        if (locked.current) return;
        locked.current = true; setBusy(true); setError(''); setNotice('');
        try { await work(); setNotice(success); await load(); if (selected) await loadDetails(selected); }
        catch (e) { setError((e as Error).message); }
        finally { locked.current = false; setBusy(false); }
    }
    async function copyDemoBarcode(item: Item) {
        setCodes(current => ({ ...current, [item.id]: item.barcode }));
        try {
            await navigator.clipboard.writeText(item.barcode);
            setNotice('Demo barcode copied and filled in.');
        } catch {
            setNotice('Demo barcode filled in. Clipboard access is unavailable in this browser.');
        }
    }
    async function advance() {
        if (!order) return;
        const status = (role === 'picker' ? pickerNext : riderNext)[order.status];
        await run(async () => {
            if (status === 'Delivered') await request(`/features/orders/${order.id}/delivery-proof`, { otp });
            await request(`/operations/${role}/orders/${order.id}/transition`, { status, pickupCode: pickup });
            if (status === 'Delivered') setSelected('');
        }, `Order moved to ${label(status)}.`);
    }
    function shareLocation() {
        if (!order || !navigator.geolocation) { setError('Location is unavailable on this device.'); return; }
        navigator.geolocation.getCurrentPosition(position => void run(() => request(`/features/orders/${order.id}/location`, { latitude: position.coords.latitude, longitude: position.coords.longitude }), 'Location shared with the customer.'), () => setError('Location permission was denied or a position could not be found.'));
    }
    return <main className="mvp-workspace">
        <aside className="mvp-sidebar"><a className="mvp-brand" href="#"><img src="/minto-logo.jpeg" alt="Minto" /><span>minto<small>{role === 'picker' ? 'Fulfilment studio' : 'Delivery partner'}</small></span></a>
            <p className="mvp-eyebrow">YOUR WORKSPACE</p>
            {([['queue', 'Orders', role === 'picker' ? PackageCheck : Truck], ['shift', 'Availability', ClipboardCheck], ['notifications', 'Notifications', Bell], ['profile', 'Profile & support', UserRound]] as const).map(([id, title, Icon]) => <button key={id} className={tab === id ? 'active' : ''} onClick={() => setTab(id)}><Icon size={20} />{title}</button>)}
            <div className="mvp-sidebar-footer"><b>{session.name}</b><small>{session.role}</small><button onClick={onLogout}><LogOut size={18} />Sign out</button></div>
        </aside>
        <section className="mvp-main"><header className="mvp-heading"><div><p className="mvp-eyebrow">MINTO / {role.toUpperCase()}</p><h1>{tab === 'queue' ? 'A little care. Every order.' : tab === 'shift' ? 'Your workday, in one place.' : tab === 'notifications' ? 'Keep up with your team.' : 'You’re part of the delivery.'}</h1><p>{role === 'picker' ? 'Pick with confidence. Pack with care. Keep the next delivery moving.' : 'From the store to the doorstep, one verified step at a time.'}</p></div><button className="mvp-secondary" disabled={loading || busy} onClick={() => void load()}><RefreshCw size={17} />Refresh</button></header>
            {error && <div className="mvp-alert" role="alert">{error}</div>}{notice && <div className="mvp-notice" role="status">{notice}</div>}{loading && <p role="status">Loading your workspace…</p>}
            <div className="mvp-stats"><article><span>Ready for action</span><strong>{orders.length}</strong><small>Orders in your queue</small></article><article><span>Delivered by you</span><strong>{overview?.completedOrders ?? '—'}</strong><small>Recorded completions</small></article><article className="mvp-stat-accent"><span>Availability</span><strong>{online ? 'Online' : 'Offline'}</strong><small>Manage your availability below</small></article></div>
            {tab === 'queue' && <div className="mvp-split"><section className="mvp-card"><div className="mvp-section-heading"><h2>Order queue</h2><span className="mvp-badge">{orders.length} orders</span></div>{!orders.length && !loading && <div className="mvp-empty"><PackageCheck size={36} /><h3>You’re all caught up</h3><p>New orders will appear here. Refresh to check for work.</p></div>}{orders.map(item => <button className={`mvp-order ${selected === item.id ? 'selected' : ''}`} onClick={() => setSelected(item.id)} key={item.id}><span><b>#{item.id.slice(-8).toUpperCase()}</b><small>{item.lines.length} items · {money(item.total)}</small><small>{item.address}</small></span><span className="mvp-badge">{label(item.status)}</span></button>)}</section>
                <section className="mvp-card">{!order ? <div className="mvp-empty"><ClipboardCheck size={38} /><h2>Make the next order count.</h2><p>Select an order to see its items, checks and next action.</p></div> : <><div className="mvp-section-heading"><h2>Order #{order.id.slice(-8)}</h2><span className="mvp-badge">{label(order.status)}</span></div><p><MapPin size={16} /> {order.address}</p><p>{order.paymentMethod} · {money(order.total)}</p>
                    {role === 'picker' ? <><h3>Item verification</h3>{items.map(item => <div className="mvp-item" key={item.id}><b>{item.productName} <span>× {item.quantity}</span></b><small>{item.picked} of {item.quantity} verified</small>{order.status === 'Picking' && item.picked < item.quantity && <div className="mvp-inline mvp-pick-controls"><input aria-label={`Barcode for ${item.productName}`} placeholder="Enter the product barcode" value={codes[item.id] || ''} onChange={event => setCodes(current => ({ ...current, [item.id]: event.target.value }))} /><button type="button" disabled={busy} onClick={() => void copyDemoBarcode(item)}>Copy demo code</button><input aria-label={`Quantity to verify for ${item.productName}`} type="number" inputMode="numeric" min={1} max={item.quantity - item.picked} step="1" value={pickQuantities[item.id] ?? String(item.quantity)} onChange={event => setPickQuantities(current => ({ ...current, [item.id]: event.target.value }))} /><button disabled={busy || !codes[item.id]?.trim() || !Number.isInteger(Number(pickQuantities[item.id])) || Number(pickQuantities[item.id]) < 1 || Number(pickQuantities[item.id]) > item.quantity - item.picked} onClick={() => void run(() => request(`/features/orders/${order.id}/pick-items/${item.id}`, { barcode: codes[item.id], quantity: Number(pickQuantities[item.id]) }), 'Item quantity verified and saved.')}>Verify item</button></div>}</div>)}
                        {order.status === 'Picking' && <details className="mvp-disclosure"><summary>Item unavailable? Propose a replacement</summary><label>Ordered item<select value={replacementLine} onChange={e => setReplacementLine(e.target.value)}><option value="">Select item</option>{items.map(item => <option key={item.id} value={item.id}>{item.productName}</option>)}</select></label><label>Replacement<select value={replacementProduct} onChange={e => setReplacementProduct(e.target.value)}><option value="">Select product</option>{products.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label><label>Reason<input value={reason} onChange={e => setReason(e.target.value)} /></label><button disabled={busy || !replacementLine || !replacementProduct || !reason.trim()} onClick={() => void run(() => request(`/features/orders/${order.id}/replacements`, { orderLineId: replacementLine, replacementProductId: replacementProduct, reason }), 'Replacement proposal sent to the customer.')}>Send proposal</button></details>}
                        {['Picked', 'Packed'].includes(order.status) && <fieldset className="mvp-checks"><legend>Packing quality</legend>{([['freshnessPassed', 'Freshness checked'], ['damageFree', 'Items are undamaged'], ['packingComplete', 'Packing is complete']] as const).map(([key, title]) => <label key={key}><input type="checkbox" checked={quality[key]} onChange={e => setQuality(current => ({ ...current, [key]: e.target.checked }))} />{title}</label>)}<button disabled={busy || !Object.values(quality).every(Boolean)} onClick={() => void run(() => request(`/features/orders/${order.id}/quality-check`, quality), 'Quality check recorded.')}>Save quality check</button></fieldset>}
                    </> : <><ul className="mvp-line-list">{order.lines.map(item => <li key={item.productId}>{item.productName}<b>× {item.quantity}</b></li>)}</ul>{order.status === 'Accepted' && <label>Pickup OTP<input inputMode="numeric" autoComplete="off" value={pickup} onChange={e => setPickup(e.target.value)} placeholder="Ask the picker for the code" /></label>}{order.status === 'OutForDelivery' && <><label>Customer delivery OTP<input inputMode="numeric" autoComplete="off" value={otp} onChange={e => setOtp(e.target.value)} placeholder="Ask the customer at the doorstep" /></label><button className="mvp-secondary" disabled={busy} onClick={shareLocation}>Share current location</button></>}</>}
                    {role === 'picker' && order.pickupCode && <section className="mvp-info"><h3>Rider handover</h3><p>Pickup code: <b>{order.pickupCode}</b></p><p>Assigned rider: {order.riderId || 'Waiting for assignment'}</p>{details?.handover ? <p>Handover recorded.</p> : <button disabled={busy || !order.riderId} onClick={() => void run(() => request(`/features/orders/${order.id}/handover`, { riderId: order.riderId, pickupOtp: order.pickupCode }), 'Rider handover recorded.')}>Confirm handover to assigned rider</button>}</section>}
                    <button className="mvp-primary mvp-wide" disabled={busy || !((role === 'picker' ? pickerNext : riderNext)[order.status]) || (order.status === 'Picking' && items.some(item => item.picked !== item.quantity)) || (order.status === 'Packed' && !details?.quality?.packingComplete) || (order.status === 'Accepted' && !pickup) || (order.status === 'OutForDelivery' && !otp)} onClick={() => void advance()}>{busy ? 'Saving…' : order.status === 'Placed' ? 'Claim & start picking' : order.status === 'ReadyForPickup' ? 'Accept assignment' : `Mark ${label((role === 'picker' ? pickerNext : riderNext)[order.status] || 'complete')}`}</button>
                    {details && <details className="mvp-disclosure"><summary>Order activity</summary>{details.timeline.length ? details.timeline.map(item => <p key={item.id}>{label(item.status)} <small>{new Date(item.occurredAt).toLocaleString()}</small></p>) : <p>No activity yet.</p>}</details>}
                </>}</section></div>}
            {tab === 'shift' && <section className="mvp-card mvp-narrow"><h2>Ready when you are</h2><p>Availability is saved to your account.</p>{role === 'picker' && <label>Store<select disabled={!!online} value={store} onChange={e => setStore(e.target.value)}>{stores.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>}<button className="mvp-primary" disabled={busy || (role === 'picker' && !store)} onClick={() => void run(() => request(role === 'picker' ? '/features/pickers/me/availability' : `/features/riders/${session.userId}/availability`, role === 'picker' ? { online: !online, storeId: store } : { online: !online }), 'Availability updated.')}>{online ? 'Finish shift / go offline' : 'Start shift / go online'}</button><h3>Shift history</h3>{overview?.shifts.length ? overview.shifts.map(shift => <div className="mvp-item" key={shift.id}><b>{stores.find(item => item.id === shift.storeId)?.name || shift.storeId}</b><small>{new Date(shift.startsAt).toLocaleString()} · {label(shift.status)}</small></div>) : <p>No shifts recorded yet.</p>}</section>}
            {tab === 'notifications' && <section className="mvp-card mvp-narrow"><h2>Your notifications</h2>{!notes.length && <p>No notifications yet.</p>}{notes.map(item => <article className="mvp-item" key={item.id}><b>{item.title}</b><p>{item.message}</p>{!item.read && <button disabled={busy} onClick={() => void run(() => request(`/features/notifications/${item.id}/read`, {}), 'Notification marked as read.')}>Mark as read</button>}</article>)}</section>}
            {tab === 'profile' && <div className="mvp-split"><section className="mvp-card"><ShieldCheck size={30} /><h2>{session.name}</h2><p>{session.userId} · {session.role}</p>{role === 'rider' && <><p>KYC review: <b>{overview?.rider?.kycStatus || 'Not submitted'}</b></p><label>Secure document reference<input value={documentReference} onChange={e => setDocumentReference(e.target.value)} placeholder="Reference supplied by your document provider" /></label><p className="mvp-muted">This submits a reference for review. Camera upload and identity verification require an external provider.</p><button disabled={busy || !documentReference.trim()} onClick={() => void run(() => request(`/features/riders/${session.userId}/kyc`, { type: 'Identity', documentReference }), 'Document reference submitted for review.')}>Submit for review</button>{overview?.documents.map(item => <p key={item.id}>{item.type} · {item.status}</p>)}</>}</section><section className="mvp-card"><h2>Need a hand?</h2><p>Record an operational issue for the team.</p><label>What happened?<textarea value={issue} onChange={e => setIssue(e.target.value)} /></label><button disabled={busy || !issue.trim() || role !== 'rider'} onClick={() => void run(() => request('/features/rider-issues', { orderId: order?.id || null, type: 'Safety', description: issue }), 'Issue sent to operations.')}>Report issue</button>{role === 'picker' && <p>Contact your store manager for shift or fulfilment support.</p>}<div className="mvp-info"><b>Wallet & payouts</b><p>Provider connection is pending. No balance or payout is simulated.</p></div></section></div>}
        </section>
    </main>;
}
