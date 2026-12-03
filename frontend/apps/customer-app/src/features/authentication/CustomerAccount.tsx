import { useEffect, useState, type FormEvent } from 'react';

type CustomerSession = {
  accessToken: string;
  userId: string;
  name: string;
  email: string;
  role: string;
};

type Challenge = { challengeId: string; demoCode?: string };
const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5080/api/v1';

async function request<T>(path: string, body: unknown): Promise<T> {
  const response = await fetch(`${API_BASE}${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });
  if (!response.ok) {
    const result = await response.json().catch(() => ({}));
    throw new Error(result.detail || result.error || result.title || 'Unable to continue. Please try again.');
  }
  return response.json();
}

export function CustomerAccount({ session, initialMessage = '', onSignedIn, onSignOut }: {
  session: CustomerSession | null;
  initialMessage?: string;
  onSignedIn: (session: CustomerSession) => void;
  onSignOut: () => void;
}) {
  const [isRegistration, setIsRegistration] = useState(false);
  const [challenge, setChallenge] = useState<Challenge | null>(null);
  const [phone, setPhone] = useState('');
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [code, setCode] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => { if (initialMessage) setError(initialMessage); }, [initialMessage]);

  async function sendCode(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError('');
    try {
      const result = await request<Challenge>(isRegistration ? '/identity/customer/onboarding/otp' : '/identity/otp/request',
        isRegistration ? { fullName: name.trim(), phone, email: email.trim() || null } : { phone });
      setChallenge(result);
      setCode(result.demoCode || '');
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Unable to send a code.');
    } finally {
      setBusy(false);
    }
  }

  async function verifyCode(event: FormEvent) {
    event.preventDefault();
    if (!challenge) return;
    setBusy(true);
    setError('');
    try {
      const result = await request<CustomerSession>('/identity/otp/verify', { challengeId: challenge.challengeId, code });
      if (result.role.toLowerCase() !== 'customer') throw new Error('This phone number is not registered as a customer. Choose “Create account” to register a customer profile.');
      onSignedIn(result);
      setChallenge(null);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'That code could not be verified.');
    } finally {
      setBusy(false);
    }
  }

  if (session) return <section className="account-card">
    <small className="kicker">YOUR MINTO ACCOUNT</small><h1>Hello, {session.name}</h1>
    <p>You’re signed in and ready to place an order.</p>
    <button className="primary-button full" onClick={onSignOut}>Sign out</button>
  </section>;

  return <section className="account-card">
    <small className="kicker">GOOD TO HAVE YOU HERE</small>
    <h1>{challenge ? 'Verify your number' : isRegistration ? 'Create your account' : 'Sign in to Minto'}</h1>
    <p>{challenge ? 'Enter the one-time code sent to your mobile.' : 'Sign in with your mobile number to manage your basket and orders.'}</p>
    {!challenge ? <form onSubmit={sendCode}>
      {isRegistration && <>
        <label>Full name<input required minLength={2} maxLength={100} value={name} onChange={event => setName(event.target.value)} autoComplete="name"/></label>
        <label>Email address (optional)<input type="email" value={email} onChange={event => setEmail(event.target.value)} autoComplete="email"/></label>
      </>}
      <label>Mobile number<div className="phone-input"><b>🇮🇳 +91</b><input required inputMode="numeric" autoComplete="tel-national" placeholder="10-digit mobile number" pattern="[0-9]{10}" value={phone} onChange={event => setPhone(event.target.value)}/></div></label>
      {error && <p className="form-message" role="alert">{error}</p>}
      <button className="primary-button full" disabled={busy}>{busy ? 'Please wait…' : 'Continue →'}</button>
      <p className="form-message">{isRegistration ? 'New to Minto? We’ll create your customer account after phone verification.' : 'Development sign-in displays a test OTP after you continue.'}</p>
      <button type="button" className="plain-button" onClick={() => { setIsRegistration(value => !value); setError(''); }}>
        {isRegistration ? 'Already registered? Sign in' : 'New customer? Create account'}
      </button>
    </form> : <form onSubmit={verifyCode}>
      <label>One-time code<input required inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength={6} value={code} onChange={event => setCode(event.target.value)}/></label>
      {challenge.demoCode && <p className="form-message">Development OTP: <b>{challenge.demoCode}</b></p>}
      {error && <p className="form-message" role="alert">{error}</p>}
      <button className="primary-button full" disabled={busy}>{busy ? 'Verifying…' : 'Verify and continue →'}</button>
      <button type="button" className="plain-button" onClick={() => { setChallenge(null); setError(''); }}>Change number</button>
    </form>}
  </section>;
}
