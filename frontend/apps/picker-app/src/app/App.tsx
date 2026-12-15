import { lazy, Suspense, useCallback, useState } from 'react';
import { clearSession, getSession } from '../services/api';
import type { PickerSession } from '../types';
import { PickerSignIn } from '../features/authentication/PickerSignIn';
import { OrdersWorkspacePage } from '../features/workspace/pages/OrdersWorkspacePage';
import { ShiftPage } from '../features/workspace/pages/ShiftPage';
import { PerformancePage } from '../features/workspace/pages/PerformancePage';
import { HistoryPage } from '../features/workspace/pages/HistoryPage';
import { ProfilePage } from '../features/workspace/pages/ProfilePage';
import { PickerOverviewStats } from '../features/workspace/components/PickerOverviewStats';
import type { PickerTab } from '../features/workspace/types';
import { usePickerActions } from '../hooks/usePickerActions';
import { usePickerWorkspace } from '../hooks/usePickerWorkspace';

const CameraScanner = lazy(() => import('../features/barcode-scanner/components/CameraScanner').then(module => ({
  default: module.CameraScanner,
})));

const tabLabels: Record<PickerTab, { title: string; description: string }> = {
  orders: {
    title: 'Pick with care. Pack with confidence.',
    description: 'Prepare every order accurately so it reaches the customer just right.',
  },
  shift: {
    title: 'Your store shift. Your workflow.',
    description: 'Choose the store where you are working and check in to begin.',
  },
  performance: {
    title: 'Your work, making a difference.',
    description: 'Your fulfillment record and team support.',
  },
  history: {
    title: 'Your picking history.',
    description: 'Review the orders you have picked and their item details.',
  },
  profile: {
    title: 'Your picker profile.',
    description: 'Your fulfillment record and team support.',
  },
};

const navigation: { id: PickerTab; icon: string; label: string }[] = [
  { id: 'orders', icon: '▣', label: 'Order queue' },
  { id: 'shift', icon: '◷', label: 'Store & shift' },
  { id: 'performance', icon: '↗', label: 'Performance' },
  { id: 'history', icon: '▤', label: 'Picking history' },
  { id: 'profile', icon: '♙', label: 'Support' },
];

export default function App() {
  const [session, setSession] = useState<PickerSession | null>(() => getSession());
  const [tab, setTab] = useState<PickerTab>('orders');
  const [scanItem, setScanItem] = useState<import('../types').PickerItem | null>(null);
  const data = usePickerWorkspace(session);
  const actions = usePickerActions({
    selected: data.selected,
    selectedId: data.selectedId,
    online: data.online,
    storeId: data.storeId,
    items: data.items,
    details: data.details,
    codes: data.codes,
    quantities: data.quantities,
    quality: data.quality,
    packages: data.packages,
    load: data.load,
    loadDetails: data.loadDetails,
    setError: data.setError,
  });

  const onDetected = useCallback((code: string) => {
    if (scanItem) data.setCodes(current => ({ ...current, [scanItem.id]: code }));
  }, [scanItem, data.setCodes]);
  const closeScanner = useCallback(() => setScanItem(null), []);

  if (!session) {
    return <PickerSignIn onSignedIn={() => setSession(getSession())} />;
  }

  const tabContent = tabLabels[tab];

  return (
    <div className="picker-app">
      <aside className="sidebar">
        <div className="brand-mark">m</div>
        <div className="brand-copy"><b>minto</b><small>picker workspace</small></div>
        <p className="side-heading">YOUR SHIFT</p>
        {navigation.map(item => (
          <button key={item.id} className={tab === item.id ? 'active' : ''} onClick={() => setTab(item.id)}>
            <i>{item.icon}</i>
            {item.label}
            {item.id === 'orders' && data.orders.length > 0 && <b className="count">{data.orders.length}</b>}
          </button>
        ))}
        <div className="user-mini">
          <span>{session.name?.[0] || 'P'}</span>
          <div>
            <b>{session.name || 'Picker'}</b>
            <small>{data.stores.find(store => store.id === data.storeId)?.name || 'Store not selected'}</small>
          </div>
          <button aria-label="Sign out" onClick={() => { clearSession(); setSession(null); }}>↪</button>
        </div>
      </aside>

      <main className="main-workspace">
        <header className="main-heading">
          <div>
            <small className="eyebrow">MINTO / PICKER</small>
            <h1>{tabContent.title}</h1>
            <p>{tabContent.description}</p>
          </div>
          <button className="refresh" disabled={data.loading || actions.busy} onClick={() => void data.load()}>↻ Refresh</button>
        </header>

        {data.error && <div className="alert" role="alert">{data.error}</div>}
        {actions.notice && <div className="notice" role="status">✓ {actions.notice}</div>}
        <PickerOverviewStats
          orderCount={data.orders.length}
          workspace={data.workspace}
          online={data.online}
          stores={data.stores}
          activeShift={data.activeShift}
        />

        {tab === 'orders' && (
          <OrdersWorkspacePage
            orders={data.orders}
            availableOrders={data.availableOrders}
            workspace={data.workspace}
            stores={data.stores}
            activeShift={data.activeShift}
            online={data.online}
            selected={data.selected}
            selectedId={data.selectedId}
            onSelectOrder={data.setSelectedId}
            onClaimOrder={actions.claimOrder}
            onRejectOrder={actions.rejectOrder}
            loading={data.loading}
            busy={actions.busy}
            items={data.items}
            details={data.details}
            codes={data.codes}
            quantities={data.quantities}
            quality={data.quality}
            setQuality={data.setQuality}
            packages={data.packages}
            setPackages={data.setPackages}
            products={data.products}
            reports={data.reports}
            onCodeChange={(id, value) => data.setCodes(current => ({ ...current, [id]: value }))}
            onQuantityChange={(id, value) => data.setQuantities(current => ({ ...current, [id]: value }))}
            onVerifyItem={actions.verifyItem}
            onCamera={setScanItem}
            onReportOutOfStock={actions.reportOutOfStock}
            onSuggestReplacement={actions.suggestReplacement}
            onSaveQuality={actions.saveQuality}
            onSavePackages={actions.savePackages}
            onHandover={actions.recordHandover}
            onAdvance={() => void actions.advance()}
          />
        )}

        {tab === 'shift' && (
          <ShiftPage
            stores={data.stores}
            storeId={data.storeId}
            onStoreChange={data.setStoreId}
            online={data.online}
            activeShift={data.activeShift}
            workspace={data.workspace}
            busy={actions.busy}
            onToggleShift={() => void actions.toggleShift()}
          />
        )}
        {tab === 'performance' && <PerformancePage performance={data.performance} />}
        {tab === 'history' && (
          <HistoryPage
            history={data.history}
            historySkip={data.historySkip}
            stores={data.stores}
            loading={data.loading}
            onPageChange={data.setHistorySkip}
          />
        )}
        {tab === 'profile' && (
          <ProfilePage
            session={session}
            stores={data.stores}
            storeId={data.storeId}
            issue={actions.issue}
            onIssueChange={actions.setIssue}
            onIssueSubmit={actions.reportIssue}
            onSignOut={() => { clearSession(); setSession(null); }}
            busy={actions.busy}
          />
        )}
      </main>

      {scanItem && <Suspense fallback={<div className="scanner-backdrop"><section className="scanner-dialog">Opening camera scanner…</section></div>}>
        <CameraScanner onDetected={onDetected} onClose={closeScanner} />
      </Suspense>}
    </div>
  );
}
