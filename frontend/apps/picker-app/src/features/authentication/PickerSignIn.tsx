import { useState, type FormEvent } from 'react';
import { api, saveSession } from '../../services/api';

type OtpChallenge = { challengeId: string; demoCode?: string; expiresAt?: string };
type PickerLogin = { accessToken: string; userId: string; name: string; role: string };

export function PickerSignIn({ onSignedIn }: { onSignedIn: () => void }) {
  const [phone, setPhone] = useState('');
  const [code, setCode] = useState('');
  const [challenge, setChallenge] = useState<OtpChallenge | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError('');
    try {
      if (!challenge) {
        const digits = phone.replace(/\D/g, '');
        const normalizedPhone = digits.length === 12 && digits.startsWith('91') ? digits.slice(2) : digits;
        const result = await api<OtpChallenge>('/identity/otp/request', { phone: normalizedPhone });
        setChallenge(result);
        if (result.demoCode) setCode(result.demoCode);
      } else {
        const session = await api<PickerLogin>('/identity/otp/verify', { challengeId: challenge.challengeId, code });
        if (session.role.toLowerCase() !== 'picker') throw new Error('This account is not registered as a picker.');
        saveSession(session);
        localStorage.setItem('minto_session', JSON.stringify(session));
        onSignedIn();
      }
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not sign in. Please retry.');
    } finally {
      setBusy(false);
    }
  }

  return <main className="auth-layout">
    <form className="signin-card" onSubmit={submit}>
      <div className="picker-mark">m</div>
      <small className="eyebrow">MINTO PICKER</small>
      <h1>Good picks make a good day.</h1>
      <p>Sign in with your registered mobile number to start a shift and prepare customer orders.</p>
      <label>Mobile number<input type="tel" autoComplete="tel" inputMode="numeric" pattern="[0-9 +()-]{10,18}" required disabled={Boolean(challenge)} value={phone} onChange={event => setPhone(event.target.value)} placeholder="10-digit mobile number"/></label>
      {challenge && <label>One-time password<input type="text" inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength={6} required value={code} onChange={event => setCode(event.target.value.replace(/\D/g, '').slice(0, 6))} placeholder="Enter 6-digit OTP"/></label>}
      {error && <p className="error" role="alert">{error}</p>}
      <button className="button-primary" disabled={busy}>{busy ? 'Please wait…' : challenge ? 'Verify and sign in' : 'Send sign-in code'}<span aria-hidden="true">→</span></button>
      {challenge && <button type="button" className="signout" onClick={() => { setChallenge(null); setCode(''); setError(''); }}>Use a different number</button>}
      {challenge?.demoCode && <small className="hint">Development OTP: {challenge.demoCode}</small>}
      <small className="hint">Enter the phone number registered to your picker account.</small>
    </form>
    <aside className="auth-story">
      <div className="story-orbit story-orbit-one"/><div className="story-orbit story-orbit-two"/>
      <div className="story-copy"><span className="story-tag">FULFILMENT WORKSPACE</span>
        <h2>Every order deserves a careful pick.</h2>
        <p>Verify each item, check freshness, and hand every bag to the rider with confidence.</p>
      </div>
      <div className="story-steps"><div><b>01</b><span>Pick accurately</span></div><div><b>02</b><span>Check quality</span></div><div><b>03</b><span>Ready for handover</span></div></div>
      <small className="story-footer"><i/> MINTO STORE OPERATIONS <span>LOCAL DEVELOPMENT</span></small>
    </aside>
  </main>;
}
