import { useEffect, useState, type FormEvent } from 'react';
import type { RiderOverview, RiderSession } from '../../../types';
import { api } from '../../../services/api';

type RiderIssue = { id: string; type: string; description: string; resolution?: string | null; status: string; createdAt: string };
export function ProfilePage({ session, overview, supportText, setSupportText, supportType, setSupportType, notice, busy, onSubmit, onSignOut }: {
  session: RiderSession; overview: RiderOverview | null; supportText: string; setSupportText: (value: string) => void;
  supportType: string; setSupportType: (value: string) => void; notice: string; busy: boolean; onSubmit: (event: FormEvent) => void; onSignOut: () => void;
}) {
  const [issues, setIssues] = useState<RiderIssue[]>([]);
  useEffect(() => { void api<RiderIssue[]>('/features/rider-issues').then(setIssues).catch(() => setIssues([])); }, [notice]);
  return <div className="two-panels">
    <section className="panel"><small className="eyebrow">DELIVERY PARTNER</small><h2>{session.name}</h2><p>{session.userId}</p><p>KYC review: <b>{overview?.rider?.kycStatus || 'Not submitted'}</b></p><h3>Verification documents</h3>{overview?.documents.length ? overview.documents.map(document => <div className="document-row" key={document.id}>{document.type}<span>{document.status}</span></div>) : <p className="muted">No documents have been submitted yet. Complete the onboarding review to submit identity documents.</p>}</section>
    <section className="panel"><small className="eyebrow">WE’RE HERE TO HELP</small><h2>Support and safety</h2><p>Report a delivery issue or send an urgent safety alert to Minto operations.</p><form onSubmit={onSubmit}><label>Request type<select value={supportType} onChange={event => setSupportType(event.target.value)}><option value="Support">General support</option><option value="Delivery">Delivery issue</option><option value="Safety">Safety concern</option><option value="Emergency">Emergency alert</option></select></label><label>What happened?<textarea value={supportText} onChange={event => setSupportText(event.target.value)} rows={4} required placeholder="Describe what you need" /></label><button className={supportType === 'Emergency' ? 'button-danger' : 'button-primary'} disabled={busy || !supportText.trim()}>{supportType === 'Emergency' ? 'Send emergency alert' : 'Send to support'}</button></form><h3>My support requests</h3>{issues.slice(0, 8).map(issue => <p key={issue.id}><b>{issue.type}</b> · {issue.status} · {new Date(issue.createdAt).toLocaleString()}<br/>{issue.description}{issue.resolution && <><br/><b>Operations reply:</b> {issue.resolution}</>}</p>)}{!issues.length && <p className="muted">Your submitted requests will appear here.</p>}<button className="signout" onClick={onSignOut}>Sign out</button></section>
  </div>;
}
