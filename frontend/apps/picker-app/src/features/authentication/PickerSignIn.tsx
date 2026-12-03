import { useState, type FormEvent } from 'react';
import { api, saveSession } from '../../services/api';
export function PickerSignIn({ onSignedIn }: { onSignedIn: () => void }) {
  const [email,setEmail]=useState('picker@minto.local');const [password,setPassword]=useState('Minto@123');const [error,setError]=useState('');const [busy,setBusy]=useState(false);
  async function submit(event:FormEvent){event.preventDefault();setBusy(true);setError('');try{const session=await api<{accessToken:string;userId:string;name:string;role:string}>('/identity/login',{email:email.trim(),password});if(session.role.toLowerCase()!=='picker')throw new Error('This account is not registered as a picker.');saveSession(session);localStorage.setItem('minto_session',JSON.stringify(session));onSignedIn()}catch(cause){setError(cause instanceof Error?cause.message:'Could not sign in. Please retry.')}finally{setBusy(false)}}
  return <main className="auth-layout">
    <form className="signin-card" onSubmit={submit}>
      <div className="picker-mark">m</div>
      <small className="eyebrow">MINTO PICKER</small>
      <h1>Good picks make a good day.</h1>
      <p>Sign in to start a shift and prepare customer orders.</p>
      <label>Email address<input type="email" autoComplete="username" required value={email} onChange={e => setEmail(e.target.value)}/></label>
      <label>Password<input type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)}/></label>
      {error && <p className="error" role="alert">{error}</p>}
      <button className="button-primary" disabled={busy}>{busy ? 'Signing in…' : 'Sign in to your store'}<span aria-hidden="true">→</span></button>
      <small className="hint">Demo access: picker@minto.local · Minto@123</small>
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
  </main>
}
