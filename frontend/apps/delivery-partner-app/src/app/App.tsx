import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { clearSession, getSession, api } from '../services/api';
import type { RiderOrder, RiderOverview, RiderSession } from '../types';
import { PartnerSignIn } from '../features/authentication/PartnerSignIn';
import { RiderOnboarding } from '../features/onboarding/RiderOnboarding';
import { OnlineOfflineToggle } from '../features/availability/components/OnlineOfflineToggle';
import { IncomingOrderDialog } from '../features/order-assignment/components/IncomingOrderDialog';
import { useLocationTracking } from '../features/location-tracking/hooks/useLocationTracking';
import { DeliveryMap } from '../features/location-tracking/components/DeliveryMap';
import { RiderQrScanner } from '../features/order-assignment/components/RiderQrScanner';

type Tab = 'deliveries' | 'availability' | 'earnings' | 'profile';
const nextStatus: Record<string,string> = { OutForDelivery:'Delivered' };

export default function App() {
  const [session, setSession] = useState<RiderSession | null>(() => getSession());
  const [orders, setOrders] = useState<RiderOrder[]>([]);
  const [overview, setOverview] = useState<RiderOverview | null>(null);
  const [workspaceChecked, setWorkspaceChecked] = useState(false);
  const [selectedId, setSelectedId] = useState('');
  const [online, setOnline] = useState(false);
  const [tab, setTab] = useState<Tab>('deliveries');
  const [pickupCode, setPickupCode] = useState('');
  const [deliveryOtp, setDeliveryOtp] = useState('');
  const [supportText, setSupportText] = useState('');
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [authNotice, setAuthNotice] = useState('');
  const [notice, setNotice] = useState('');
  const [scanMode, setScanMode] = useState<'allocation'|'pickup'|null>(null);
  const { share, sharing, error: locationError } = useLocationTracking();
  const selected = orders.find(order => order.id === selectedId);

  const load = useCallback(async (quiet = false) => {
    if (!session) return;
    if (!quiet) setLoading(true);
    try {
      const [queue, workspace] = await Promise.all([
        api<RiderOrder[]>('/operations/rider/queue'),
        api<RiderOverview>('/features/workspace'),
      ]);
      setOrders(queue); setOverview(workspace); setOnline(!!workspace.rider?.isOnline);
      setSelectedId(current => queue.some(order => order.id === current) ? current : queue.find(order => order.status === 'OutForDelivery')?.id || queue[0]?.id || '');
      setError('');
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not load your delivery workspace.'); }
    finally { if (!quiet) { setLoading(false); setWorkspaceChecked(true); } }
  }, [session]);

  useEffect(() => { void load(); if (!session) return; const timer = window.setInterval(() => void load(true), 15000); return () => window.clearInterval(timer); }, [load, session]);
  useEffect(() => {
    const handleExpired = (event: Event) => {
      const detail = (event as CustomEvent<string>).detail;
      setAuthNotice(detail || 'Your session expired. Please sign in again.');
      setSession(null);
      setOverview(null);
      setOrders([]);
      setWorkspaceChecked(false);
    };
    window.addEventListener('minto:rider-session-expired', handleExpired);
    return () => window.removeEventListener('minto:rider-session-expired', handleExpired);
  }, []);
  useEffect(() => { setPickupCode(''); setDeliveryOtp(''); }, [selectedId]);

  async function run(action: () => Promise<unknown>, success: string) {
    if (busy) return; setBusy(true); setError(''); setNotice('');
    try { await action(); setNotice(success); await load(true); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Action could not be completed.'); }
    finally { setBusy(false); }
  }

  async function toggleAvailability() {
    if (!session) return;
    await run(async () => { await api(`/features/riders/${session.userId}/availability`, { online: !online }); }, online ? 'You are now offline.' : 'You are now online.');
  }

  async function advanceOrder() {
    if (!selected) return;
    const status = nextStatus[selected.status];
    if (!status) return;
    await run(async () => {
      if (status === 'OutForDelivery' && !pickupCode.trim()) throw new Error('Enter the pickup code from the store team.');
      if (status === 'Delivered') {
        if (selected.requiresOpenBoxDelivery && !deliveryOtp.trim()) throw new Error('Enter the customer OTP for this open-box delivery.');
        await api(`/features/orders/${selected.id}/delivery-proof`, selected.requiresOpenBoxDelivery ? { otp: deliveryOtp.trim() } : {});
      }
      await api(`/operations/rider/orders/${selected.id}/transition`, { status, pickupCode });
      if (status === 'Delivered') setSelectedId('');
    }, status === 'Delivered' ? 'Delivery completed and verified.' : `Order updated to ${status.replace(/([a-z])([A-Z])/g,'$1 $2')}.`);
  }

  async function rejectAssignment(order: RiderOrder) {
    await run(() => api(`/operations/rider/orders/${order.id}/reject`, { reason: 'Declined by delivery partner' }), 'Assignment passed back to the queue.');
  }

  async function confirmPickupCode() {
    if (!selected || !/^\d{6}$/.test(pickupCode.trim())) { setError('Enter the six-digit pickup code from the store.'); return; }
    await run(() => api(`/operations/rider/orders/${selected.id}/pickup-scan`, { pickupCode: pickupCode.trim() }), 'Pickup verified. You’re on your way.');
  }

  async function allocateDevelopmentOrder(code: string) {
    setScanMode(null);
    await run(() => api('/operations/rider/development-allocate', { code }), 'Order assigned. Review the delivery and accept it to start.');
  }

  const closeScanner = useCallback(() => setScanMode(null), []);
  const handleQrScan = useCallback(async (value: string) => {
    setScanMode(null);
    const allocation = /^MINTO:ALLOCATE:([0-9a-f-]{36}):([0-9a-f]{48})$/i.exec(value.trim());
    const pickup = /^MINTO:PICKUP:([0-9a-f-]{36}):(\d{6})$/i.exec(value.trim());
    if (allocation) {
      await run(() => api('/operations/rider/allocate', { storeId: allocation[1], token: allocation[2] }), 'Order assigned. Review the delivery and accept it to start.');
      return;
    }
    if (pickup) {
      if (!selected || selected.status !== 'Accepted' || selected.id.toLowerCase() !== pickup[1].toLowerCase()) {
        setError('This package QR does not match your accepted delivery. Select the assigned order and scan its package again.');
        return;
      }
      await run(() => api(`/operations/rider/orders/${selected.id}/pickup-scan`, { pickupCode: pickup[2] }), 'Package verified and collected. Start delivery.');
      return;
    }
    setError('This is not a Minto store allocation or order pickup QR.');
  }, [run, selected]);

  async function reportIssue(event: FormEvent) {
    event.preventDefault();
    if (!supportText.trim()) return;
    await run(async () => { await api('/features/rider-issues', { orderId: selected?.id || null, type: 'Safety', description: supportText.trim() }); setSupportText(''); }, 'Your issue was sent to the operations team.');
  }

  function handleSignIn() { setOverview(null); setOrders([]); setWorkspaceChecked(false); setError(''); setAuthNotice(''); setSession(getSession()); }
  function handleSignOut() { clearSession(); localStorage.removeItem('minto_session'); setSession(null); setOverview(null); setOrders([]); setWorkspaceChecked(false); }

  if (!session) return <PartnerSignIn onSignedIn={handleSignIn} initialMessage={authNotice}/>;
  if (!workspaceChecked) return <main className="onboarding-shell"><section className="panel">Checking your rider approval…</section></main>;
  if (overview?.rider?.kycStatus !== 'Approved') return <RiderOnboarding session={session} onSignOut={handleSignOut} onContinueToRiderApp={() => { void load(); }}/ >;

  return <div className="rider-app">
    <aside className="sidebar"><div className="logo"><span>m</span><b>minto<small>delivery partner</small></b></div><p className="sidebar-label">YOUR WORKSPACE</p>{([['deliveries','▣','Deliveries'],['availability','◷','Availability'],['earnings','₹','Earnings'],['profile','♙','Profile & support']] as [Tab,string,string][]).map(([id,icon,label])=><button key={id} className={tab===id?'active':''} onClick={()=>setTab(id)}><i>{icon}</i>{label}{id==='deliveries'&&orders.length>0&&<b className="nav-count">{orders.length}</b>}</button>)}<div className="profile-mini"><span className="avatar">{session.name?.[0]||'R'}</span><div><b>{session.name||'Delivery partner'}</b><small>{session.userId}</small></div><button aria-label="Sign out" onClick={handleSignOut}>↪</button></div></aside>
    <main className="workspace"><header className="page-header"><div><small className="eyebrow">MINTO / DELIVERY PARTNER</small><h1>{tab==='deliveries'?'A good day starts with a delivery.':tab==='availability'?'Set your own pace.':tab==='earnings'?'Your delivery performance.':'Your partner profile.'}</h1><p>{tab==='deliveries'?'Every careful handoff makes someone’s day easier.':tab==='availability'?'Choose when you are ready to receive delivery assignments.':tab==='earnings'?'Completed order counts and recorded performance.':'Your account, safety and support details.'}</p></div><button className="refresh" disabled={loading||busy} onClick={()=>void load()}>↻ Refresh</button></header>
      {error&&<div className="alert" role="alert">{error}</div>}{notice&&<div className="notice" role="status">✓ {notice}</div>}{locationError&&<div className="alert" role="alert">{locationError}</div>}
      <section className="stats"><article><small>In your queue</small><b>{orders.length}</b><span>Current delivery assignments</span></article><article><small>Completed deliveries</small><b>{overview?.completedOrders??'—'}</b><span>Recorded by Minto</span></article><article className={online?'online-stat':''}><small>Your availability</small><b>{online?'Online':'Offline'}</b><span>{online?'Ready for assignments':'Not receiving new work'}</span></article></section>
      {tab==='deliveries'&&<div className="delivery-columns"><section className="panel"><div className="panel-heading"><div><small className="eyebrow">YOUR NEXT RUN</small><h2>Delivery queue</h2></div><span className="pill">{orders.length} active</span></div>{online&&!orders.some(order=>['Assigned','Accepted','OutForDelivery'].includes(order.status))&&<button className="button-secondary scan-store" onClick={()=>setScanMode('allocation')}>⌗ Scan live store QR for an order</button>}{loading&&!orders.length?<p className="muted">Loading delivery queue…</p>:!orders.length?<div className="empty"><span>☀</span><h3>You’re all caught up</h3><p>Scan the live store QR when you arrive at a store to receive its next eligible order.</p>{!online&&<button className="button-secondary" onClick={()=>setTab('availability')}>Manage availability</button>}</div>:<div className="order-list">{orders.map(order=><button key={order.id} className={`order-row ${selectedId===order.id?'selected':''}`} onClick={()=>setSelectedId(order.id)}><span className="order-icon">{order.status==='OutForDelivery'?'🚲':'📦'}</span><span className="order-meta"><b>#{order.id.slice(-8).toUpperCase()}</b><small>{order.lines.length} items · ₹{order.total.toFixed(0)}</small><small>{order.address}</small></span><span className="status">{order.status.replace(/([a-z])([A-Z])/g,'$1 $2')}</span></button>)}</div>}</section>
        <section className="panel detail-panel">{!selected?<div className="empty"><span>🧭</span><h3>Your next stop starts here</h3><p>Select an order to see its pickup and delivery steps.</p></div>:<><div className="panel-heading"><div><small className="eyebrow">DELIVERY DETAILS</small><h2>Order #{selected.id.slice(-8).toUpperCase()}</h2></div><span className="pill">{selected.status.replace(/([a-z])([A-Z])/g,'$1 $2')}</span></div><div className="destination"><small>DELIVER TO</small><b>⌖ {selected.address}</b><span>{selected.lines.length} items · {selected.paymentMethod} · ₹{selected.total.toFixed(0)}</span></div>{selected.status==='ReadyForPickup'&&<IncomingOrderDialog order={selected} busy={busy} onAccept={()=>void run(()=>api(`/operations/rider/orders/${selected.id}/transition`,{status:'Assigned'}),'Delivery assignment accepted.')} onReject={()=>void rejectAssignment(selected)}/>}{selected.status==='Assigned'&&<div className="next-step"><span>01</span><div><b>Confirm this delivery</b><p>Review the order and accept it to begin your pickup.</p></div><button className="button-primary" disabled={busy} onClick={()=>void run(()=>api(`/operations/rider/orders/${selected.id}/transition`,{status:'Accepted'}),'Order accepted. Head to the store for pickup.')}>Accept delivery</button><button className="button-secondary" disabled={busy} onClick={()=>void rejectAssignment(selected)}>Pass on</button></div>}{selected.status==='Accepted'&&<div className="next-step"><span>02</span><div><b>Verify the package at pickup</b><p>Scan the QR, or ask the store team for the six-digit local pickup code.</p></div><button className="button-primary" disabled={busy} onClick={()=>setScanMode('pickup')}>Scan order pickup QR →</button><label className="pickup-code-entry">Six-digit pickup code<input type="text" inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength={6} value={pickupCode} onChange={event=>setPickupCode(event.target.value.replace(/\D/g,'').slice(0,6))} placeholder="Enter code from store"/></label><button className="button-secondary" disabled={busy||pickupCode.length!==6} onClick={()=>void confirmPickupCode()}>Confirm pickup code</button></div>}{selected.status==='OutForDelivery'&&<div className="next-step"><span>03</span><div><b>Complete the doorstep handoff</b><p>{selected.requiresOpenBoxDelivery?'Open-box order: ask the customer for their delivery OTP.':'Confirm the handoff. No customer OTP is needed for this order.'}</p></div><DeliveryMap address={selected.address} onShare={()=>void share(selected.id)} busy={sharing}/>{selected.requiresOpenBoxDelivery&&<label>Customer delivery OTP<input inputMode="numeric" autoComplete="one-time-code" value={deliveryOtp} onChange={event=>setDeliveryOtp(event.target.value)} placeholder="Enter customer code"/></label>}<button className="button-primary" disabled={busy||(selected.requiresOpenBoxDelivery&&!deliveryOtp.trim())} onClick={()=>void advanceOrder()}>{selected.requiresOpenBoxDelivery?'Verify OTP and finish delivery ✓':'Confirm delivery ✓'}</button></div>}{selected.status!=='ReadyForPickup'&&<div className="items-list"><b>PACKAGE CONTENTS</b>{selected.lines.map(item=><div key={item.productId}><span>{item.productName}</span><b>× {item.quantity}</b></div>)}</div>}</>}</section></div>}
      {tab==='availability'&&<section className="panel availability-panel"><small className="eyebrow">YOUR SHIFT</small><h2>Ready when you are.</h2><p>Your availability is saved to your Minto rider profile. KYC approval is required before going online.</p><OnlineOfflineToggle online={online} disabled={busy||!overview?.rider||overview.rider.kycStatus!=='Approved'} onToggle={()=>void toggleAvailability()}/>{overview?.rider?.kycStatus!=='Approved'&&<p className="hint">KYC status: <b>{overview?.rider?.kycStatus||'Not approved'}</b>. Complete verification with operations before starting a shift.</p>}</section>}
      {tab==='earnings'&&<div className="two-panels"><section className="panel"><small className="eyebrow">DELIVERY RECORD</small><h2>Completed deliveries</h2><b className="big-number">{overview?.completedOrders??'—'}</b><p>Only completed deliveries recorded by the Minto service appear here.</p></section><section className="panel"><small className="eyebrow">PAYOUTS</small><h2>Payout account</h2><p>Payment provider connection is not configured yet. We’ll show payout details here when available.</p></section></div>}
      {tab==='profile'&&<div className="two-panels"><section className="panel"><small className="eyebrow">DELIVERY PARTNER</small><h2>{session.name}</h2><p>{session.userId}</p><p>KYC review: <b>{overview?.rider?.kycStatus||'Not submitted'}</b></p><h3>Verification documents</h3>{overview?.documents.length?overview.documents.map(document=><div className="document-row" key={document.id}>{document.type}<span>{document.status}</span></div>):<p className="muted">No documents have been submitted yet. Document upload needs a secure identity verification provider.</p>}</section><section className="panel"><small className="eyebrow">WE’RE HERE TO HELP</small><h2>Report an issue</h2><p>Tell the operations team about a delivery or safety concern.</p><form onSubmit={reportIssue}><label>What happened?<textarea value={supportText} onChange={event=>setSupportText(event.target.value)} rows={4} required placeholder="Describe the issue"/></label><button className="button-primary" disabled={busy||!supportText.trim()}>Send to support</button></form><button className="signout" onClick={()=>{clearSession();localStorage.removeItem('minto_session');setSession(null);}}>Sign out</button></section></div>}
    </main>{scanMode&&<RiderQrScanner onDetected={handleQrScan} onClose={closeScanner} onDevelopmentCode={scanMode==='allocation'&&import.meta.env.DEV?allocateDevelopmentOrder:undefined}/>} 
  </div>;
}
