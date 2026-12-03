const key='minto_selected_store';
export function getSelectedStore(){return localStorage.getItem(key)||''}
export function setSelectedStore(id:string){localStorage.setItem(key,id)}
