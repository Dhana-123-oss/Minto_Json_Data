import { useCallback, useEffect, useState } from 'react';
import { api } from '../../services/api';

type Rider = { id: string; name: string; phone: string; vehicle: string; kyc: string; status: string; applicationStatus: string };
type RiderReview = { riderId: string; name: string; phone: string; kycStatus: string; application: { fullName: string; dateOfBirth?: string; email?: string; address?: string; city?: string; postalCode?: string; vehicleType?: string; vehicleRegistration?: string; bankAccountHolder?: string; bankAccountLast4?: string; bankIfsc?: string; status: string; submittedAt?: string } | null; documents: { type: string; documentReference: string; status: string; submittedAt?: string }[]; selfieImageData?: string | null };

export function RiderApplications() {
  const [riders, setRiders] = useState<Rider[]>([]);
  const [selected, setSelected] = useState<RiderReview | null>(null);
  const [loading, setLoading] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const load = useCallback(async () => {
    setLoading(true); setError('');
    try { setRiders(await api<Rider[]>('/features/riders')); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not load rider applications.'); }
    finally { setLoading(false); }
  }, []);
  useEffect(() => { void load(); }, [load]);

  async function view(rider: Rider) {
    setBusy(true); setError('');
    try { setSelected(await api<RiderReview>(`/admin/rider-applications/${rider.id}`)); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not load rider details.'); }
    finally { setBusy(false); }
  }

  async function approve(riderId: string) {
    setBusy(true); setError(''); setNotice('');
    try {
      await api(`/features/riders/${riderId}/kyc/review`, { approved: true });
      setSelected(null); setNotice('Rider application approved.'); await load();
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not approve this rider.'); }
    finally { setBusy(false); }
  }

  const application = selected?.application;
  const details: [string, unknown][] = selected && application ? [['Full name', application.fullName || selected.name], ['Phone', selected.phone], ['Date of birth', application.dateOfBirth], ['Email', application.email], ['Address', application.address], ['City', application.city], ['PIN code', application.postalCode], ['Vehicle', application.vehicleType], ['Registration', application.vehicleRegistration], ['Bank account holder', application.bankAccountHolder], ['Bank IFSC', application.bankIfsc], ['Bank account last 4', application.bankAccountLast4], ['Application status', application.status], ['Submitted at', application.submittedAt]] : [];

  return <>
    <section className="content-panel rider-applications-panel">
      <div className="section-heading"><div><small>PEOPLE & APPROVALS</small><h2>Rider applications</h2><p>Review submitted rider details and approve eligible partners.</p></div><button className="outline-button" disabled={loading} onClick={() => void load()}>{loading ? 'Refreshing…' : 'Refresh'}</button></div>
      <p className="api-note">This list is platform-wide. Rider profiles are not currently assigned to a specific branch.</p>
      {error && <p className="error-message" role="alert">{error}</p>}{notice && <p className="success-message" role="status">✓ {notice}</p>}
      {loading && !riders.length ? <p className="empty-note">Loading riders…</p> : !riders.length ? <p className="empty-note">No riders are registered yet.</p> : <div className="rider-application-list">{riders.map(rider => {
        const canApprove = rider.kyc.toLowerCase() === 'pending' && rider.applicationStatus.toLowerCase() === 'submitted';
        return <article className="rider-application-card" key={rider.id}><div className="rider-application-main"><span className="rider-avatar">{rider.name.slice(0, 1).toUpperCase()}</span><div><b>{rider.name}</b><small>{rider.phone} · {rider.vehicle || 'Vehicle not selected'}</small></div></div><div className="rider-application-status"><span className={`review-pill ${rider.kyc.toLowerCase()}`}>KYC · {rider.kyc}</span><span className="review-pill">Application · {rider.applicationStatus}</span></div><div className="rider-application-actions"><button className="outline-button" disabled={busy} onClick={() => void view(rider)}>View details</button>{canApprove && <button className="primary-button" disabled={busy} onClick={() => void approve(rider.id)}>Approve</button>}</div></article>;
      })}</div>}
    </section>
    {selected && <div className="rider-review-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) setSelected(null); }}><section className="rider-review-dialog" role="dialog" aria-modal="true" aria-labelledby="manager-rider-review-title"><header><div><small>RIDER APPLICATION · {selected.kycStatus}</small><h2 id="manager-rider-review-title">{selected.name}</h2></div><button className="review-close" onClick={() => setSelected(null)} aria-label="Close rider details">×</button></header>{!application ? <p>No onboarding application was found.</p> : <><div className="manager-rider-details">{details.map(([label,value]) => <div key={label}><small>{label}</small><b>{value == null || value === '' ? '—' : String(value)}</b></div>)}</div><h3>Verification documents</h3><div className="manager-rider-documents">{selected.documents.map(document => <article key={document.type}><b>{document.type.replace(/([a-z])([A-Z])/g, '$1 $2')}</b><span>{document.status}</span><small>{document.documentReference}</small></article>)}</div>{selected.selfieImageData && <div className="manager-selfie"><h3>Face verification selfie</h3><img src={selected.selfieImageData} alt="Rider submitted verification selfie"/></div>}</>}{application?.status === 'Submitted' && selected.kycStatus.toLowerCase() === 'pending' && <footer><button className="primary-button" disabled={busy} onClick={() => void approve(selected.riderId)}>{busy ? 'Approving…' : 'Approve rider'}</button></footer>}</section></div>}
  </>;
}
