import { useEffect, useState } from 'react';
import type { RiderOverview } from '../../../types';
import { OnlineOfflineToggle } from '../../availability/components/OnlineOfflineToggle';
import { api } from '../../../services/api';

type Assignment = { zone?: { id: string; name: string } | null; store?: { id: string; name: string; address: string } | null; checkedIn: boolean; checkedInAt?: string | null };

export function AvailabilityPage({ overview, online, busy, onToggle }: {
  overview: RiderOverview | null;
  online: boolean;
  busy: boolean;
  onToggle: () => void;
}) {
  const [assignment, setAssignment] = useState<Assignment | null>(null);
  useEffect(() => { void api<Assignment>('/features/riders/me/assignment').then(setAssignment).catch(() => setAssignment(null)); }, []);
  const approved = overview?.rider?.kycStatus === 'Approved';
  return <section className="panel availability-panel"><small className="eyebrow">YOUR SHIFT</small><h2>Ready when you are.</h2><p>Your availability is saved to your Minto rider profile. KYC approval is required before going online.</p><OnlineOfflineToggle online={online} disabled={busy || !approved} onToggle={onToggle} />{!approved && <p className="hint">KYC status: <b>{overview?.rider?.kycStatus || 'Not approved'}</b>. Complete verification with operations before starting a shift.</p>}<h3>Your assigned service area</h3>{assignment?.zone && assignment.store ? <div className="assignment-card"><b>{assignment.zone.name}</b><p>{assignment.store.name}</p><small>{assignment.store.address}</small><p>Store check-in: <b>{assignment.checkedIn ? `Checked in${assignment.checkedInAt ? ` at ${new Date(assignment.checkedInAt).toLocaleTimeString()}` : ''}` : 'Not checked in'}</b></p><p>Scan your assigned store’s live QR in Deliveries to check in and receive an eligible order.</p></div> : <p className="hint">No store and service zone has been assigned. Contact Minto operations.</p>}</section>;
}
