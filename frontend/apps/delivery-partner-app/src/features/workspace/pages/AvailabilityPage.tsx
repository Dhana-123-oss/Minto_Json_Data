import type { RiderOverview } from '../../../types';
import { OnlineOfflineToggle } from '../../availability/components/OnlineOfflineToggle';

export function AvailabilityPage({ overview, online, busy, onToggle }: {
  overview: RiderOverview | null;
  online: boolean;
  busy: boolean;
  onToggle: () => void;
}) {
  const approved = overview?.rider?.kycStatus === 'Approved';
  return <section className="panel availability-panel"><small className="eyebrow">YOUR SHIFT</small><h2>Ready when you are.</h2><p>Your availability is saved to your Minto rider profile. KYC approval is required before going online.</p><OnlineOfflineToggle online={online} disabled={busy || !approved} onToggle={onToggle} />{!approved && <p className="hint">KYC status: <b>{overview?.rider?.kycStatus || 'Not approved'}</b>. Complete verification with operations before starting a shift.</p>}</section>;
}
