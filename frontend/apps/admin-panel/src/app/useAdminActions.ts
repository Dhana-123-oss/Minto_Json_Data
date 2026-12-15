import type { Dispatch, FormEvent, SetStateAction } from 'react';
import { api, json } from '../services/api';
import type { Row } from '../types';
import type { Category, GeographyDraft, RiderReview } from '../types/admin';
import { human } from './adminConfig';
import { useAdminRowActions } from './useAdminRowActions';

type AdminActionsOptions = {
  token?: string;
  modal: string;
  categories: Category[];
  askInput: (title: string, initial?: string) => Promise<string | null>;
  askConfirm: (title: string) => Promise<boolean>;
  loadSection: () => Promise<void>;
  setRows: Dispatch<SetStateAction<Row[]>>;
  setLoading: Dispatch<SetStateAction<boolean>>;
  setError: Dispatch<SetStateAction<string>>;
  setNotice: Dispatch<SetStateAction<string>>;
  setModal: Dispatch<SetStateAction<string>>;
  setRiderReview: Dispatch<SetStateAction<RiderReview | null>>;
  setZoneEditor: Dispatch<SetStateAction<GeographyDraft | null>>;
  setCustomerWorkspace: Dispatch<SetStateAction<Row | null>>;
};

export function useAdminActions({ token, modal, categories, askInput, askConfirm, loadSection, setRows, setLoading, setError, setNotice, setModal, setRiderReview, setZoneEditor, setCustomerWorkspace }: AdminActionsOptions) {
  async function openZoneEditor(id?:string) {
    if(!token)return;
    try { const [cities,stores,zone]=await Promise.all([api<Row[]>('/admin/central/cities',{},token),api<Row[]>('/features/stores',{},token),id?api<Row>(`/admin/central/zones/${id}`,{},token):Promise.resolve(null)]); setZoneEditor({id,name:String(zone?.name||''),cityId:String(zone?.cityId||cities[0]?.id||''),storeId:String(zone?.storeId||stores[0]?.id||''),boundaryGeoJson:String(zone?.boundaryGeoJson||''),isActive:zone?.isActive!==false,cities,stores}); }
    catch(err){setNotice((err as Error).message||'Geography records could not be loaded.');}
  }
  async function saveZone(draft:GeographyDraft) {
    if(!token)return;
    try { const body={name:draft.name,cityId:draft.cityId,storeId:draft.storeId,boundaryGeoJson:draft.boundaryGeoJson,isActive:draft.isActive}; await api(draft.id?`/admin/central/zones/${draft.id}`:'/admin/central/zones',json(draft.id?'PUT':'POST',body),token); setZoneEditor(null); setNotice(draft.id?'Service zone updated.':'Service zone created.'); await loadSection(); }
    catch(err){setNotice((err as Error).message||'Service zone could not be saved.');}
  }
  async function createCity() {
    if(!token)return; const name=await askInput('City name'); if(!name?.trim())return; const code=await askInput('Unique short city code (2–12 letters, numbers, or hyphen)',name.replace(/[^a-z0-9]/gi,'').slice(0,8).toUpperCase()); if(!code?.trim())return; const timeZoneId=await askInput('IANA time-zone ID','Asia/Kolkata'); if(!timeZoneId)return;
    try{await api('/admin/central/cities',json('POST',{name:name.trim(),code:code.trim().toUpperCase(),timeZoneId,isActive:true}),token);setNotice('City created.');await loadSection();}catch(err){setNotice((err as Error).message||'City could not be created.');}
  }
  async function createStaffMember(role:'Picker'|'Manager') {
    if(!token)return; const name=await askInput(`${role} full name`); if(!name?.trim())return; const email=await askInput('Work email'); if(!email?.trim())return; const storeId=await askInput('Assigned store ID'); if(!storeId?.trim())return; const password=await askInput('Initial password (minimum 12 characters)'); if(!password)return;
    try{await api(`/admin/central/staff/${role==='Picker'?'pickers':'managers'}`,json('POST',{name:name.trim(),email:email.trim(),storeId:storeId.trim(),password}),token);setNotice(`${role} account created.`);await loadSection();}catch(err){setNotice((err as Error).message||`${role} account could not be created.`);}
  }
  async function onboardPayee(row?:Row) {
    if(!token)return; const payeeType=String(row?.payeeType||await askInput('Payee type: Rider, Picker, Store, or Supplier')||''); if(!payeeType)return; const payeeId=String(row?.payeeId||await askInput('Partner record ID')||''); if(!payeeId)return; const name=await askInput('Legal contact name'); if(!name?.trim())return; const email=await askInput('Partner email for Stripe onboarding'); if(!email?.trim())return;
    try{const result=await api<{onboardingUrl:string}>('/admin/central/payout-accounts/onboard',json('POST',{payeeType,payeeId,name:name.trim(),email:email.trim()}),token);window.open(result.onboardingUrl,'_blank','noopener,noreferrer');setNotice('Stripe onboarding opened. Refresh the payout page after the partner completes verification.');await loadSection();}catch(err){setNotice((err as Error).message||'Stripe onboarding could not be started.');}
  }
  const act = useAdminRowActions({ token, askInput, askConfirm, loadSection, setNotice, setRiderReview, setCustomerWorkspace, openZoneEditor, onboardPayee });

  async function submitForm(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); if (!token) return; const data = new FormData(event.currentTarget);
    try {
      if (modal === 'coupon') await api('/features/coupons', json('POST', { code: data.get('code'), amount: Number(data.get('amount')), minimumOrderValue: Number(data.get('minimumOrderValue')), expiresAt: new Date(String(data.get('expiresAt'))).toISOString() }), token);
      else if (modal === 'store') await api('/features/stores', json('POST', { name: data.get('name'), address: data.get('address'), latitude: Number(data.get('latitude') || 0), longitude: Number(data.get('longitude') || 0), opensAt: data.get('opensAt') || '08:00', closesAt: data.get('closesAt') || '22:00', isOpen: true, deliveryRadiusKm: Number(data.get('deliveryRadiusKm') || 5) }), token);
      else if (modal === 'product') await api('/features/catalog/products', json('POST', { name: data.get('name'), category: data.get('category'), price: Number(data.get('price')), priceQuantity: Number(data.get('priceQuantity')), priceUnit: data.get('priceUnit'), sellingQuantity: Number(data.get('sellingQuantity')), sellingUnit: data.get('sellingUnit'), stock: Number(data.get('stock')), isActive: data.get('isActive') === 'on' }), token);
      else if (modal === 'category') await api('/features/catalog/categories', json('POST', { name: data.get('name'), parentCategoryId: data.get('parentCategoryId') || null, sortOrder: Number(data.get('sortOrder') || 0) }), token);
      else if (modal === 'gig') await api('/features/gigs', json('POST', { title: data.get('title'), area: data.get('area'), startsAt: new Date(String(data.get('startsAt'))).toISOString(), endsAt: new Date(String(data.get('endsAt'))).toISOString(), minimumHourlyPay: Number(data.get('minimumHourlyPay')), maximumHourlyPay: Number(data.get('maximumHourlyPay')), incentive: Number(data.get('incentive') || 0), extraCharge: Number(data.get('extraCharge') || 0), note: data.get('note') || null }), token);
      else if (modal === 'refund') { const created = await api<{ id: string }>('/features/refunds', json('POST', { orderId: data.get('orderId'), complaintId: data.get('complaintId') || null, amount: Number(data.get('amount')) }), token); await api(`/features/refunds/${created.id}/review`, json('POST', { approved: true }), token); }
      setModal(''); setNotice(`${human(modal)} submitted.`); await loadSection();
    } catch (err) { setNotice((err as Error).message || `Could not submit ${modal}.`); }
  }
  async function createNotification() { if(!token)return; const title=await askInput('Notification title'); if(!title?.trim())return; const message=await askInput('Notification message'); if(!message?.trim())return; try { await api('/admin/central/notifications/broadcast',json('POST',{title,message}),token); setNotice('Notification broadcast saved.'); await loadSection(); } catch(err) { setNotice((err as Error).message||'Notification could not be created.'); } }
  async function createRiderOffer() { if(!token)return; const title=await askInput('Offer title'); if(!title?.trim())return; const detail=await askInput('Offer details'); if(!detail?.trim())return; const reward=Number(await askInput('Reward amount (₹)','0')); if(!Number.isFinite(reward)||reward<0)return; const offerType=await askInput('Offer type (optional)',''); if(offerType===null)return; const startsAt=await askInput('Starts at (ISO 8601)',new Date().toISOString()); if(!startsAt)return; const endsAt=await askInput('Ends at (ISO 8601)',new Date(Date.now()+7*86400000).toISOString()); if(!endsAt)return; try { await api('/admin/central/rider-offers',json('POST',{title:title.trim(),detail:detail.trim(),reward,offerType:offerType.trim()||null,startsAt,endsAt,isLive:true}),token); setNotice('Rider incentive offer created.'); await loadSection(); } catch(err) { setNotice((err as Error).message||'Offer could not be created.'); } }
  async function createBanner() { if(!token)return; const title=await askInput('Banner title'); if(!title?.trim())return; const imageUrl=await askInput('HTTPS image URL'); if(!imageUrl?.trim())return; const placement=await askInput('Placement: home, category, or campaign','home'); if(!placement)return; const startsAt=await askInput('Start time (ISO 8601)',new Date().toISOString()); if(!startsAt)return; const endsAt=await askInput('End time (ISO 8601)',new Date(Date.now()+7*86400000).toISOString()); if(!endsAt)return; const targetUrl=await askInput('Target URL (optional, HTTPS or app path)',''); const altText=await askInput('Accessible image description (optional)',''); try { await api('/admin/central/banners',json('POST',{title,imageUrl,placement:placement.trim().toLowerCase(),startsAt,endsAt,targetUrl:targetUrl||null,altText:altText||null,isActive:true}),token); setNotice('Banner saved.'); await loadSection(); } catch(err) { setNotice((err as Error).message||'Banner could not be saved.'); } }
  async function createCampaign() { if(!token)return; const name=await askInput('Campaign name'); if(!name?.trim())return; const description=await askInput('Description (optional)')||''; const couponCode=await askInput('Linked coupon code (optional)','')||'';const audience=await askInput('Audience: All, NewCustomers, ReturningCustomers, InactiveCustomers','All');if(!audience)return;const budgetText=await askInput('Budget in INR (optional)','');if(budgetText===null)return;const budget=budgetText.trim()?Number(budgetText):null;if(budget!==null&&(!Number.isFinite(budget)||budget<0))return;const startsAt=await askInput('Starts at (ISO 8601)',new Date().toISOString());if(!startsAt)return;const endsAt=await askInput('Ends at (ISO 8601)',new Date(Date.now()+7*86400000).toISOString());if(!endsAt)return; try { await api('/admin/central/campaigns',json('POST',{name,description,couponCode:couponCode||null,audience,budget,startsAt,endsAt,isActive:true}),token); setNotice('Campaign created.'); await loadSection(); } catch(err) { setNotice((err as Error).message||'Campaign could not be created.'); } }
  async function createPayout() { if(!token)return; const payeeType=await askInput('Payee type (Rider, Picker, Store, Supplier)'); if(!payeeType?.trim())return; const payeeId=await askInput('Partner record ID'); if(!payeeId?.trim())return; const amount=Number(await askInput('Amount in INR')); if(!Number.isFinite(amount)||amount<=0)return; const note=await askInput('Payout reason / note (optional)')||''; try { await api('/admin/central/payouts',json('POST',{payeeType,payeeId,amount,note}),token); setNotice('Payout prepared for the verified connected account.'); await loadSection(); } catch(err) { setNotice((err as Error).message||'Payout could not be prepared.'); } }
  async function applyAnalytics(from:string,to:string,storeId:string) { if(!token)return; const fromDate=new Date(`${from}T00:00:00.000Z`);const toDate=new Date(`${to}T23:59:59.999Z`);if(Number.isNaN(fromDate.valueOf())||Number.isNaN(toDate.valueOf())||toDate<=fromDate){setNotice('Choose a valid date range.');return;}setLoading(true);setError('');try{const params=new URLSearchParams({from:fromDate.toISOString(),to:toDate.toISOString()});if(storeId.trim())params.set('storeId',storeId.trim());setRows([await api<Row>(`/admin/central/analytics?${params.toString()}`,{},token)]);}catch(err){setError((err as Error).message||'Analytics could not be loaded.');}finally{setLoading(false);}}

  return { openZoneEditor, saveZone, createCity, createStaffMember, onboardPayee, act, submitForm, createNotification, createBanner, createCampaign, createRiderOffer, createPayout, applyAnalytics };
}
