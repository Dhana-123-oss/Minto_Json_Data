import { useCallback, useEffect, useState, type ChangeEvent, type FormEvent } from 'react';
import { api, clearSession } from '../../services/api';
import type { RiderSession } from '../../types';

type Application = {
  riderId: string; fullName: string; dateOfBirth?: string; email?: string; address?: string; city?: string; postalCode?: string;
  vehicleType?: string; vehicleRegistration?: string; bankAccountHolder?: string; bankAccountLast4?: string; bankIfsc?: string;
  status: string; submittedAt?: string; kycStatus: string; documents: Record<string, string>;
};
const documents = [
  ['Aadhaar', 'Aadhaar verification', 'Enter the verification provider reference or the last four digits only. Do not enter your full Aadhaar number.'],
  ['PAN', 'PAN verification', 'Enter the verification provider reference or PAN last four characters.'],
  ['DrivingLicence', 'Driving licence verification', 'Enter the verification provider reference or licence last four characters.'],
  ['VehicleRegistration', 'Vehicle verification (RC)', 'Enter the verification provider reference or vehicle registration number.'],
] as const;
export function RiderOnboarding({ session, onSignOut, onContinueToRiderApp }: { session: RiderSession; onSignOut: () => void; onContinueToRiderApp: () => void }) {
  const [application, setApplication] = useState<Application | null>(null);
  const [refs, setRefs] = useState<Record<string, string>>({});
  const [bank, setBank] = useState({ accountHolder: '', accountNumber: '', ifsc: '' });
  const [vehicleType, setVehicleType] = useState('');
  const [activeStep, setActiveStep] = useState(0);
  const [selfie, setSelfie] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const refresh = useCallback(async () => {
    const result = await api<Application>('/rider-application');
    setApplication(result);
  }, []);
  useEffect(() => { void refresh().catch(cause => setError(cause instanceof Error ? cause.message : 'Could not load your application.')); }, [refresh]);
  useEffect(() => { if (application) setVehicleType(application.vehicleType || ''); }, [application?.vehicleType]);
  useEffect(() => {
    if (application?.status !== 'Submitted') return;
    const timer = window.setInterval(() => { void refresh().catch(() => undefined); }, 30000);
    return () => window.clearInterval(timer);
  }, [application?.status, refresh]);

  async function action(work: () => Promise<unknown>, message: string): Promise<boolean> {
    setBusy(true); setError(''); setNotice('');
    try { await work(); await refresh(); setNotice(message); return true; }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not save your application.'); return false; }
    finally { setBusy(false); }
  }

  async function savePersonal(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); const form = new FormData(event.currentTarget);
    await action(() => api('/rider-application/personal', {
        fullName: form.get('fullName'), dateOfBirth: form.get('dateOfBirth'), email: form.get('email') || null,
      address: form.get('address'), city: form.get('city'), postalCode: form.get('postalCode'),
    }, 'PUT'), 'Personal details saved.');
  }

  async function saveVehicle(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); const form = new FormData(event.currentTarget);
    const selectedType = String(form.get('vehicleType') || '');
    await action(() => api('/rider-application/vehicle', { vehicleType: selectedType, registration: selectedType === 'Bicycle' ? '' : form.get('registration') }, 'PUT'), 'Vehicle details saved.');
  }

  async function saveBank(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); if (await action(() => api('/rider-application/bank', bank, 'PUT'), 'Bank account saved securely.')) setBank(current => ({ ...current, accountNumber: '' }));
  }

  async function saveReference(type: string) {
    const reference = refs[type]?.trim(); if (!reference) { setError('Enter a verification reference before saving.'); return; }
    await action(() => api(`/rider-application/documents/${type}`, { reference }, 'PUT'), `${type} reference saved for review.`);
    setRefs(current => ({ ...current, [type]: '' }));
  }

  async function uploadDocument(type: string, file: File) {
    if (!['image/jpeg', 'image/png', 'application/pdf'].includes(file.type) || file.size > 5 * 1024 * 1024) {
      setError('Choose a JPEG, PNG, or PDF smaller than 5 MB.'); return;
    }
    const reader = new FileReader();
    reader.onload = () => {
      void action(() => api(`/rider-application/documents/${type}/upload`, { fileName: file.name, contentType: file.type, fileData: String(reader.result) }), `${type} document uploaded for manual review.`);
    };
    reader.onerror = () => setError('The selected document could not be read.');
    reader.readAsDataURL(file);
  }

  async function saveSelfie(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]; if (!file) return;
    if (!['image/jpeg', 'image/png'].includes(file.type) || file.size > 5 * 1024 * 1024) { setError('Choose a JPEG or PNG selfie smaller than 5 MB.'); return; }
    const reader = new FileReader();
    reader.onload = () => { const imageData = String(reader.result); setSelfie(true); void action(() => api('/rider-application/face-selfie', { imageData }, 'PUT'), 'Selfie captured and submitted for review.'); };
    reader.onerror = () => setError('Could not read the selfie image.'); reader.readAsDataURL(file);
  }

  const needsVehicleDocuments = vehicleType.toLowerCase() !== 'bicycle';
  const applicationNeedsVehicleDocuments = !!application?.vehicleType && application.vehicleType.toLowerCase() !== 'bicycle';
  const requiredDocumentTypes = ['Aadhaar', 'PAN', 'Face', ...(applicationNeedsVehicleDocuments ? ['DrivingLicence', 'VehicleRegistration'] : [])];
  const missingRequirements = [
    ...(!application?.fullName ? ['Full legal name'] : []),
    ...(!application?.dateOfBirth ? ['Date of birth'] : []),
    ...(!application?.address ? ['Current address'] : []),
    ...(!application?.city ? ['City'] : []),
    ...(!application?.postalCode ? ['6-digit PIN code'] : []),
    ...(!application?.vehicleType ? ['Vehicle selection'] : []),
    ...(applicationNeedsVehicleDocuments && !application?.vehicleRegistration ? ['Vehicle registration number'] : []),
    ...(!application?.bankAccountLast4 ? ['Bank account'] : []),
    ...(!application?.bankAccountHolder ? ['Bank account holder name'] : []),
    ...(!application?.bankIfsc ? ['IFSC code'] : []),
    ...requiredDocumentTypes.filter(type => !application?.documents?.[type] || application.documents[type] === 'Missing').map(type => ({ Aadhaar: 'Aadhaar verification', PAN: 'PAN verification', Face: 'Face selfie verification', DrivingLicence: 'Driving licence verification', VehicleRegistration: 'Vehicle RC verification' }[type] || type)),
  ];
  const canSubmit = missingRequirements.length === 0;
  const stepNames = ['Personal details', 'Vehicle', 'Identity checks', 'Bank details', 'Review'];
  const stepCompleted = [
    !!application?.fullName && !!application.dateOfBirth && !!application.address && !!application.city && /^\d{6}$/.test(application.postalCode || ''),
    !!application?.vehicleType && (!applicationNeedsVehicleDocuments || !!application.vehicleRegistration),
    requiredDocumentTypes.every(type => !!application?.documents?.[type] && application.documents[type] !== 'Missing'),
    !!application?.bankAccountHolder && !!application.bankAccountLast4 && !!application.bankIfsc,
    canSubmit,
  ];
  function goToStep(step: number) { setActiveStep(Math.max(0, Math.min(4, step))); window.scrollTo({ top: 0, behavior: 'smooth' }); }
  const stepNavigation = (step: number) => <div className="step-navigation">{step > 0 && <button type="button" className="button-secondary" onClick={() => goToStep(step - 1)}>← Back</button>}<span>Step {step + 1} of 5</span>{step < 4 && <button type="button" className="button-primary" onClick={() => goToStep(step + 1)}>Continue →</button>}</div>;
  if (!application) return <main className="onboarding-shell"><section className="panel">
    {error ? <><small className="eyebrow">DELIVERY PARTNER APPLICATION</small><h1>We couldn’t load your application.</h1><div className="alert" role="alert">{error}</div><div className="step-navigation"><button type="button" className="button-secondary" onClick={() => { setError(''); void refresh().catch(cause => setError(cause instanceof Error ? cause.message : 'Could not load your application.')); }}>Try again</button><button type="button" className="button-primary" onClick={() => { clearSession(); localStorage.removeItem('minto_session'); onSignOut(); }}>Sign in again</button></div></> : <p role="status">Loading your application…</p>}
  </section></main>;

  return <main className="onboarding-shell">
    <header className="onboarding-header"><div className="logo"><span>m</span><b>minto<small>delivery partner</small></b></div><button className="signout" onClick={() => { clearSession(); localStorage.removeItem('minto_session'); onSignOut(); }}>Sign out</button></header>
    <div className="onboarding-intro"><small className="eyebrow">DELIVERY PARTNER APPLICATION</small><h1>{application.status === 'Approved' ? 'You’re approved to ride.' : 'Let’s get you ready to ride.'}</h1><p>{application.status === 'Approved' ? 'Your MINTO Delivery Partner application has been approved.' : 'Complete each section. You can return later and check your review status here.'}</p><div className="application-status"><b>{application.status.replace(/([a-z])([A-Z])/g, '$1 $2')}</b><span>Phone verified · {session.name}</span></div>{application.status === 'Approved' && <button type="button" className="button-primary rider-app-download" onClick={onContinueToRiderApp}>Continue to MINTO Rider App →</button>}</div>
    {error && <div className="alert" role="alert">{error}</div>}{notice && <div className="notice" role="status">✓ {notice}</div>}
    {application.status === 'Submitted' && <section className="application-review-state" role="status"><span className="review-state-icon">✓</span><div><b>Application submitted for review</b><p>MINTO operations will review your details. Rider App access becomes available after approval; this page checks your status automatically.</p></div><button type="button" className="button-secondary" disabled={busy} onClick={() => void action(() => Promise.resolve(), 'Application status refreshed.')}>Check status</button></section>}

    {application.status !== 'Approved' && <nav className="onboarding-stepper" aria-label="Application steps">{stepNames.map((name, index) => <button type="button" key={name} className={`${activeStep === index ? 'is-active' : ''} ${stepCompleted[index] ? 'is-past' : ''}`} aria-current={activeStep === index ? 'step' : undefined} onClick={() => goToStep(index)}><span className="step-number">{stepCompleted[index] ? '✓' : index + 1}</span><span className="step-name">{name}</span></button>)}</nav>}

    <section hidden={activeStep !== 0} className="panel onboarding-section"><div className="panel-heading"><div><small className="eyebrow">01 · ABOUT YOU</small><h2>Personal information</h2></div><span className="pill">Required</span></div>
      <form className="onboarding-form" onSubmit={savePersonal}>
        <label>Full legal name<input name="fullName" required minLength={2} maxLength={100} defaultValue={application.fullName}/></label>
        <label>Date of birth<input name="dateOfBirth" type="date" required max={new Date(new Date().setFullYear(new Date().getFullYear() - 18)).toISOString().slice(0, 10)} defaultValue={application.dateOfBirth?.slice(0, 10)}/></label>
        <label>Email address<input name="email" type="email" defaultValue={application.email}/></label>
        <label className="wide-field">Current address<textarea name="address" required defaultValue={application.address} rows={2}/></label>
        <label>City<input name="city" required defaultValue={application.city}/></label>
        <label>PIN code<input name="postalCode" required inputMode="numeric" pattern="[0-9]{6}" maxLength={6} defaultValue={application.postalCode}/></label>
        <button className="button-primary" disabled={busy}>Save personal details</button>
      </form>
      {stepNavigation(0)}
    </section>

    <section hidden={activeStep !== 1} className="panel onboarding-section"><div className="panel-heading"><div><small className="eyebrow">02 · YOUR RIDE</small><h2>Vehicle selection and verification</h2></div><span className="pill">{application.vehicleType || 'Not selected'}</span></div>
      <form className="onboarding-form" onSubmit={saveVehicle}><label>Vehicle type<select name="vehicleType" required value={vehicleType} onChange={event => setVehicleType(event.target.value)}><option value="" disabled>Select a vehicle</option>{['Bicycle', 'Bike', 'Scooter', 'Electric vehicle', 'Van'].map(type => <option key={type}>{type}</option>)}</select></label>{needsVehicleDocuments ? <label>Registration number<input name="registration" required placeholder="Enter vehicle registration" defaultValue={application.vehicleRegistration}/></label> : <p className="onboarding-note vehicle-note">No registration number is needed for a bicycle.</p>}<button className="button-primary" disabled={busy}>Save vehicle</button></form>
      {stepNavigation(1)}
    </section>

    <section hidden={activeStep !== 2} className="panel onboarding-section"><div className="panel-heading"><div><small className="eyebrow">03 · IDENTITY CHECKS</small><h2>Document verification</h2></div><span className="pill">Review required</span></div>
      <p className="onboarding-note">Submit the provider reference for each verification. Until a verification provider is connected, submissions remain pending manual review. Never enter a full Aadhaar or PAN number here.</p>
      {documents.filter(([type]) => needsVehicleDocuments || !['DrivingLicence', 'VehicleRegistration'].includes(type)).map(([type, title, description]) => <div className="verification-row" key={type}><div><b>{title}</b><small>{description}</small></div><span className={`document-state ${application.documents[type] !== 'Missing' ? 'is-pending' : ''}`}>{application.documents[type]}</span><input aria-label={`${title} file`} type="file" accept="image/jpeg,image/png,application/pdf" onChange={event => { const file = event.target.files?.[0]; if (file) void uploadDocument(type, file); event.currentTarget.value = ''; }}/><input aria-label={`${title} reference`} value={refs[type] || ''} onChange={event => setRefs(current => ({ ...current, [type]: event.target.value }))} placeholder="Or provider reference / allowed suffix"/><button className="button-secondary" disabled={busy} onClick={() => void saveReference(type)}>Save reference</button></div>)}
      <div className="verification-row"><div><b>Face verification selfie</b><small>Take or select a clear selfie. It is encrypted before storage and marked for manual review.</small></div><span className={`document-state ${application.documents.Face !== 'Missing' ? 'is-pending' : ''}`}>{application.documents.Face}</span><label className="selfie-upload">{selfie ? 'Selfie selected' : 'Capture selfie'}<input type="file" accept="image/jpeg,image/png" capture="user" onChange={event => void saveSelfie(event)}/></label></div>
      {stepNavigation(2)}
    </section>

    <section hidden={activeStep !== 3} className="panel onboarding-section"><div className="panel-heading"><div><small className="eyebrow">04 · PAYMENTS</small><h2>Bank account</h2></div><span className="pill">{application.bankAccountLast4 ? `•••• ${application.bankAccountLast4}` : 'Not added'}</span></div>
      <form className="onboarding-form" onSubmit={saveBank}><label>Account holder name<input required value={bank.accountHolder || application.bankAccountHolder || ''} onChange={event => setBank(current => ({ ...current, accountHolder: event.target.value }))}/></label><label>Account number<input required inputMode="numeric" autoComplete="off" minLength={9} maxLength={18} value={bank.accountNumber} onChange={event => setBank(current => ({ ...current, accountNumber: event.target.value.replace(/\D/g, '').slice(0, 18) }))} placeholder={application.bankAccountLast4 ? `Saved account ending ${application.bankAccountLast4}` : '9–18 digits'}/></label><label>IFSC code<input required maxLength={11} value={bank.ifsc || application.bankIfsc || ''} onChange={event => setBank(current => ({ ...current, ifsc: event.target.value.toUpperCase() }))} placeholder="e.g. ABCD0123456"/></label><button className="button-primary" disabled={busy}>Save bank details</button></form><p className="onboarding-note">Your account number is encrypted at rest and only its last four digits are shown after saving.</p>
      {stepNavigation(3)}
    </section>

    {application.status !== 'Approved' && <section hidden={activeStep !== 4} className="panel onboarding-submit"><div><small className="eyebrow">05 · FINAL STEP</small><h2>Review your application</h2><p>Operations will review your details and verification submissions. We’ll show the decision here.</p>{application.kycStatus === 'Rejected' && <p className="error-message">Your previous review was rejected. Update the requested details and resubmit.</p>}</div><button className="button-primary" disabled={busy || !canSubmit || application.status === 'Submitted'} onClick={() => void action(() => api('/rider-application/submit', {}), 'Application submitted. Check back here for the review decision.')}>{application.status === 'Submitted' ? 'Application submitted' : 'Submit for review →'}</button><div className="submit-readiness">{application.status === 'Submitted' ? `Submitted ${application.submittedAt ? new Date(application.submittedAt).toLocaleString() : ''} · Review status: ${application.kycStatus}` : canSubmit ? 'All required details are saved. You can submit your application.' : <><b>Complete these items to enable submission:</b><ul>{missingRequirements.map(item => <li key={item}>{item}</li>)}</ul></>}</div><div className="step-navigation"><button type="button" className="button-secondary" onClick={() => goToStep(3)}>← Back</button><span>Step 5 of 5</span></div></section>}
  </main>;
}
