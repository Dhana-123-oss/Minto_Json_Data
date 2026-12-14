import type { FormEvent } from 'react';
import type { PickerSession, PickerStore } from '../../../types';

type ProfilePageProps = {
  session: PickerSession;
  stores: PickerStore[];
  storeId: string;
  issue: string;
  onIssueChange: (value: string) => void;
  onIssueSubmit: (event: FormEvent) => void;
  onSignOut: () => void;
  busy: boolean;
};

export function ProfilePage({ session, stores, storeId, issue, onIssueChange, onIssueSubmit, onSignOut, busy }: ProfilePageProps) {
  return (
    <section className="panel support-panel">
      <small className="eyebrow">PICKER PROFILE</small>
      <h2>{session.name}</h2>
      <p>{session.userId}</p>
      <p>Current store: {stores.find(store => store.id === storeId)?.name || 'Not selected'}</p>
      <form onSubmit={onIssueSubmit}>
        <label>
          Support request (not yet connected)
          <textarea value={issue} onChange={event => onIssueChange(event.target.value)} rows={4} required placeholder="Describe an issue for your own notes" />
        </label>
        <button className="button-primary" disabled={busy || !issue.trim()}>Show support options</button>
      </form>
      <button className="signout" onClick={onSignOut}>Sign out</button>
    </section>
  );
}
