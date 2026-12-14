import { useEffect, useState, type FormEvent } from 'react';
import { ArrowRight, Command, LockKeyhole, ShieldCheck } from 'lucide-react';
import { api } from '../../services/api';
import type { Session } from '../../types';

type AdminAuthConfig = { enabled: boolean; authority?: string; clientId?: string; redirectUri?: string; requiredAcr?: string };
type OidcMetadata = { issuer: string; authorization_endpoint: string; token_endpoint: string; jwks_uri: string };
type OidcTransaction = { state: string; nonce: string; verifier: string; config: AdminAuthConfig; metadata: OidcMetadata };
const transactionKey = 'minto_admin_oidc_transaction';
const b64url = (bytes: Uint8Array) => btoa(String.fromCharCode(...bytes)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '');
const randomText = (size = 32) => b64url(crypto.getRandomValues(new Uint8Array(size)));
const decodePart = (value: string) => JSON.parse(new TextDecoder().decode(Uint8Array.from(atob(value.replace(/-/g, '+').replace(/_/g, '/') + '='.repeat((4-value.length%4)%4)), c => c.charCodeAt(0)))) as Record<string, unknown>;
const decodeBytes = (value: string) => Uint8Array.from(atob(value.replace(/-/g, '+').replace(/_/g, '/') + '='.repeat((4-value.length%4)%4)), c => c.charCodeAt(0));

async function verifyIdToken(token: string, transaction: OidcTransaction) {
  const parts = token.split('.');
  if (parts.length !== 3) throw new Error('The identity provider returned an invalid ID token.');
  const header = decodePart(parts[0]); const claims = decodePart(parts[1]);
  if (header.alg !== 'RS256' || typeof header.kid !== 'string') throw new Error('The identity provider used an unsupported ID token signature.');
  const now = Math.floor(Date.now()/1000);
  const audiences = Array.isArray(claims.aud) ? claims.aud : [claims.aud];
  if (claims.iss !== transaction.metadata.issuer || !audiences.includes(transaction.config.clientId) || (audiences.length > 1 && claims.azp !== transaction.config.clientId) || claims.nonce !== transaction.nonce || typeof claims.iat !== 'number' || claims.iat > now + 60 || typeof claims.exp !== 'number' || claims.exp <= now || (typeof claims.nbf === 'number' && claims.nbf > now) || claims.acr !== transaction.config.requiredAcr)
    throw new Error('The administrator identity, login state, or MFA assurance did not match policy.');
  const response = await fetch(transaction.metadata.jwks_uri);
  if (!response.ok) throw new Error('Could not load identity-provider signing keys.');
  const jwks = await response.json() as { keys?: (JsonWebKey & { kid?: string })[] };
  const key = jwks.keys?.find(candidate => candidate.kid === header.kid);
  if (!key) throw new Error('The identity-provider signing key was not found.');
  const publicKey = await crypto.subtle.importKey('jwk', key, { name: 'RSASSA-PKCS1-v1_5', hash: 'SHA-256' }, false, ['verify']);
  const valid = await crypto.subtle.verify({ name: 'RSASSA-PKCS1-v1_5' }, publicKey, decodeBytes(parts[2]), new TextEncoder().encode(parts[0] + '.' + parts[1]));
  if (!valid) throw new Error('The identity-provider ID token signature is invalid.');
  return claims;
}

