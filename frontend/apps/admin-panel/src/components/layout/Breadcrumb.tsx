import { ChevronRight, Home } from 'lucide-react';
import { sections } from './Sidebar';
export function Breadcrumb({ active }: { active: string }) { const section = sections.find(item => item.id === active); return <div className="breadcrumb"><Home size={14}/><ChevronRight size={13}/><span>Central Admin</span><ChevronRight size={13}/><b>{section?.label || 'Overview'}</b></div>; }
