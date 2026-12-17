import { useEffect, useMemo, useState } from 'react';
import type { FormEvent } from 'react';
import { Check, X } from 'lucide-react';
import { AdminLayout } from '../layouts/AdminLayout';
import { AuthLayout } from '../layouts/AuthLayout';
import { Header } from '../components/layout/Header';
import { Sidebar } from '../components/layout/Sidebar';
import { Breadcrumb } from '../components/layout/Breadcrumb';
import { AdminInputDialog } from '../features/admin-panels/AdminInputDialog';
import { AdminDashboard } from '../features/dashboard/AdminDashboard';
import { Section } from '../features/admin-panels/AdminSection';
import { EntityFormModal } from '../features/admin-panels/EntityFormModal';
import { RiderReviewModal } from '../features/user-management/RiderReviewModal';
import { ServiceZoneModal } from '../features/geography/ServiceZoneModal';
import { CustomerWorkspaceModal } from '../features/customer-support/CustomerWorkspaceModal';
import { DarkStoreFormModal } from '../features/admin-panels/DarkStoreFormModal';
import { StaffFormModal } from '../features/admin-panels/StaffFormModal';
import { StaffReassignModal } from '../features/admin-panels/StaffReassignModal';
import { PickerIncentiveModal } from '../features/admin-panels/PickerIncentiveModal';
import { SkuFormModal } from '../features/admin-panels/SkuFormModal';
import { CityFormModal } from '../features/admin-panels/CityFormModal';
import { LoginPage } from '../features/authentication/LoginPage';
import { PermissionRoute } from '../routes/PermissionRoute';
import { api, json } from '../services/api';
import type { Row, Session, Summary } from '../types';
import type { Category, GeographyDraft, Report, RiderReview } from '../types/admin';
import { unwrap } from './adminConfig';
import { useAdminActions } from './useAdminActions';
import { useAdminData } from './useAdminData';
import { useAdminPrompt } from './useAdminPrompt';
import '../styles/rider-review.css';

