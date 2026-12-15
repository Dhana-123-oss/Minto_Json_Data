import { useEffect, useMemo, useState, type FormEvent } from 'react';

type Session = { accessToken: string; userId: string; name: string; email: string; role: string } | null;
export type SavedAddress = { id: string; label: string; address: string; latitude?: number | null; longitude?: number | null; receiverName?: string | null; receiverPhone?: string | null; isDefault?: boolean };
export type DeliveryCheck = { serviceable: boolean; resolvedAddress: string; latitude: number; longitude: number; store: { id: string; name: string; address: string } | null };
const LOCAL_ADDRESSES_KEY = 'minto_local_addresses';

export function AddressPicker({ open, apiBase, session, onClose, onSelect }: { open: boolean; apiBase: string; session: Session; onClose: () => void; onSelect: (address: SavedAddress, check: DeliveryCheck) => void }) {
  const [addresses, setAddresses] = useState<SavedAddress[]>([]);
  const [editing, setEditing] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [label, setLabel] = useState('Home');
  const [house, setHouse] = useState('');
  const [floor, setFloor] = useState('');
  const [area, setArea] = useState('');
  const [city, setCity] = useState('');
  const [pinCode, setPinCode] = useState('');
  const [landmark, setLandmark] = useState('');
  const [receiverName, setReceiverName] = useState(session?.name || '');
  const [receiverPhone, setReceiverPhone] = useState('');
  const [defaultAddress, setDefaultAddress] = useState(true);
  const [check, setCheck] = useState<DeliveryCheck | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [locating, setLocating] = useState(false);
  const completeAddress = useMemo(() => [house, floor && `Floor ${floor}`, area, landmark && `Near ${landmark}`, city, pinCode, 'Tamil Nadu', 'India'].filter(Boolean).join(', '), [house, floor, area, landmark, city, pinCode]);

  async function request<T>(path: string, body?: unknown, method?: string): Promise<T> {
    const response = await fetch(`${apiBase}${path}`, { method: method || (body ? 'POST' : 'GET'), headers: { 'Content-Type': 'application/json', ...(session?.accessToken ? { Authorization: `Bearer ${session.accessToken}` } : {}) }, body: body ? JSON.stringify(body) : undefined });
    const result = await response.json().catch(() => ({}));
    if (!response.ok) throw new Error(result.error || result.detail || result.title || 'The address request could not be completed.');
    return result as T;
  }

  useEffect(() => {
    if (!open) return;
    setError(''); setEditing(false); setCheck(null);
    let cancelled = false;
    const local = (() => { try { return JSON.parse(localStorage.getItem(LOCAL_ADDRESSES_KEY) || '[]') as SavedAddress[]; } catch { return []; } })();
    if (!session?.accessToken) { setAddresses(local); return; }
    void request<SavedAddress[]>('/features/addresses').then(saved => { if (!cancelled) setAddresses(saved); }).catch(() => { if (!cancelled) setAddresses(local); });
    return () => { cancelled = true; };
  }, [open, session?.accessToken]);

  function beginAdd() {
    setEditingId(null); setLabel('Home'); setHouse(''); setFloor(''); setArea(''); setCity('Aruppukkottai'); setPinCode(''); setLandmark(''); setReceiverName(session?.name || ''); setReceiverPhone(''); setDefaultAddress(addresses.length === 0); setCheck(null); setError(''); setEditing(true);
  }

  function beginEdit(saved: SavedAddress) {
    const parts = saved.address.split(',').map(part => part.trim()).filter(Boolean);
    const floorPart = parts.find(part => /^floor\s/i.test(part)) || '';
    const landmarkPart = parts.find(part => /^near\s/i.test(part)) || '';
    const geographicParts = parts.filter(part => !/^\d{6}$/.test(part));
    const stateIndex = geographicParts.findIndex(part => /^tamil nadu$/i.test(part));
    const pinPart = parts.find(part => /^\d{6}$/.test(part)) || '';
    const cityPart = stateIndex > 0 ? geographicParts[stateIndex - 1] : (geographicParts.at(-1)?.toLowerCase() === 'india' ? geographicParts.at(-2) : '');
    const fixed = new Set([floorPart, landmarkPart, cityPart || '', 'Tamil Nadu', 'India']);
    const middle = parts.slice(1).filter(part => !/^\d{6}$/.test(part) && !fixed.has(part));
    setEditingId(saved.id); setLabel(saved.label); setHouse(parts[0] || ''); setFloor(floorPart.replace(/^floor\s/i, '')); setArea(middle[0] || ''); setCity(cityPart || ''); setPinCode(pinPart); setLandmark(landmarkPart.replace(/^near\s/i, '')); setReceiverName(saved.receiverName || session?.name || ''); setReceiverPhone(saved.receiverPhone || ''); setDefaultAddress(!!saved.isDefault); setCheck(null); setError(''); setEditing(true);
  }

  async function checkAddress(event?: FormEvent) {
    event?.preventDefault();
    if (!house.trim() || !area.trim() || !city.trim()) { setError('Enter the house or building, area or locality, and city.'); return; }
    if (pinCode && !/^\d{6}$/.test(pinCode)) { setError('Enter a valid 6-digit PIN code or leave it blank.'); return; }
    setBusy(true); setError('');
    try {
      const result = await request<DeliveryCheck>(`/features/serviceability/address?address=${encodeURIComponent(completeAddress)}`);
      setCheck(result);
      if (!result.serviceable) setError('We found this address, but MINTO does not deliver here yet. You can still save it.');
    } catch (cause) { setCheck(null); setError(cause instanceof Error ? cause.message : 'Could not find this address.'); }
    finally { setBusy(false); }
  }

  async function saveAddress(event: FormEvent) {
    event.preventDefault();
    if (!house.trim() || !area.trim() || !city.trim() || !receiverName.trim()) { setError('Enter the required address details and receiver name.'); return; }
    if (pinCode && !/^\d{6}$/.test(pinCode)) { setError('Enter a valid 6-digit PIN code or leave it blank.'); return; }
    setBusy(true); setError('');
    const addressText = completeAddress;
    const body = { label, address: addressText, isDefault: defaultAddress, latitude: check?.latitude ?? null, longitude: check?.longitude ?? null, receiverName: receiverName.trim(), receiverPhone: receiverPhone.trim() || null };
    try {
      let saved: SavedAddress;
      if (session?.accessToken) saved = await request<SavedAddress>(editingId ? `/features/addresses/${editingId}` : '/features/addresses', body, editingId ? 'PUT' : 'POST');
      else {
        saved = { ...body, id: editingId || `local-${crypto.randomUUID()}` };
      }
      const next = [...addresses.filter(item => item.id !== saved.id), saved];
      if (defaultAddress) for (const item of next) item.isDefault = item.id === saved.id;
      setAddresses(next); localStorage.setItem(LOCAL_ADDRESSES_KEY, JSON.stringify(next));
      if (check?.serviceable) { onSelect(saved, check); onClose(); }
      else { setEditing(false); setError(''); }
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not save the address.'); }
    finally { setBusy(false); }
  }

  async function chooseAddress(saved: SavedAddress) {
    setBusy(true); setError('');
    try {
      const check = await request<DeliveryCheck>(`/features/serviceability/address?address=${encodeURIComponent(saved.address)}`);
      if (!check.serviceable || !check.store) { setError('MINTO does not currently deliver to this saved address. Choose another address.'); return; }
      onSelect(saved, check); onClose();
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not check this saved address.'); }
    finally { setBusy(false); }
  }

  async function removeAddress(saved: SavedAddress) {
    if (!window.confirm(`Remove your ${saved.label} address?`)) return;
    setBusy(true); setError('');
    try {
      if (session?.accessToken && !saved.id.startsWith('local-') && !saved.id.startsWith('gps-')) await request<void>(`/features/addresses/${saved.id}`, undefined, 'DELETE');
      const next = addresses.filter(item => item.id !== saved.id); setAddresses(next); localStorage.setItem(LOCAL_ADDRESSES_KEY, JSON.stringify(next));
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not remove this address.'); }
    finally { setBusy(false); }
  }

  function useCurrentLocation() {
    if (!navigator.geolocation) { setError('This browser does not support GPS location.'); return; }
    setLocating(true); setError('');
    navigator.geolocation.getCurrentPosition(async position => {
      try {
        const { latitude, longitude } = position.coords;
        const result = await request<DeliveryCheck>(`/features/serviceability?latitude=${latitude}&longitude=${longitude}`);
        if (!result.serviceable || !result.store) throw new Error('Your current location is outside MINTO delivery areas.');
        const address = `Current location (${latitude.toFixed(5)}, ${longitude.toFixed(5)})`;
        const saved: SavedAddress = { id: `gps-${Date.now()}`, label: 'Current location', address, latitude, longitude, receiverName: session?.name, isDefault: false };
        onSelect(saved, { serviceable: true, resolvedAddress: address, latitude, longitude, store: result.store }); onClose();
      } catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not check this location.'); }
      finally { setLocating(false); }
    }, cause => { setLocating(false); setError(cause.code === cause.PERMISSION_DENIED ? 'Allow location access in your browser to use GPS.' : 'Could not detect your location. Enter your address manually.'); }, { enableHighAccuracy: true, timeout: 12000, maximumAge: 60000 });
  }

  if (!open) return null;
  const mapUrl = check ? `https://www.openstreetmap.org/export/embed.html?bbox=${check.longitude - 0.012},${check.latitude - 0.009},${check.longitude + 0.012},${check.latitude + 0.009}&layer=mapnik&marker=${check.latitude},${check.longitude}` : '';
  return <div className="address-overlay" role="presentation" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}>
    {!editing ? <aside className="address-drawer" aria-label="Select delivery address"><header><button onClick={onClose} aria-label="Close address list">←</button><h2>Select delivery address</h2><button onClick={onClose} aria-label="Close">×</button></header><button className="add-address-button" disabled={locating} onClick={useCurrentLocation}>⌖　{locating ? 'Detecting location…' : 'Use my current location'}</button><button className="add-address-button" onClick={beginAdd}>＋　Add a new address</button>{error&&<p className="address-error" role="alert">{error}</p>}<small className="address-list-label">YOUR SAVED ADDRESSES</small>{addresses.length ? <div className="saved-address-list">{addresses.map(item => <article className="saved-address-card" key={item.id}><span className="saved-address-icon">{item.label === 'Home' ? '⌂' : item.label === 'Work' ? '▦' : item.label === 'Hotel' ? '▣' : '⌖'}</span><div><b>{item.label}</b><p>{item.address}</p>{item.isDefault&&<small>Default address</small>}</div><div className="saved-address-actions"><button disabled={busy} onClick={()=>beginEdit(item)}>Edit</button><button disabled={busy} onClick={()=>void removeAddress(item)}>Remove</button><button disabled={busy} onClick={()=>void chooseAddress(item)}>Deliver here →</button></div></article>)}</div> : <div className="address-empty"><span>⌖</span><b>No saved addresses yet</b><p>Add your delivery address to check if MINTO serves your area.</p></div>}</aside> : <section className="address-editor" role="dialog" aria-modal="true" aria-labelledby="address-editor-title"><button className="address-editor-close" onClick={()=>setEditing(false)} aria-label="Back to saved addresses">×</button><div className="address-map-column"><div className="address-map-search"><span>⌕</span><input aria-label="Search area or locality" value={area} onChange={event=>{setArea(event.target.value);setCheck(null);}} placeholder="Search area or locality"/><button type="button" onClick={()=>void checkAddress()} aria-label="Find this address">↵</button></div>{check?<iframe title="Delivery address map" src={mapUrl}/>:<div className="address-map-empty"><span>⌖</span><b>Your address will appear here</b><small>Fill the address details, then find it on the map.</small></div>}<div className="map-place-card"><small>DELIVERING YOUR ORDER TO</small><b>{check?.resolvedAddress || (city ? `${area || 'Your area'}, ${city}` : 'Choose your delivery area')}</b><small>{check?.serviceable ? `✓ Served by ${check.store?.name}` : check ? 'Outside current delivery area' : 'Enter your locality and search'}</small></div><small className="map-credit">Map data © OpenStreetMap contributors</small></div>
      <form className="address-form-column" onSubmit={saveAddress}><small className="address-kicker">DELIVERY ADDRESS</small><h2 id="address-editor-title">{editingId ? 'Edit delivery address' : 'Enter complete address'}</h2><label className="address-label-title">Save address as *</label><div className="address-tags">{(['Home','Work','Hotel','Other'] as const).map((item,index)=><button type="button" className={label===item?'selected':''} key={item} onClick={()=>setLabel(item)}>{['⌂','▦','▣','⌖'][index]} {item}</button>)}</div><label>Flat / house no / building name *<input required value={house} onChange={event=>{setHouse(event.target.value);setCheck(null);}} placeholder="e.g. 12, Lakshmi Apartments"/></label><label>Floor (optional)<input value={floor} onChange={event=>{setFloor(event.target.value);setCheck(null);}} placeholder="Floor or block"/></label><label>Area / sector / locality *<input required value={area} onChange={event=>{setArea(event.target.value);setCheck(null);}} placeholder="Neighbourhood or locality"/></label><label>City *<input required value={city} onChange={event=>{setCity(event.target.value);setCheck(null);}} placeholder="City or town"/></label><label>PIN code (optional)<input inputMode="numeric" maxLength={6} value={pinCode} onChange={event=>{setPinCode(event.target.value.replace(/\D/g,'').slice(0,6));setCheck(null);}} placeholder="6-digit PIN code"/></label><label>Nearby landmark (optional)<input value={landmark} onChange={event=>{setLandmark(event.target.value);setCheck(null);}} placeholder="Near a landmark"/></label><small className="address-form-hint">DELIVERY CONTACT</small><label>Your name *<input required value={receiverName} onChange={event=>setReceiverName(event.target.value)} placeholder="Name at this address"/></label><label>Your phone number (optional)<input inputMode="tel" value={receiverPhone} onChange={event=>setReceiverPhone(event.target.value.replace(/[^\d+]/g,''))} placeholder="Phone for delivery updates"/></label><label className="default-address-check"><input type="checkbox" checked={defaultAddress} onChange={event=>setDefaultAddress(event.target.checked)}/> Save as my default address</label>{error&&<p className="address-error" role="alert">{error}</p>}<div className="address-form-actions"><button type="button" className="address-find-button" disabled={busy} onClick={()=>void checkAddress()}>Find address on map</button><button className="address-save-button" disabled={busy||!house.trim()||!area.trim()||!city.trim()||!receiverName.trim()}>{busy?'Please wait…':editingId?'Update Address':'Save Address'}</button></div><small className="address-attribution">Address lookup © <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap contributors</a></small></form></section>}
  </div>;
}
