import { useCallback, useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { api, clearSession, getSession } from '../services/api';
import { getSelectedStore, setSelectedStore } from '../store/selected-store.store';
import type { ManagerSession, Store, Product, Supplier, PurchaseOrder, Transfer, Shift, Summary, Report } from '../types';
import { ManagerSignIn } from '../features/authentication/ManagerSignIn';
import { Sidebar } from '../components/layout/Sidebar';
import { Header } from '../components/layout/Header';
import { StoreSelector } from '../components/layout/StoreSelector';
import { FormPromptDialog } from '../components/common/FormPromptDialog';
import { useFormPrompt } from '../hooks/useFormPrompt';
import { DashboardPage } from '../features/dashboard/pages/DashboardPage';
import { InventoryPage } from '../features/inventory/pages/InventoryPage';
import { StoreAllocationQr } from '../features/live-orders/components/StoreAllocationQr';
import { RiderApplications } from '../features/riders/RiderApplications';
import { ManagerModulePage } from '../features/operations/ManagerModulePage';
import { SuppliersPage } from '../features/procurement/SuppliersPage';
import { StockTransfersPage } from '../features/inventory/StockTransfersPage';
import { TeamShiftsPage } from '../features/team/TeamShiftsPage';
import { StoreSettingsPage } from '../features/store-settings/StoreSettingsPage';
import '../styles/rider-applications.css';

type Tab = string;

const tabTitles: Record<string, string> = {
  dashboard: 'Store overview', orders: 'Live order board', allocation: 'Rider allocation QR',
  inventory: 'Inventory', suppliers: 'Suppliers & purchase orders', transfers: 'Stock transfers',
  team: 'Team & shifts', riders: 'Rider applications', reports: 'Sales & revenue',
  settings: 'Store settings', handovers: 'Package handovers', partners: 'Delivery partners',
  receiving: 'Stock receiving', alerts: 'Low stock alerts', availability: 'Product availability',
  staff: 'Staff management', shifts: 'Shift management', cancellations: 'Cancellation reports',
  sla: 'SLA monitoring', damaged: 'Damaged products', packing: 'Packing supervision',
  batches: 'Batch & expiry management', pricing: 'Authorized store pricing', capacity: 'Store capacity',
  audit: 'Audit history',
};

const extendedTabs = [
  'handovers', 'partners', 'receiving', 'alerts', 'availability', 'staff', 'shifts', 'reports',
  'cancellations', 'sla', 'damaged', 'packing', 'batches', 'pricing', 'capacity', 'audit',
];

export default function App() {
  const [session, setSession] = useState<ManagerSession | null>(() => getSession());
  const [tab, setTab] = useState<Tab>('dashboard');
  const [stores, setStores] = useState<Store[]>([]);
  const [storeId, setStoreId] = useState(() => session?.storeId || getSelectedStore());
  const [products, setProducts] = useState<Product[]>([]);
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [purchaseOrders, setPurchaseOrders] = useState<PurchaseOrder[]>([]);
  const [transfers, setTransfers] = useState<Transfer[]>([]);
  const [shifts, setShifts] = useState<Shift[]>([]);
  const [summary, setSummary] = useState<Summary | null>(null);
  const [report, setReport] = useState<Report | null>(null);
  const [lowStock, setLowStock] = useState<{ id: string; name: string; available: number }[]>([]);
  const [loading, setLoading] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [storeDraft, setStoreDraft] = useState<Store | null>(null);
  const prompt = useFormPrompt();

  const activeStore = stores.find(store => store.id === storeId);

  const load = useCallback(async (quiet = false) => {
    if (!session) return;
    if (!quiet) setLoading(true);

    try {
      const scope = storeId ? `?storeId=${encodeURIComponent(storeId)}` : '';
      const [storeData, productData, supplierData, purchaseData, transferData, shiftData, summaryData, reportData, alerts] = await Promise.all([
        api<Store[]>('/features/stores'),
        api<Product[]>(`/features/catalog/products${scope}`),
        api<Supplier[]>('/features/suppliers'),
        api<PurchaseOrder[]>('/features/purchase-orders'),
        api<Transfer[]>('/features/stock-transfers'),
        api<Shift[]>(`/features/shifts${scope}`),
        api<Summary>(`/features/dashboard${scope}`),
        api<Report>(`/manager/reports${scope}`),
        api<{ lowStock: { id: string; name: string; available: number }[] }>(`/manager/alerts${scope}`).catch(() => ({ lowStock: [] })),
      ]);

      setStores(storeData);
      setProducts(productData);
      setSuppliers(supplierData);
      setPurchaseOrders(purchaseData);
      setTransfers(transferData);
      setShifts(shiftData);
      setSummary(summaryData);
      setReport(reportData);
      setLowStock(alerts.lowStock);
      setStoreId(current => storeData.some(store => store.id === current) ? current : storeData[0]?.id || '');
      setError('');
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not load store operations.');
    } finally {
      if (!quiet) setLoading(false);
    }
  }, [session, storeId]);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => {
    if (activeStore) {
      setStoreDraft({
        ...activeStore,
        opensAt: activeStore.opensAt.slice(0, 5),
        closesAt: activeStore.closesAt.slice(0, 5),
      });
    }
  }, [storeId, stores]);

  function selectStore(id: string) {
    setStoreId(id);
    setSelectedStore(id);
  }

  async function run(action: () => Promise<unknown>, message: string) {
    if (busy) return;
    setBusy(true);
    setError('');
    setNotice('');
    try {
      await action();
      setNotice(message);
      await load(true);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'The change could not be saved.');
    } finally {
      setBusy(false);
    }
  }

  async function updateStock(id: string, available: number) {
    const reason = await prompt.ask('Reason for this stock adjustment');
    if (!reason?.trim()) return;
    await run(() => api(`/features/catalog/products/${id}/stock`, { available, storeId, reason: reason.trim() }, 'PUT'), 'Branch inventory quantity saved.');
  }

  async function updateLocation(id: string, shelf: string, rack: string) {
    await run(() => api(`/features/inventory/products/${id}/location`, { storeId, shelf, rack }, 'PUT'), 'Shelf and rack location saved.');
  }

  async function createProduct(body: { name: string; category: string; price: number; stock: number }) {
    await run(() => api('/features/catalog/products', { ...body, isActive: true, storeId }), 'Product added to this branch inventory.');
  }

  async function addSupplier(name: string, contact: string) {
    await run(() => api('/features/suppliers', { name, contact }), 'Supplier added.');
  }

  async function createPurchaseOrder(supplierId: string, productId: string, quantity: number) {
    if (!storeId) return;
    await run(() => api('/features/purchase-orders', { supplierId, storeId, lines: [{ productId, quantity }] }), 'Purchase order created.');
  }

  async function createTransfer(fromStoreId: string, toStoreId: string, productId: string, quantity: number) {
    await run(() => api('/features/stock-transfers', { fromStoreId, toStoreId, productId, quantity }), 'Stock transfer requested.');
  }

  async function transferAction(id: string, action: 'dispatch' | 'receive' | 'reject') {
    const reason = action === 'reject' ? await prompt.ask('Enter rejection reason') : null;
    if (action === 'reject' && !reason?.trim()) return;
    const body = action === 'reject' ? { storeId, reason: reason!.trim() } : {};
    await run(() => api(`/manager/transfers/${id}/${action}`, body), 'Stock transfer lifecycle updated.');
  }

  async function updateAttendance(shift: Shift) {
    const status = shift.status === 'CheckedIn' ? 'CheckedOut' : 'CheckedIn';
    await run(() => api(`/features/shifts/${shift.id}/attendance`, { status }), 'Attendance updated.');
  }

  async function saveStore(event: FormEvent) {
    event.preventDefault();
    if (!storeDraft) return;
    await run(() => api(`/features/stores/${storeDraft.id}`, storeDraft, 'PUT'), 'Branch settings saved.');
  }

  if (!session) return <ManagerSignIn onSignedIn={() => setSession(getSession())} />;

  return (
    <div className="manager-app">
      <Sidebar
        active={tab}
        onNavigate={value => setTab(value as Tab)}
        storeName={activeStore?.name || ''}
        manager={session.name}
        onSignOut={() => { clearSession(); setSession(null); }}
      />
      <main className="main-area">
        <Header title={tabTitles[tab]} storeName={activeStore?.name || 'Select a branch'} onRefresh={() => void load()} busy={loading || busy} />
        <div className="toolbar-row">
          <StoreSelector stores={stores} value={storeId} onChange={selectStore} />
          <span className="branch-status"><i className={activeStore?.isOpen ? 'open' : ''} />{activeStore?.isOpen ? 'Branch open' : 'Branch closed'}</span>
        </div>
        {error && <div className="alert" role="alert">{error}</div>}
        {notice && <div className="notice" role="status">✓ {notice}</div>}

        {loading && !stores.length ? <p className="loading-note">Loading branch data…</p> : (
          <>
            {tab === 'dashboard' && <>
              <DashboardPage summary={summary} report={report} lowStock={lowStock} onInventory={() => setTab('inventory')} onOrders={() => setTab('orders')} />
              <p className="scope-note">Order, stock, partner, and sales metrics reflect the selected branch.</p>
            </>}
            {tab === 'orders' && <ManagerModulePage module="orders" storeId={storeId} stores={stores} products={products} purchaseOrders={purchaseOrders} shifts={shifts} onRefresh={() => void load(true)} />}
            {tab === 'allocation' && <StoreAllocationQr storeId={storeId} storeName={activeStore?.name || ''} isOpen={!!activeStore?.isOpen} />}
            {tab === 'inventory' && <InventoryPage products={products} storeId={storeId} onStock={updateStock} onLocation={updateLocation} onCreate={createProduct} loading={busy} />}
            {tab === 'suppliers' && <SuppliersPage suppliers={suppliers} purchaseOrders={purchaseOrders} stores={stores} products={products} busy={busy} storeId={storeId} onAddSupplier={addSupplier} onCreatePurchaseOrder={createPurchaseOrder} />}
            {tab === 'transfers' && <StockTransfersPage transfers={transfers} stores={stores} products={products} busy={busy} onCreate={createTransfer} onAction={transferAction} />}
            {tab === 'team' && <TeamShiftsPage shifts={shifts} stores={stores} busy={busy} onAttendance={updateAttendance} />}
            {tab === 'riders' && <RiderApplications />}
            {extendedTabs.includes(tab) && <ManagerModulePage module={tab} storeId={storeId} stores={stores} products={products} purchaseOrders={purchaseOrders} shifts={shifts} onRefresh={() => void load(true)} />}
            {tab === 'settings' && <StoreSettingsPage store={storeDraft} busy={busy} onChange={setStoreDraft} onSave={saveStore} />}
          </>
        )}
      </main>

      {prompt.request && (
        <FormPromptDialog
          request={prompt.request}
          onClose={() => prompt.finish(null)}
          onSubmit={value => prompt.finish(value)}
          onChange={prompt.update}
        />
      )}
    </div>
  );
}