export function App() {
  const [session, setSession] = useState<Session | null>(() => {
    try {
      const stored = JSON.parse(
        localStorage.getItem('minto_admin_session') || localStorage.getItem('minto_session') || 'null',
      ) as Session | null;
      return stored?.accessToken && stored.role?.toLowerCase() === 'admin' ? stored : null;
    } catch {
      return null;
    }
  });

  const [active, setActive] = useState('dashboard');
  const [rows, setRows] = useState<Row[]>([]);
  const [categories, setCategories] = useState<Category[]>([]);
  const [summary, setSummary] = useState<Summary | null>(null);
  const [report, setReport] = useState<Report | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [query, setQuery] = useState('');
  const [mobileNav, setMobileNav] = useState(false);
  const [modal, setModal] = useState('');
  const [riderReview, setRiderReview] = useState<RiderReview | null>(null);
  const [zoneEditor, setZoneEditor] = useState<GeographyDraft | null>(null);
  const [customerWorkspace, setCustomerWorkspace] = useState<Row | null>(null);
  const [darkStoreDraft, setDarkStoreDraft] = useState<Row | null>(null);
  const [darkStoreSaving, setDarkStoreSaving] = useState(false);
  const [darkStoreManagers, setDarkStoreManagers] = useState<Row[]>([]);
  const [darkStoreManagersLoading, setDarkStoreManagersLoading] = useState(false);
  const [staffRole, setStaffRole] = useState<'Picker' | 'Manager'>('Manager');
  const [staffSaving, setStaffSaving] = useState(false);
  const [staffStores, setStaffStores] = useState<Row[]>([]);
  const [staffStoresLoading, setStaffStoresLoading] = useState(false);
  const [staffReassignDraft, setStaffReassignDraft] = useState<Row | null>(null);
  const [incentiveDraft, setIncentiveDraft] = useState<Row | null>(null);
  const [incentiveSaving, setIncentiveSaving] = useState(false);
  const [skuDraft, setSkuDraft] = useState<Row | null>(null);
  const [skuSaving, setSkuSaving] = useState(false);
  const [citySaving, setCitySaving] = useState(false);
  const { dialog, askInput, askConfirm, finish, updateValue } = useAdminPrompt();
  const token = session?.accessToken;

  const loadSection = useAdminData({
    active,
    token,
    setRows,
    setCategories,
    setSummary,
    setReport,
    setLoading,
    setError,
  });

  useEffect(() => {
    void loadSection();
  }, [loadSection]);

  useEffect(() => {
    if (!notice) return;
    const timeout = window.setTimeout(() => setNotice(''), 4500);
    return () => window.clearTimeout(timeout);
  }, [notice]);

  function signIn(value: Session) {
    setSession(value);
    localStorage.setItem('minto_admin_session', JSON.stringify(value));
    localStorage.setItem('minto_session', JSON.stringify(value));
  }

  function signOut() {
    localStorage.removeItem('minto_admin_session');
    localStorage.removeItem('minto_session');
    setSession(null);
    setRows([]);
  }

  async function openDarkStoreForm(row: Row) {
    setDarkStoreDraft(row);
    setDarkStoreManagersLoading(true);
    try {
      const staff = unwrap(await api<unknown>('/admin/central/staff', {}, token));
      setDarkStoreManagers(staff.filter(person => String(person.role || '').toLowerCase().includes('manager') || String(person.role || '').toLowerCase().includes('supervisor')));
    } catch (err) {
      setDarkStoreManagers([]);
      setNotice((err as Error).message || 'Manager list could not be loaded.');
    } finally {
      setDarkStoreManagersLoading(false);
    }
  }

  async function saveDarkStore(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !darkStoreDraft?.id) return;
    const data = new FormData(event.currentTarget);
    setDarkStoreSaving(true);
    try {
      await api(`/admin/central/stores/${darkStoreDraft.id}/dark-operations`, json('PUT', {
        enabled: true,
        isOpen: data.get('isOpen') === 'on',
        orderCapacity: Number(data.get('orderCapacity')),
        opensAt: data.get('opensAt'),
        closesAt: data.get('closesAt'),
        deliveryRadiusKm: Number(data.get('deliveryRadiusKm')),
        managerId: String(data.get('managerId') || '').trim() || null,
      }), token);
      setDarkStoreDraft(null);
      setNotice('Dark store created and operations saved.');
      await loadSection();
    } catch (err) {
      setNotice((err as Error).message || 'Dark store could not be created.');
    } finally {
      setDarkStoreSaving(false);
    }
  }

  async function createStaff(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token) return;
    const data = new FormData(event.currentTarget);
    setStaffSaving(true);
    try {
      await api(`/admin/central/staff/${staffRole === 'Picker' ? 'pickers' : 'managers'}`, json('POST', { name: data.get('name'), email: data.get('email'), storeId: data.get('storeId'), password: data.get('password') }), token);
      setModal(''); setNotice(`${staffRole} account created.`); await loadSection();
    } catch (err) { setNotice((err as Error).message || `${staffRole} account could not be created.`); }
    finally { setStaffSaving(false); }
  }

  async function openStaffForm(role: 'Picker' | 'Manager') {
    setStaffRole(role); setModal('staff'); setStaffStoresLoading(true);
    try { setStaffStores(unwrap(await api<unknown>('/features/stores', {}, token))); }
    catch (err) { setStaffStores([]); setNotice((err as Error).message || 'Stores could not be loaded.'); }
    finally { setStaffStoresLoading(false); }
  }

  async function openStaffReassign(row: Row) {
    setStaffReassignDraft(row); setStaffStoresLoading(true);
    try { setStaffStores(unwrap(await api<unknown>('/features/stores', {}, token))); }
    catch (err) { setStaffStores([]); setNotice((err as Error).message || 'Stores could not be loaded.'); }
    finally { setStaffStoresLoading(false); }
  }

  async function saveStaffReassign(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !staffReassignDraft?.id) return;
    const storeId = new FormData(event.currentTarget).get('storeId');
    try {
      await api(`/admin/central/staff/${staffReassignDraft.id}/assignment`, json('PUT', { storeId }), token);
      setStaffReassignDraft(null); setNotice('Staff store assignment updated.'); await loadSection();
    } catch (err) { setNotice((err as Error).message || 'Staff assignment could not be updated.'); }
  }

  async function savePickerIncentive(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !incentiveDraft) return;
    const data = new FormData(event.currentTarget);
    setIncentiveSaving(true);
    try {
      await api(`/features/performance/${encodeURIComponent(String(incentiveDraft.staffId))}/incentives`, json('PUT', { period: `${String(data.get('period'))}-01`, amount: Number(data.get('amount')), note: data.get('note') }), token);
      setIncentiveDraft(null); setNotice('Picker incentive saved.'); await loadSection();
    } catch (err) { setNotice((err as Error).message || 'Picker incentive could not be saved.'); }
    finally { setIncentiveSaving(false); }
  }

  async function saveSku(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !skuDraft) return;
    const skuCode = String(new FormData(event.currentTarget).get('skuCode') || '').trim();
    setSkuSaving(true);
    try {
      await api(`/admin/central/skus/${skuDraft.productId}`, json('PUT', { skuCode: skuCode || null }), token);
      setSkuDraft(null); setNotice('Global SKU saved.'); await loadSection();
    } catch (err) { setNotice((err as Error).message || 'SKU could not be saved.'); }
    finally { setSkuSaving(false); }
  }

  async function createCity(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token) return;
    const data = new FormData(event.currentTarget);
    setCitySaving(true);
    try {
      await api('/admin/central/cities', json('POST', { name: String(data.get('name')).trim(), code: String(data.get('code')).trim().toUpperCase(), timeZoneId: String(data.get('timeZoneId')).trim(), isActive: true }), token);
      setModal(''); setNotice('City created.'); await loadSection();
    } catch (err) { setNotice((err as Error).message || 'City could not be created.'); }
    finally { setCitySaving(false); }
  }

  const actions = useAdminActions({
    token,
    modal,
    categories,
    askInput,
    askConfirm,
    loadSection,
    setRows,
    setLoading,
    setError,
    setNotice,
    setModal,
    setRiderReview,
    setZoneEditor,
    setCustomerWorkspace,
  });

  const filteredRows = useMemo(() => {
    const term = query.trim().toLowerCase();
    if (!term) return rows;
    return rows.filter(row => (JSON.stringify(row) || '').toLowerCase().includes(term));
  }, [rows, query]);

  if (!session) {
    return (
      <AuthLayout>
        <LoginPage onLogin={signIn} />
      </AuthLayout>
    );
  }

  return (
    <PermissionRoute session={session}>
      <AdminLayout>
        <Sidebar
          active={active}
          onChange={id => {
            setActive(id);
            setQuery('');
          }}
          open={mobileNav}
          onClose={() => setMobileNav(false)}
        />

        <div className="main-column">
          <Header session={session} onMenu={() => setMobileNav(true)} onSignOut={signOut} />
          <main className="content">
            <Breadcrumb active={active} />
            {active === 'dashboard' ? (
              <AdminDashboard
                summary={summary}
                report={report}
                loading={loading}
                error={error}
                onRefresh={loadSection}
                onNavigate={setActive}
              />
            ) : (
              <Section
                active={active}
                rows={filteredRows}
                loading={loading}
                error={error}
                query={query}
                setQuery={setQuery}
                onRefresh={loadSection}
                onAction={(action, row) => action === 'refund' ? setModal('refund') : action === 'toggle dark store' && row.isDarkStore !== true ? void openDarkStoreForm(row) : action === 'reassign staff' ? void openStaffReassign(row) : action === 'set picker incentive' ? setIncentiveDraft(row) : action === 'set sku' ? setSkuDraft(row) : actions.act(action, row)}
                onCreate={type => {
                  if (type === 'city') setModal('city');
                  else if (type === 'zone') void actions.openZoneEditor();
                  else setModal(type);
                }}
                onCreateStaff={role => void openStaffForm(role)}
                onOnboardPayout={() => void actions.onboardPayee()}
                onApplyAnalytics={actions.applyAnalytics}
                onCreateNotification={actions.createNotification}
                onCreateBanner={actions.createBanner}
                onCreateCampaign={actions.createCampaign}
                onCreateRiderOffer={actions.createRiderOffer}
                onCreatePayout={actions.createPayout}
              />
            )}
          </main>

          <footer className="page-footer">
            <span>MINTO CENTRAL ADMIN</span>
            <span>Operations console · Port 5177</span>
          </footer>
        </div>

        {notice && (
          <div className="toast" role="status">
            <Check size={16} />
            {notice}
            <button onClick={() => setNotice('')} aria-label="Dismiss">
              <X size={15} />
            </button>
          </div>
        )}

        {modal && !['staff', 'city'].includes(modal) && (
          <EntityFormModal
            type={modal}
            categories={categories}
            onClose={() => setModal('')}
            onSubmit={actions.submitForm}
          />
        )}
        {modal === 'staff' && <StaffFormModal role={staffRole} stores={staffStores} storesLoading={staffStoresLoading} busy={staffSaving} onClose={() => setModal('')} onSubmit={createStaff} />}
        {modal === 'city' && <CityFormModal busy={citySaving} onClose={() => setModal('')} onSubmit={createCity} />}
        {staffReassignDraft && <StaffReassignModal staff={staffReassignDraft} stores={staffStores} storesLoading={staffStoresLoading} busy={false} onClose={() => setStaffReassignDraft(null)} onSubmit={saveStaffReassign} />}
        {incentiveDraft && <PickerIncentiveModal staff={incentiveDraft} busy={incentiveSaving} onClose={() => setIncentiveDraft(null)} onSubmit={savePickerIncentive} />}
        {skuDraft && <SkuFormModal product={skuDraft} busy={skuSaving} onClose={() => setSkuDraft(null)} onSubmit={saveSku} />}
        {riderReview && (
          <RiderReviewModal
            review={riderReview}
            token={token}
            onClose={() => setRiderReview(null)}
            onAction={action => void actions.act(action, { id: riderReview.riderId })}
          />
        )}
        {zoneEditor && (
          <ServiceZoneModal
            draft={zoneEditor}
            onClose={() => setZoneEditor(null)}
            onSave={actions.saveZone}
          />
        )}
        {customerWorkspace && (
          <CustomerWorkspaceModal
            workspace={customerWorkspace}
            onClose={() => setCustomerWorkspace(null)}
          />
        )}
        {darkStoreDraft && <DarkStoreFormModal store={darkStoreDraft} managers={darkStoreManagers} managersLoading={darkStoreManagersLoading} busy={darkStoreSaving} onClose={() => setDarkStoreDraft(null)} onSubmit={saveDarkStore} />}
        {dialog && (
          <AdminInputDialog
            dialog={dialog}
            onClose={() => finish(null)}
            onSubmit={value => finish(value)}
            onValueChange={updateValue}
          />
        )}
      </AdminLayout>
    </PermissionRoute>
  );
}
