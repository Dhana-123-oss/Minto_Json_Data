import { Bell, Menu, Search } from 'lucide-react';
import type { Session } from '../../types';
export function Header({ session, onMenu, onSignOut }: { session: Session; onMenu: () => void; onSignOut: () => void }) {
  return <header className="topbar"><button className="mobile-menu" aria-label="Open navigation" onClick={onMenu}><Menu size={20}/></button><div className="top-search"><Search size={17}/><input placeholder="Search orders, stores, people…" aria-label="Search"/><kbd>⌘ K</kbd></div><div className="top-actions"><button className="icon-button" aria-label="Notifications"><Bell size={18}/><i/></button><span className="top-divider"/><button className="profile-button" onClick={onSignOut} title="Sign out"><span className="avatar">{(session.name || 'A').slice(0,1).toUpperCase()}</span><span className="profile-copy"><b>{session.name || 'Administrator'}</b><small>Administrator</small></span><span className="profile-caret">⌄</span></button></div></header>;
}
