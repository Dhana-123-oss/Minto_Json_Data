import { useState } from 'react';
import type { FormEvent } from 'react';
import type { RiderOrder } from '../../types';
import { RiderQrScanner } from '../order-assignment/components/RiderQrScanner';
import { RiderOverviewStats } from './components/RiderOverviewStats';
import { RiderPageHeader } from './components/RiderPageHeader';
import { AvailabilityPage } from './pages/AvailabilityPage';
import { DeliveriesPage } from './pages/DeliveriesPage';
import { EarningsPage } from './pages/EarningsPage';
import { IncentivesPage } from './pages/IncentivesPage';
import { DeliveryHistoryPage } from './pages/DeliveryHistoryPage';
import { RatingsPage } from './pages/RatingsPage';
import { ProfilePage } from './pages/ProfilePage';
import type { RiderTab, RiderWorkspaceData } from './types';

type Props = RiderWorkspaceData & {
  onToggleAvailability: () => void;
  onAcceptOrder: (order: RiderOrder) => void;
  onStartDelivery: (order: RiderOrder) => void;
  onAdvanceOrder: () => void;
  onRejectAssignment: (order: RiderOrder) => void;
  onConfirmPickup: () => void;
  onConfirmStoreArrival: () => void;
  onAllocateDevelopmentOrder: (code: string) => void;
  onQrScan: (value: string) => void;
  onReportIssue: (event: FormEvent) => void;
  onFailDelivery: (reason: string) => void;
  onStartReturn: () => void;
  onConfirmReturn: () => void;
  onSignOut: () => void;
  shareLocation: () => void;
  sharingLocation: boolean;
  pickupCode: string;
  deliveryOtp: string;
  setPickupCode: (value: string) => void;
  setDeliveryOtp: (value: string) => void;
  supportText: string;
  setSupportText: (value: string) => void;
  supportType: string;
  setSupportType: (value: string) => void;
};

const navigation: { id: RiderTab; icon: string; label: string }[] = [
  { id: 'deliveries', icon: '▣', label: 'Deliveries' },
  { id: 'availability', icon: '◷', label: 'Availability' },
  { id: 'earnings', icon: '₹', label: 'Earnings' },
  { id: 'incentives', icon: '★', label: 'Gigs & incentives' },
  { id: 'history', icon: '↻', label: 'Delivery history' },
  { id: 'ratings', icon: '☆', label: 'Ratings' },
  { id: 'profile', icon: '♙', label: 'Profile & support' },
];

export function RiderDashboard(props: Props) {
  const [tab, setTab] = useState<RiderTab>(() => new URLSearchParams(window.location.search).has('payout_onboarding') ? 'earnings' : 'deliveries');
  const [scanMode, setScanMode] = useState<'allocation' | 'pickup' | null>(null);
  const { pickupCode, deliveryOtp, setPickupCode, setDeliveryOtp, supportText, setSupportText } = props;
  const { session, orders, overview, selected, selectedId, setSelectedId, online, loading, busy, error,
    notice, locationError, load, onToggleAvailability, onStartDelivery, onAdvanceOrder, onRejectAssignment, onConfirmPickup,
    onAllocateDevelopmentOrder, onQrScan, onReportIssue, onSignOut, shareLocation, sharingLocation } = props;

  function changeOrder(id: string) { setPickupCode(''); setDeliveryOtp(''); setSelectedId(id); }
  function detectQr(value: string) { setScanMode(null); onQrScan(value); }

  return <div className="rider-app">
    <aside className="sidebar">
      <div className="logo"><span>m</span><b>minto<small>delivery partner</small></b></div>
      <p className="sidebar-label">YOUR WORKSPACE</p>
      {navigation.map(item => <button key={item.id} className={tab === item.id ? 'active' : ''} onClick={() => setTab(item.id)}><i>{item.icon}</i>{item.label}{item.id === 'deliveries' && orders.length > 0 && <b className="nav-count">{orders.length}</b>}</button>)}
      <div className="profile-mini"><span className="avatar">{session.name?.[0] || 'R'}</span><div><b>{session.name || 'Delivery partner'}</b><small>{session.userId}</small></div><button aria-label="Sign out" onClick={onSignOut}>↪</button></div>
    </aside>
    <main className="workspace">
      <RiderPageHeader tab={tab} loading={loading} busy={busy} onRefresh={() => void load()} />
      {error && <div className="alert" role="alert">{error}</div>}{notice && <div className="notice" role="status">✓ {notice}</div>}{locationError && <div className="alert" role="alert">{locationError}</div>}
      <RiderOverviewStats orders={orders} overview={overview} online={online} />
        {tab === 'deliveries' && <DeliveriesPage {...props} setSelectedId={changeOrder} pickupCode={pickupCode} deliveryOtp={deliveryOtp} setPickupCode={setPickupCode} setDeliveryOtp={setDeliveryOtp} onScan={setScanMode} onAcceptAssignment={props.onAcceptOrder} onStartDelivery={onStartDelivery} onReject={onRejectAssignment} onConfirmPickup={onConfirmPickup} onConfirmStoreArrival={props.onConfirmStoreArrival} onFinishDelivery={onAdvanceOrder} onShareLocation={shareLocation} sharingLocation={sharingLocation} onFailDelivery={props.onFailDelivery} onStartReturn={props.onStartReturn} onConfirmReturn={props.onConfirmReturn} onManageAvailability={() => setTab('availability')} />}
      {tab === 'availability' && <AvailabilityPage overview={overview} online={online} busy={busy} onToggle={onToggleAvailability} />}
      {tab === 'earnings' && <EarningsPage overview={overview} />}
      {tab === 'incentives' && <IncentivesPage />}
      {tab === 'history' && <DeliveryHistoryPage />}
      {tab === 'ratings' && <RatingsPage />}
      {tab === 'profile' && <ProfilePage session={session} overview={overview} supportText={supportText} setSupportText={setSupportText} supportType={props.supportType} setSupportType={props.setSupportType} notice={notice} busy={busy} onSubmit={onReportIssue} onSignOut={onSignOut} />}
    </main>
    {scanMode && <RiderQrScanner onDetected={detectQr} onClose={() => setScanMode(null)} onDevelopmentCode={scanMode === 'allocation' && import.meta.env.DEV ? onAllocateDevelopmentOrder : undefined} />}
  </div>;
}
