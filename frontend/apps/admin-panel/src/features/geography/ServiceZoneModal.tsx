import { useState } from 'react';
import { ArrowUpRight, X } from 'lucide-react';
import { GeoBoundaryMapEditor } from './GeoBoundaryMapEditor';
import type { GeographyDraft } from '../../types/admin';
import './geography.css';

export function ServiceZoneModal({draft,onClose,onSave}:{draft:GeographyDraft;onClose:()=>void;onSave:(draft:GeographyDraft)=>void}) {
  const [current,setCurrent]=useState(draft);
  const store=current.stores.find(item=>String(item.id)===current.storeId);
  const latitude=Number(store?.latitude??0); const longitude=Number(store?.longitude??0);
  return <div className="modal-backdrop" onMouseDown={event=>{if(event.target===event.currentTarget)onClose();}}><form className="modal zone-form" onSubmit={event=>{event.preventDefault();onSave(current);}}><div className="modal-head"><div><span className="eyebrow">GEOGRAPHIC SERVICEABILITY</span><h2>{current.id?'Edit service zone':'Draw service zone'}</h2></div><button type="button" className="icon-button" onClick={onClose} aria-label="Close"><X size={18}/></button></div>
    <div className="form-row"><label className="field">City<select required value={current.cityId} onChange={event=>setCurrent(value=>({...value,cityId:event.target.value}))}><option value="">Choose a city</option>{current.cities.map(city=><option key={String(city.id)} value={String(city.id)}>{String(city.name)} · {String(city.code)}</option>)}</select></label><label className="field">Serving store<select required value={current.storeId} onChange={event=>setCurrent(value=>({...value,storeId:event.target.value}))}><option value="">Choose a store</option>{current.stores.map(item=><option key={String(item.id)} value={String(item.id)}>{String(item.name)} · {String(item.city||'')}</option>)}</select></label></div>
    <label className="field">Zone name<input required maxLength={120} value={current.name} placeholder="e.g. Adyar North" onChange={event=>setCurrent(value=>({...value,name:event.target.value}))}/></label>
    <GeoBoundaryMapEditor key={current.id||'new-zone'} value={current.boundaryGeoJson} centerLatitude={Number.isFinite(latitude)?latitude:0} centerLongitude={Number.isFinite(longitude)?longitude:0} onChange={boundaryGeoJson=>setCurrent(value=>({...value,boundaryGeoJson}))}/>
    <label className="field checkbox-field"><input type="checkbox" checked={current.isActive} onChange={event=>setCurrent(value=>({...value,isActive:event.target.checked}))}/> Zone is active for order placement</label>
    <div className="modal-actions"><button type="button" className="secondary-button" onClick={onClose}>Cancel</button><button className="primary-button compact" disabled={!current.cityId||!current.storeId||!current.name.trim()||!current.boundaryGeoJson}>Save polygon zone <ArrowUpRight size={15}/></button></div>
  </form></div>;
}
