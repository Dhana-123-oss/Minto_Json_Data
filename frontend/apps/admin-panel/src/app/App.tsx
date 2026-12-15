import { useEffect, useMemo, useState } from 'react';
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
import { LoginPage } from '../features/authentication/LoginPage';
import { PermissionRoute } from '../routes/PermissionRoute';
import { api } from '../services/api';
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
                onAction={(action, row) => action === 'refund' ? setModal('refund') : actions.act(action, row)}
                onCreate={type => {
                  if (type === 'city') void actions.createCity();
                  else if (type === 'zone') void actions.openZoneEditor();
                  else setModal(type);
                }}
                onCreateStaff={role => void actions.createStaffMember(role)}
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

        {modal && (
          <EntityFormModal
            type={modal}
            categories={categories}
            onClose={() => setModal('')}
            onSubmit={actions.submitForm}
          />
        )}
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
