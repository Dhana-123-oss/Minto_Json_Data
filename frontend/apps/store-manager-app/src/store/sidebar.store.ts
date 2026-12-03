const key='minto_manager_sidebar_collapsed';
export function getSidebarCollapsed(){return localStorage.getItem(key)==='true'}
export function setSidebarCollapsed(value:boolean){localStorage.setItem(key,String(value))}
