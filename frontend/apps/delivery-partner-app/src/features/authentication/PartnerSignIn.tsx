import { useEffect, useState, type FormEvent } from 'react';
import { api, saveSession } from '../../services/api';

export function PartnerSignIn({ onSignedIn, initialMessage = '' }: { onSignedIn: () => void; initialMessage?: string }) {
  const [phone, setPhone] = useState(''); const [fullName, setFullName] = useState(''); const [code, setCode] = useState(''); const [challenge, setChallenge] = useState(''); const [registering, setRegistering] = useState(false); const [error, setError] = useState(''); const [busy, setBusy] = useState(false);
  useEffect(() => { if (initialMessage) setError(initialMessage); }, [initialMessage]);
  async function submit(event: FormEvent) {
    event.preventDefault(); setBusy(true); setError('');
    try {
      if (!challenge) { const result = await api<{ challengeId: string; demoCode?: string }>(registering ? '/identity/rider-onboarding/otp' : '/identity/otp/request', registering ? { phone, fullName } : { phone }); setChallenge(result.challengeId); if (result.demoCode) setCode(result.demoCode); }
      else { const session = await api<{ accessToken: string; userId: string; name: string; role: string }>('/identity/otp/verify', { challengeId: challenge, code }); if (session.role.toLowerCase() !== 'rider') throw new Error('This account is not registered as a delivery partner.'); saveSession(session); localStorage.setItem('minto_session', JSON.stringify(session)); onSignedIn(); }
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'Could not sign in. Please retry.'); }
    finally { setBusy(false); }
  }
  return <main className="auth-layout">
    <form className="signin-card" onSubmit={submit}>
      <div className="rider-logo">m</div><small className="eyebrow">MINTO DELIVERY PARTNER</small>
      <h1>{challenge ? 'Verify your number' : registering ? 'Apply to deliver with MINTO.' : 'Your next delivery starts here.'}</h1>
      <p>{challenge ? 'Enter the one-time code sent to your mobile number.' : registering ? 'Create your rider account, then complete the verification steps.' : 'Sign in to manage your shift, deliveries and updates.'}</p>
      {!challenge && registering && <label>Full legal name<input required minLength={2} maxLength={100} autoComplete="name" value={fullName} onChange={event => setFullName(event.target.value)} placeholder="As shown on your identity documents"/></label>}
      <label>Mobile number<div className="phone-field"><b>🇮🇳 +91</b><input required inputMode="numeric" autoComplete="tel" pattern="[0-9]{10}" maxLength={10} value={phone} onChange={event => setPhone(event.target.value.replace(/\D/g, '').slice(0, 10))} placeholder="10-digit number" disabled={!!challenge}/></div></label>
      {challenge && <label>One-time code<input required inputMode="numeric" autoComplete="one-time-code" maxLength={6} value={code} onChange={event => setCode(event.target.value.replace(/\D/g, '').slice(0, 6))} placeholder="Enter OTP"/></label>}
      {error && <p className="error-message" role="alert">{error}</p>}
      <button className="button-primary" disabled={busy}>{busy ? 'Please wait…' : challenge ? 'Verify and continue' : 'Send verification code'}<span aria-hidden="true">→</span></button>
      {challenge && <button type="button" className="change-number" onClick={() => { setChallenge(''); setCode(''); setError(''); }}>Use a different number</button>}
      {!challenge && <button type="button" className="change-number" onClick={() => { setRegistering(value => !value); setError(''); }}>{registering ? 'Already a partner? Sign in' : 'New to MINTO? Apply as a delivery partner'}</button>}
      <small className="hint">OTP delivery is provided by the configured identity service.</small>
    </form>
    <aside className="rider-auth-story">
      <div className="rider-story-orbit"/><small className="rider-story-tag">DELIVERY PARTNER WORKSPACE</small>
      <div><h2>Every handoff moves the day forward.</h2><p>Accept a store assignment, confirm pickup, and complete delivery with customer verification.</p></div>
      <div className="rider-flow"><span><b>01</b> Accept order</span><span><b>02</b> Confirm pickup</span><span><b>03</b> Verify delivery</span></div>
      <small className="rider-story-footer"><i/> MINTO LOCAL OPERATIONS</small>
    </aside>
  </main>;
}