export function LoginPage({ onLogin }: { onLogin: (session: Session) => void }) {
  const [email, setEmail] = useState(''); const [password, setPassword] = useState(''); const [error, setError] = useState(''); const [busy, setBusy] = useState(false); const [config, setConfig] = useState<AdminAuthConfig | null>(null);
  useEffect(() => { let active=true; void api<AdminAuthConfig>('/identity/admin-auth-config').then(value=>{if(active)setConfig(value);}).catch(cause=>{if(active)setError((cause as Error).message||'Could not load administrator sign-in configuration.');}); return ()=>{active=false;}; }, []);
  async function startOidc() {
    if(!config?.enabled||!config.authority||!config.clientId||!config.redirectUri||!config.requiredAcr)throw new Error('Production MFA sign-in configuration is incomplete.');
    setBusy(true);setError('');
    const authority=config.authority.replace(/\/$/,'');
    const metadataResponse=await fetch(authority+'/.well-known/openid-configuration');
    if(!metadataResponse.ok)throw new Error('Could not load identity-provider discovery metadata.');
    const metadata=await metadataResponse.json() as OidcMetadata;
    if(metadata.issuer.replace(/\/$/,'')!==authority)throw new Error('The identity-provider issuer does not match the configured authority.');
    if(!metadata.authorization_endpoint.startsWith('https://')||!metadata.token_endpoint.startsWith('https://')||!metadata.jwks_uri.startsWith('https://'))throw new Error('The identity provider must use HTTPS endpoints.');
    const verifier=randomText(48); const digest=await crypto.subtle.digest('SHA-256',new TextEncoder().encode(verifier)); const state=randomText(); const nonce=randomText();
    const transaction:OidcTransaction={state,nonce,verifier,config,metadata}; sessionStorage.setItem(transactionKey,JSON.stringify(transaction));
    const url=new URL(metadata.authorization_endpoint); url.searchParams.set('client_id',config.clientId); url.searchParams.set('redirect_uri',config.redirectUri); url.searchParams.set('response_type','code'); url.searchParams.set('scope','openid profile email'); url.searchParams.set('state',state); url.searchParams.set('nonce',nonce); url.searchParams.set('code_challenge',b64url(new Uint8Array(digest))); url.searchParams.set('code_challenge_method','S256'); url.searchParams.set('acr_values',config.requiredAcr); url.searchParams.set('prompt','login');
    window.location.assign(url.toString());
  }
  useEffect(() => {
    if(!config?.enabled)return;
    const current=new URL(window.location.href); const code=current.searchParams.get('code'); if(!code)return;
    const state=current.searchParams.get('state'); const providerError=current.searchParams.get('error');
    window.history.replaceState({},document.title,window.location.pathname);
    if(providerError){setError('The identity-provider sign-in was cancelled or rejected.');return;}
    void (async()=>{
      setBusy(true);setError('');
      try {
        const raw=sessionStorage.getItem(transactionKey); sessionStorage.removeItem(transactionKey);
        if(!raw)throw new Error('The sign-in session expired. Start again.');
        const transaction=JSON.parse(raw) as OidcTransaction;
        if(!state||state!==transaction.state)throw new Error('The sign-in state check failed. Start again.');
        const form=new URLSearchParams({grant_type:'authorization_code',client_id:transaction.config.clientId!,code,redirect_uri:transaction.config.redirectUri!,code_verifier:transaction.verifier});
        const tokenResponse=await fetch(transaction.metadata.token_endpoint,{method:'POST',headers:{'Content-Type':'application/x-www-form-urlencoded'},body:form});
        if(!tokenResponse.ok)throw new Error('The identity provider rejected the authorization code.');
        const tokens=await tokenResponse.json() as {access_token?:string;id_token?:string};
        if(!tokens.access_token||!tokens.id_token)throw new Error('The identity provider did not return required tokens.');
        const claims=await verifyIdToken(tokens.id_token,transaction);
        const identity=await api<{userId:string;email:string;role:string;name:string}>('/identity/me',{headers:{Authorization:'Bearer '+tokens.access_token}},tokens.access_token);
        if(identity.role.toLowerCase()!=='admin')throw new Error('This workspace is restricted to administrator accounts.');
        if(claims.sub!==identity.userId)throw new Error('The identity-provider subject does not match the API account.');
        onLogin({accessToken:tokens.access_token,userId:identity.userId,email:identity.email,name:identity.name,role:identity.role});
      }catch(cause){setError(cause instanceof Error?cause.message:'Administrator sign-in failed.');}
      finally{setBusy(false);}
    })();
  },[config,onLogin]);
  async function submit(event: FormEvent) { event.preventDefault(); setBusy(true); setError(''); try { const session = await api<Session>('/identity/login', { method: 'POST', body: JSON.stringify({ email: email.trim(), password }) }); if (session.role.toLowerCase() !== 'admin') throw new Error('This workspace is restricted to administrator accounts.'); onLogin(session); } catch (err) { setError((err as Error).message || 'Unable to sign in. Check your credentials and API connection.'); } finally { setBusy(false); } }
  return <div className="login-grid"><section className="login-panel"><div className="brand login-brand"><span className="brand-mark"><Command size={20}/></span><span><b>minto</b><small>CENTRAL ADMIN</small></span></div><div className="login-content"><span className="eyebrow">ADMINISTRATOR WORKSPACE</span><h1>Welcome back<span>.</span></h1><p>Sign in to monitor and manage Minto operations.</p>{config?.enabled?<div><p>Your organization’s identity provider will verify your account and complete the required MFA challenge.</p><button type="button" className="primary-button" disabled={busy} onClick={()=>void startOidc().catch(cause=>{setError((cause as Error).message);setBusy(false);})}>{busy?'Connecting…':'Continue with secure sign-in'}<ArrowRight size={17}/></button></div>:<form onSubmit={submit}><label>Email address<input type="email" autoComplete="username" value={email} onChange={event=>setEmail(event.target.value)} required/></label><label>Password<input type="password" autoComplete="current-password" value={password} onChange={event=>setPassword(event.target.value)} required/></label><button className="primary-button" disabled={busy}>{busy?'Signing in…':'Continue'}<ArrowRight size={17}/></button></form>}{error&&<div className="form-error" role="alert">{error}</div>}<div className="secure-note"><LockKeyhole size={14}/><ShieldCheck size={14}/>{config?.enabled?'MFA required by your identity provider':'Secure administrator sign-in'}</div></div><div className="login-footer">© {new Date().getFullYear()} Minto · Operations platform</div></section><aside className="login-art"><div className="art-orbit orbit-one"/><div className="art-orbit orbit-two"/><div className="art-content"><span className="art-kicker"><ShieldCheck size={15}/> MINTO OPERATIONS</span><h2>One view.<br/><em>Every operation.</em></h2><p>Keep your stores, teams, orders and customer experience moving together.</p><div className="art-metric"><span className="online-dot"/> Central operations <b>LIVE</b></div></div><span className="art-decoration">M</span></aside></div>;
}
