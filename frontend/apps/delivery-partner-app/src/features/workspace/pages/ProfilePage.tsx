import type { FormEvent } from 'react';
import type { RiderOverview, RiderSession } from '../../../types';

export function ProfilePage({ session, overview, supportText, setSupportText, busy, onSubmit, onSignOut }: {
  session: RiderSession;
  overview: RiderOverview | null;
  supportText: string;
  setSupportText: (value: string) => void;
  busy: boolean;
  onSubmit: (event: FormEvent) => void;
  onSignOut: () => void;
}) {
  return <div className="two-panels">
    <section className="panel"><small className="eyebrow">DELIVERY PARTNER</small><h2>{session.name}</h2><p>{session.userId}</p><p>KYC review: <b>{overview?.rider?.kycStatus || 'Not submitted'}</b></p><h3>Verification documents</h3>{overview?.documents.length ? overview.documents.map(document => <div className="document-row" key={document.id}>{document.type}<span>{document.status}</span></div>) : <p className="muted">No documents have been submitted yet. Document upload needs a secure identity verification provider.</p>}</section>
    <section className="panel"><small className="eyebrow">WE’RE HERE TO HELP</small><h2>Report an issue</h2><p>Tell the operations team about a delivery or safety concern.</p><form onSubmit={onSubmit}><label>What happened?<textarea value={supportText} onChange={event => setSupportText(event.target.value)} rows={4} required placeholder="Describe the issue" /></label><button className="button-primary" disabled={busy || !supportText.trim()}>Send to support</button></form><button className="signout" onClick={onSignOut}>Sign out</button></section>
  </div>;
}
