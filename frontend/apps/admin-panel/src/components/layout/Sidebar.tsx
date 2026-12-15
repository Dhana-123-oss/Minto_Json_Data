import { Activity, BadgeIndianRupee, Boxes, ClipboardList, Command, Headset, LayoutDashboard, Megaphone, ShieldCheck, Store, Truck, Users, X, CalendarClock } from 'lucide-react';

export const sections = [
  { id: 'dashboard', label: 'Overview', group: 'WORKSPACE', icon: LayoutDashboard },
  { id: 'orders', label: 'Order management', group: 'WORKSPACE', icon: ClipboardList },
  { id: 'stores', label: 'Store management', group: 'OPERATIONS', icon: Store },
  { id: 'people', label: 'Users & KYC', group: 'OPERATIONS', icon: Users },
  { id: 'catalog', label: 'Catalog & inventory', group: 'OPERATIONS', icon: Boxes },
  { id: 'gigs', label: 'Delivery gigs', group: 'OPERATIONS', icon: CalendarClock },
  { id: 'support', label: 'Customer support', group: 'OPERATIONS', icon: Headset },
  { id: 'riderSupport', label: 'Rider support & SOS', group: 'OPERATIONS', icon: Headset },
  { id: 'complaints', label: 'Complaints', group: 'OPERATIONS', icon: Headset },
  { id: 'finance', label: 'Finance & settlements', group: 'BUSINESS', icon: BadgeIndianRupee },
  { id: 'reconciliation', label: 'Financial reconciliation', group: 'BUSINESS', icon: BadgeIndianRupee },
  { id: 'marketing', label: 'Marketing', group: 'BUSINESS', icon: Megaphone },
  { id: 'access', label: 'Access & audit', group: 'GOVERNANCE', icon: ShieldCheck },
  { id: 'system', label: 'System & integrations', group: 'GOVERNANCE', icon: Activity },
  { id: 'darkstores', label: 'Dark stores', group: 'OPERATIONS', icon: Store },
  { id: 'geography', label: 'Cities & zones', group: 'OPERATIONS', icon: Store },
  { id: 'serviceability', label: 'Serviceability', group: 'OPERATIONS', icon: Store },
  { id: 'customers', label: 'Customers', group: 'OPERATIONS', icon: Users },
  { id: 'pickers', label: 'Pickers', group: 'OPERATIONS', icon: Users },
  { id: 'managers', label: 'Store managers', group: 'OPERATIONS', icon: Users },
  { id: 'pricing', label: 'Store pricing', group: 'BUSINESS', icon: Boxes },
  { id: 'notifications', label: 'Notifications', group: 'BUSINESS', icon: Megaphone },
  { id: 'wallets', label: 'Wallets', group: 'BUSINESS', icon: BadgeIndianRupee },
  { id: 'referrals', label: 'Referrals', group: 'BUSINESS', icon: BadgeIndianRupee },
  { id: 'configuration', label: 'Platform configuration', group: 'GOVERNANCE', icon: Activity },
  { id: 'cancellations', label: 'Cancellation queue', group: 'WORKSPACE', icon: ClipboardList },
  { id: 'banners', label: 'Banner management', group: 'BUSINESS', icon: Megaphone },
  { id: 'campaigns', label: 'Campaign planner', group: 'BUSINESS', icon: Megaphone },
  { id: 'riderOffers', label: 'Partner incentives', group: 'BUSINESS', icon: BadgeIndianRupee },
  { id: 'payouts', label: 'Partner payouts', group: 'BUSINESS', icon: BadgeIndianRupee },
  { id: 'payments', label: 'Stripe payments', group: 'BUSINESS', icon: BadgeIndianRupee },
  { id: 'refunds', label: 'Refund review', group: 'BUSINESS', icon: BadgeIndianRupee },
  { id: 'analytics', label: 'Business analytics', group: 'BUSINESS', icon: Activity },
  { id: 'skus', label: 'Global SKU catalog', group: 'OPERATIONS', icon: Boxes },
];

export function Sidebar({ active, onChange, open, onClose }: { active: string; onChange: (id: string) => void; open: boolean; onClose: () => void }) {
  const groups = [...new Set(sections.map(item => item.group))];
  return <><button className={`sidebar-backdrop ${open ? 'visible' : ''}`} aria-label="Close menu" onClick={onClose}/><aside className={`sidebar ${open ? 'open' : ''}`}>
    <div className="brand"><span className="brand-mark"><Command size={20}/></span><span><b>minto</b><small>CENTRAL ADMIN</small></span><button className="mobile-close" onClick={onClose} aria-label="Close navigation"><X size={18}/></button></div>
    <div className="workspace-chip"><span className="workspace-dot"/> All operations <span className="chevron">⌄</span></div>
    <nav>{groups.map(group => <div className="nav-group" key={group}><p>{group}</p>{sections.filter(item => item.group === group).map(item => { const Icon = item.icon; return <button key={item.id} onClick={() => { onChange(item.id); onClose(); }} className={`nav-item ${active === item.id ? 'active' : ''}`}><Icon size={17}/><span>{item.label}</span>{item.id === 'orders' && <i className="nav-indicator"/>}</button>; })}</div>)}</nav>
    <div className="sidebar-foot"><span className="online-dot"/> API connection managed by your environment <Truck size={15}/></div>
  </aside></>;
}
