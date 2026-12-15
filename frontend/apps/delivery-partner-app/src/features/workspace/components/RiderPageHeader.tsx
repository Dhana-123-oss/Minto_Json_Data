import type { RiderTab } from '../types';

const content: Record<RiderTab, { title: string; description: string }> = {
  deliveries: { title: 'A good day starts with a delivery.', description: 'Every careful handoff makes someone’s day easier.' },
  availability: { title: 'Set your own pace.', description: 'Choose when you are ready to receive delivery assignments.' },
  earnings: { title: 'Your delivery performance.', description: 'Completed order counts and recorded performance.' },
  profile: { title: 'Your partner profile.', description: 'Your account, safety and support details.' },
};

export function RiderPageHeader({ tab, loading, busy, onRefresh }: {
  tab: RiderTab;
  loading: boolean;
  busy: boolean;
  onRefresh: () => void;
}) {
  const page = content[tab];
  return (
    <header className="page-header">
      <div><small className="eyebrow">MINTO / DELIVERY PARTNER</small><h1>{page.title}</h1><p>{page.description}</p></div>
      <button className="refresh" disabled={loading || busy} onClick={onRefresh}>↻ Refresh</button>
    </header>
  );
}
