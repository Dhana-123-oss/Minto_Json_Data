import type { FormEvent } from 'react';
import type { Store } from '../../types';

type StoreSettingsPageProps = {
  store: Store | null;
  busy: boolean;
  onChange: (store: Store) => void;
  onSave: (event: FormEvent) => Promise<void>;
};

export function StoreSettingsPage({ store, busy, onChange, onSave }: StoreSettingsPageProps) {
  if (!store) return <section className="content-panel"><p>Select a branch above.</p></section>;

  return (
    <section className="content-panel settings-panel">
      <div className="section-heading">
        <div><small>BRANCH CONFIGURATION</small><h2>Store settings</h2><p>Manage this branch’s service hours and availability.</p></div>
      </div>
      <form onSubmit={onSave} className="settings-form">
        <label>Branch name<input required value={store.name} onChange={event => onChange({ ...store, name: event.target.value })} /></label>
        <label>Address<input required value={store.address} onChange={event => onChange({ ...store, address: event.target.value })} /></label>
        <div className="two-fields">
          <label>Opens at<input type="time" value={store.opensAt} onChange={event => onChange({ ...store, opensAt: event.target.value })} /></label>
          <label>Closes at<input type="time" value={store.closesAt} onChange={event => onChange({ ...store, closesAt: event.target.value })} /></label>
        </div>
        <label>Delivery radius (km)<input type="number" min="0" step="0.5" value={store.deliveryRadiusKm} onChange={event => onChange({ ...store, deliveryRadiusKm: Number(event.target.value) })} /></label>
        <label className="checkbox-row"><input type="checkbox" checked={store.isOpen} onChange={event => onChange({ ...store, isOpen: event.target.checked })} /> Accepting store orders</label>
        <button className="primary-button" disabled={busy}>Save branch settings</button>
      </form>
    </section>
  );
}
