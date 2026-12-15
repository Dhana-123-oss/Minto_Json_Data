import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { clearSession, getSession, api } from '../services/api';
import type { RiderOrder, RiderOverview, RiderSession } from '../types';
import { PartnerSignIn } from '../features/authentication/PartnerSignIn';
import { RiderOnboarding } from '../features/onboarding/RiderOnboarding';
import { useLocationTracking } from '../features/location-tracking/hooks/useLocationTracking';
import { RiderDashboard } from '../features/workspace/RiderDashboard';
import { currentLocation } from '../features/location-tracking/services/location.service';

const nextStatus: Record<string, string> = { OutForDelivery: 'Delivered' };

export default function App() {
  const [session, setSession] = useState<RiderSession | null>(() => getSession());
  const [orders, setOrders] = useState<RiderOrder[]>([]);
  const [overview, setOverview] = useState<RiderOverview | null>(null);
  const [workspaceChecked, setWorkspaceChecked] = useState(false);
  const [selectedId, setSelectedId] = useState('');
  const [online, setOnline] = useState(false);
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [authNotice, setAuthNotice] = useState('');
  const [notice, setNotice] = useState('');
  const selected = orders.find(order => order.id === selectedId);
  const { share, sharing, error: locationError } = useLocationTracking(selected?.status === 'OutForDelivery' ? selected.id : undefined);

  const load = useCallback(async (quiet = false) => {
    if (!session) return;
    if (!quiet) setLoading(true);
    try {
      const [queue, workspace] = await Promise.all([
        api<RiderOrder[]>('/operations/rider/queue'),
        api<RiderOverview>('/features/workspace'),
      ]);
      setOrders(queue);
      setOverview(workspace);
      setOnline(!!workspace.rider?.isOnline);
      setSelectedId(current => queue.some(order => order.id === current)
        ? current
        : queue.find(order => order.status === 'OutForDelivery')?.id || queue[0]?.id || '');
      setError('');
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not load your delivery workspace.');
    } finally {
      if (!quiet) { setLoading(false); setWorkspaceChecked(true); }
    }
  }, [session]);

  useEffect(() => {
    void load();
    if (!session) return;
    const timer = window.setInterval(() => void load(true), 15000);
    return () => window.clearInterval(timer);
  }, [load, session]);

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

  async function run(action: () => Promise<unknown>, success: string | ((result: unknown) => string)) {
    if (busy) return;
    setBusy(true);
    setError('');
    setNotice('');
    try { const result = await action(); setNotice(typeof success === 'function' ? success(result) : success); await load(true); }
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
        if (!deliveryOtp.trim()) throw new Error('Enter the customer delivery OTP.');
        await api(`/features/orders/${selected.id}/delivery-proof`, { otp: deliveryOtp.trim() });
      }
      await api(`/operations/rider/orders/${selected.id}/transition`, { status, pickupCode });
      if (status === 'Delivered') setSelectedId('');
    }, status === 'Delivered' ? 'Delivery completed and verified.' : `Order updated to ${status.replace(/([a-z])([A-Z])/g, '$1 $2')}.`);
  }

  async function rejectAssignment(order: RiderOrder) {
    await run(() => api(`/operations/rider/orders/${order.id}/reject`, { reason: 'Declined by delivery partner' }), 'Assignment passed back to the queue.');
  }

  async function confirmPickupCode() {
    if (!selected || !/^\d{6}$/.test(pickupCode.trim())) { setError('Enter the six-digit pickup code from the store.'); return; }
    await run(() => api(`/operations/rider/orders/${selected.id}/pickup-scan`, { pickupCode: pickupCode.trim() }), 'Pickup verified. You’re on your way.');
  }

  async function confirmStoreArrival() {
    if (!selected) return;
    await run(async () => api(`/operations/rider/orders/${selected.id}/arrival-confirmation`, await currentLocation()), 'Store arrival confirmed. The picker can now verify your package handoff.');
  }

  async function allocateDevelopmentOrder(code: string) {
    await run(() => api('/operations/rider/development-allocate', { code }), 'Order assigned. Review the delivery and accept it to start.');
  }

  async function handleQrScan(value: string) {
    const allocation = /^MINTO:ALLOCATE:([0-9a-f-]{36}):([0-9a-f]{48})$/i.exec(value.trim());
    const pickup = /^MINTO:PICKUP:([0-9a-f-]{36}):(\d{6})$/i.exec(value.trim());
    if (allocation) {
      await run(() => api<{ orderAssigned: boolean; store?: { name?: string } }>('/operations/rider/allocate', { storeId: allocation[1], token: allocation[2] }), result => result.orderAssigned ? `Checked in${result.store?.name ? ` at ${result.store.name}` : ''}. An order is assigned; review and accept it to start.` : `Checked in${result.store?.name ? ` at ${result.store.name}` : ''}. No ready orders are waiting; stay online and scan again when the store QR refreshes.`);
      return;
    }
    if (pickup) {
      if (!selected || selected.status !== 'ArrivedAtStore' || selected.id.toLowerCase() !== pickup[1].toLowerCase()) {
        setError('Confirm your arrival at the store before scanning the assigned package.');
        return;
      }
      await run(() => api(`/operations/rider/orders/${selected.id}/pickup-scan`, { pickupCode: pickup[2] }), 'Package verified and collected. Start delivery.');
      return;
    }
    setError('This is not a Minto store allocation or order pickup QR.');
  }

  async function reportIssue(event: FormEvent) {
    event.preventDefault();
    if (!supportText.trim()) return;
    await run(async () => { await api('/features/rider-issues', { orderId: selected?.id || null, type: supportType, description: supportText.trim() }); setSupportText(''); }, supportType === 'Emergency' ? 'Emergency alert sent to Minto operations. Contact local emergency services if you are in immediate danger.' : 'Your issue was sent to the operations team.');
  }

  const [pickupCode, setPickupCode] = useState('');
  const [deliveryOtp, setDeliveryOtp] = useState('');
  const [supportText, setSupportText] = useState('');
  const [supportType, setSupportType] = useState('Support');

  function handleSignIn() { setOverview(null); setOrders([]); setWorkspaceChecked(false); setError(''); setAuthNotice(''); setSession(getSession()); }
  function handleSignOut() { clearSession(); localStorage.removeItem('minto_session'); setSession(null); setOverview(null); setOrders([]); setWorkspaceChecked(false); }

  if (!session) return <PartnerSignIn onSignedIn={handleSignIn} initialMessage={authNotice} />;
  if (!workspaceChecked) return <main className="onboarding-shell"><section className="panel">Checking your rider approval…</section></main>;
  if (overview?.rider?.kycStatus !== 'Approved') return <RiderOnboarding session={session} onSignOut={handleSignOut} onContinueToRiderApp={() => { void load(); }} />;

  return <RiderDashboard
    session={session} orders={orders} overview={overview} selected={selected} selectedId={selectedId}
    setSelectedId={setSelectedId} online={online} loading={loading} busy={busy} error={error} notice={notice}
    locationError={locationError} load={load} onToggleAvailability={() => void toggleAvailability()}
    onAcceptOrder={order => void run(() => api(`/operations/rider/orders/${order.id}/transition`, { status: 'Assigned' }), 'Delivery assignment accepted.')}
    onStartDelivery={order => void run(() => api(`/operations/rider/orders/${order.id}/transition`, { status: 'Accepted' }), 'Order accepted. Head to the store for pickup.')}
    onAdvanceOrder={() => void advanceOrder()} onRejectAssignment={order => void rejectAssignment(order)}
    onConfirmPickup={() => void confirmPickupCode()} onConfirmStoreArrival={() => void confirmStoreArrival()} onAllocateDevelopmentOrder={code => void allocateDevelopmentOrder(code)}
    onQrScan={value => void handleQrScan(value)} onReportIssue={event => void reportIssue(event)}
    onFailDelivery={reason => { if (selected) void run(() => api(`/operations/rider/orders/${selected.id}/transition`, { status: 'FailedDelivery', note: reason }), 'Failed delivery recorded. Return the package to your pickup store.'); }}
    onStartReturn={() => { if (selected) void run(() => api(`/operations/rider/orders/${selected.id}/transition`, { status: 'ReturningToStore' }), 'Return-to-store started. Follow navigation to the pickup store.'); }}
    onConfirmReturn={() => { if (selected) void run(async () => api(`/operations/rider/orders/${selected.id}/return-confirmation`, await currentLocation()), 'Package return confirmed at the store.'); }}
    onSignOut={handleSignOut}
    shareLocation={() => { if (selected) void share(selected.id); }} sharingLocation={sharing}
    pickupCode={pickupCode} deliveryOtp={deliveryOtp} setPickupCode={setPickupCode} setDeliveryOtp={setDeliveryOtp}
    supportText={supportText} setSupportText={setSupportText} supportType={supportType} setSupportType={setSupportType}
  />;
}
