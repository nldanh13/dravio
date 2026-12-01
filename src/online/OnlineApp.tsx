import { useEffect, useMemo, useState, useSyncExternalStore } from 'react';
import type { FormEvent } from 'react';
import { RestOnlineApi } from './onlineApi';
import { OnlineGame } from './onlineGame';
import { MICRO_PER_G } from '../data/economy';
import { LanguageContext, useTranslation } from '../i18n';
import type { LanguageCode } from '../types/game';

const api = RestOnlineApi.configured(import.meta.env.VITE_DRAVIO_SUPABASE_URL, import.meta.env.VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY);
export function OnlineApp() {
  const [lang, setLang] = useState<LanguageCode>('vi');
  const game = useMemo(() => api ? new OnlineGame(api) : null, []);
  return <LanguageContext.Provider value={lang}>
    <main>
      <header><h1>Dravio</h1><button type="button" onClick={() => setLang(l => l === 'vi' ? 'en' : 'vi')}>{lang === 'vi' ? 'English' : 'Tiếng Việt'}</button></header>
      {game ? <OnlineScreen game={game} /> : <Unavailable />}
    </main>
  </LanguageContext.Provider>;
}
function Unavailable() {
  const { t } = useTranslation();
  return <p role="alert">{t('net.config')}</p>;
}
function OnlineScreen({ game }: { game: OnlineGame }) {
  const { t, n } = useTranslation();
  const view = useSyncExternalStore(game.subscribe, game.snapshot);
  useEffect(() => {
    const tick = () => { if (!document.hidden && navigator.onLine) void game.check(); };
    const reconnect = () => { if (!document.hidden && navigator.onLine) void game.check(true); };
    const disconnect = () => game.disconnected();
    const timer = window.setInterval(tick, 2000);
    window.addEventListener('online', reconnect);
    window.addEventListener('offline', disconnect);
    document.addEventListener('visibilitychange', reconnect);
    return () => { window.clearInterval(timer); window.removeEventListener('online', reconnect); window.removeEventListener('offline', disconnect); document.removeEventListener('visibilitychange', reconnect); };
  }, [game]);
  function login(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const data = new FormData(e.currentTarget);
    e.currentTarget.reset();
    void game.login(String(data.get('email') ?? '').trim(), String(data.get('password') ?? ''));
  }
  return <section aria-label={t('net.title')}>
    <h2>{t('net.title')}</h2>
    <p role="status">{t('net.' + view.phase)}</p>
    {view.phase === 'login' && <>
      {view.error && <p role="alert">{t('net.loginError')}</p>}
      <form onSubmit={login}>
        <label>{t('net.email')} <input type="email" name="email" autoComplete="username" required disabled={view.busy} /></label>
        <label>{t('net.password')} <input type="password" name="password" autoComplete="current-password" required disabled={view.busy} /></label>
        <button type="submit" disabled={view.busy}>{t('net.signIn')}</button>
      </form>
    </>}
    {view.wallet && <>
      <p>{t('net.gold', { n: n(view.wallet.gold / MICRO_PER_G) })}</p>
      <p>{t('net.availableGold', { n: n(view.wallet.available / MICRO_PER_G) })}</p>
      <button type="button" disabled={view.phase !== 'ready' || view.busy || view.wallet.available === 0} onClick={() => { void game.collect(); }}>{t('net.collect')}</button>
    </>}
    {(view.phase === 'occupied' || view.phase === 'sessionEnded') && <button type="button" disabled={view.busy} onClick={() => { if (window.confirm(t('net.takeoverConfirm'))) void game.takeover(); }}>{t('net.takeover')}</button>}
    {view.phase !== 'login' && <button type="button" disabled={view.busy} onClick={() => { void game.logout(); }}>{t('net.logout')}</button>}
    <p className="muted">{t('net.pilot')}</p>
  </section>;
}
