import { useEffect, useMemo, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { useTranslation } from '../i18n';
import { MICRO_PER_G } from '../data/economy';
import { OnlineClient, OnlineError, onlineConfig } from '../platform/onlineClient';
import { CloudBackupPanel } from './CloudBackupPanel';
import type { PlaySnapshot, PilotWallet, OnlineIdentity } from '../platform/onlineClient';

const config = onlineConfig(import.meta.env.VITE_DRAVIO_SUPABASE_URL, import.meta.env.VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY);

export function OnlineSessionPanel() {
  const { t, n } = useTranslation();
  const client = useMemo(() => config ? new OnlineClient(config) : null, []);
  const [identity, setIdentity] = useState<OnlineIdentity | null>(null);
  const token = identity?.token ?? null;
  const [snapshot, setSnapshot] = useState<PlaySnapshot | null>(null);
  const [wallet, setWallet] = useState<PilotWallet | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [confirm, setConfirm] = useState(false);
  const locked = useRef(false);

  // Poll only a signed-in, visible tab. Never automatically reclaim on focus.
  useEffect(() => {
    if (!client || !token) return;
    let cancelled = false;
    async function refresh() {
      if (!client || !token || cancelled || locked.current || document.hidden) return;
      locked.current = true;
      setBusy(true);
      try {
        const next = await client.status(token);
        const nextWallet = next.status === 'active' ? await client.wallet(token) : null;
        if (!cancelled) { setSnapshot(next); setWallet(nextWallet); setError(null); setConfirm(false); }
      } catch (e) {
        if (!cancelled) {
          setSnapshot(null); setWallet(null); setConfirm(false);
          if (e instanceof OnlineError && e.code === 'auth') setIdentity(null);
          setError('online.unavailable');
        }
      } finally {
        locked.current = false;
        if (!cancelled) setBusy(false);
      }
    }
    const timer = window.setInterval(() => { void refresh(); }, 60000);
    document.addEventListener('visibilitychange', refresh);
    window.addEventListener('focus', refresh);
    window.addEventListener('online', refresh);
    return () => { cancelled = true; window.clearInterval(timer); document.removeEventListener('visibilitychange', refresh); window.removeEventListener('focus', refresh); window.removeEventListener('online', refresh); };
  }, [client, token]);

  if (!client) return null;
  const api = client;
  async function run(task: () => Promise<void>) {
    if (locked.current) return;
    locked.current = true;
    setBusy(true); setError(null);
    try { await task(); }
    catch (e) {
      setSnapshot(null); setWallet(null); setConfirm(false);
      if (e instanceof OnlineError && e.code === 'auth') setIdentity(null);
      setError('online.unavailable');
    } finally { locked.current = false; setBusy(false); }
  }
  async function login(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (locked.current) return;
    const data = new FormData(event.currentTarget);
    const email = String(data.get('email') ?? '').trim();
    const password = String(data.get('password') ?? '');
    event.currentTarget.reset();
    await run(async () => {
      const nextIdentity = await api.login(email, password);
      const nextToken = nextIdentity.token;
      const next = await api.status(nextToken);
      const nextWallet = next.status === 'active' ? await api.wallet(nextToken) : null;
      setSnapshot(next); setWallet(nextWallet); setIdentity(nextIdentity);
    });
  }
  async function refresh() {
    if (!token) return;
    await run(async () => {
      const next = await api.status(token);
      const nextWallet = next.status === 'active' ? await api.wallet(token) : null;
      setSnapshot(next); setWallet(nextWallet); setConfirm(false);
    });
  }
  async function claim() {
    if (!token || !snapshot || (snapshot.status !== 'available' && !(snapshot.status === 'occupied' && confirm))) return;
    await run(async () => {
      setConfirm(false);
      const next = await api.claim(token, snapshot.generation);
      setSnapshot(next); setWallet(null);
      if (next.status === 'active') setWallet(await api.wallet(token));
    });
  }
  async function release() {
    if (!token || snapshot?.status !== 'active') return;
    await run(async () => { setSnapshot(await api.release(token, snapshot.generation)); setWallet(null); setConfirm(false); });
  }
  async function logout() {
    if (!token) return;
    await run(async () => {
      try { await api.logout(token); }
      finally { setIdentity(null); setSnapshot(null); setWallet(null); setConfirm(false); }
    });
  }
  return <section aria-labelledby="online-session-heading">
    <h2 id="online-session-heading">{t('online.title')}</h2>
    <p className="muted">{t('online.note')}</p>
    {error && <p role="alert">{t(error)}</p>}
    {!token ? <form onSubmit={(e) => { void login(e); }}>
      <label>{t('online.email')} <input type="email" name="email" autoComplete="username" required disabled={busy} /></label>
      <label>{t('online.password')} <input type="password" name="password" autoComplete="current-password" required disabled={busy} /></label>
      <button disabled={busy} type="submit">{t('online.login')}</button>
    </form> : <>
      <p role="status">{t('online.' + (snapshot?.status ?? 'unknown'))}</p>
      {snapshot?.status === 'active' && <p>{wallet ? t('online.wallet', { n: n(wallet.goldMicro / MICRO_PER_G) }) : t('online.noWallet')}</p>}
      {snapshot?.status === 'active' && identity && <CloudBackupPanel key={identity.userId + ':' + snapshot.generation} scope={api.accountScope(identity.userId)} client={api} token={token} generation={snapshot.generation} disabled={busy} />}
      <div className="row">
        {snapshot?.status === 'available' && <button disabled={busy} onClick={() => { void claim(); }}>{t('online.claim')}</button>}
        {snapshot?.status === 'occupied' && !confirm && <button disabled={busy} onClick={() => setConfirm(true)}>{t('online.takeover')}</button>}
        {snapshot?.status === 'occupied' && confirm && <>
          <p>{t('online.confirmText')}</p>
          <button disabled={busy} onClick={() => { void claim(); }}>{t('online.confirm')}</button>
          <button disabled={busy} onClick={() => setConfirm(false)}>{t('online.cancel')}</button>
        </>}
        {snapshot?.status === 'active' && <button disabled={busy} onClick={() => { void release(); }}>{t('online.release')}</button>}
        <button disabled={busy} onClick={() => { void refresh(); }}>{t('online.refresh')}</button>
        <button disabled={busy} onClick={() => { void logout(); }}>{t('online.logout')}</button>
      </div>
    </>}
  </section>;
}
