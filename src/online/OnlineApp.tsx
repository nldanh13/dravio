import { useEffect, useMemo, useState, useSyncExternalStore } from 'react';
import type { FormEvent } from 'react';
import type { OnlineDragon } from './onlineApi';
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
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const tick = () => { if (!document.hidden) { setNow(Date.now()); if (navigator.onLine) void game.check(); } };
    const reconnect = () => { if (!document.hidden && navigator.onLine) void game.check(true); };
    const disconnect = () => game.disconnected();
    const timer = window.setInterval(tick, 1000);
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
    {view.actionError && <p role="alert">{t('net.actionError')}</p>}
    {view.wallet && <>
      <h3>{t('net.dragons')}</h3>
      {view.wallet.dragons.map(d => <DragonRow key={d.id + ':' + d.revision} dragon={d} elapsedMs={Math.max(0, now - view.receivedAt)} disabled={view.phase !== 'ready' || view.busy} game={game} />)}
      <p>{t('net.gold', { n: n(view.wallet.gold / MICRO_PER_G) })}</p>
      <p>{t('net.availableGold', { n: n(view.wallet.available / MICRO_PER_G) })}</p>
      <button type="button" disabled={view.phase !== 'ready' || view.busy || view.wallet.available === 0} onClick={() => { void game.collect(); }}>{t('net.collect')}</button>
    </>}
    {(view.phase === 'occupied' || view.phase === 'sessionEnded') && <button type="button" disabled={view.busy} onClick={() => { if (window.confirm(t('net.takeoverConfirm'))) void game.takeover(); }}>{t('net.takeover')}</button>}
    {view.phase !== 'login' && <button type="button" disabled={view.busy} onClick={() => { void game.logout(); }}>{t('net.logout')}</button>}
    <p className="muted">{t('net.pilot')}</p>
  </section>;
}

function DragonRow({ dragon, disabled, game, elapsedMs }: { dragon: OnlineDragon; disabled: boolean; game: OnlineGame; elapsedMs: number }) {
  const { t, n } = useTranslation();
  const [name, setName] = useState(dragon.nickname ?? '');
  function rename(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const clean = name.normalize('NFC').trim();
    void game.rename(dragon.id, clean || null);
  }
  const stage = dragon.xpSec >= dragon.growthSec ? 'adult' : dragon.xpSec * 100 >= dragon.growthSec * 35 ? 'juvenile' : 'baby';
  const feedWait = Math.max(0, Math.ceil((dragon.feedWaitMs - elapsedMs) / 1000));
  const petWait = Math.max(0, Math.ceil((dragon.petWaitMs - elapsedMs) / 1000));
  return <article>
    <h4>{dragon.nickname ?? t('species.' + dragon.speciesId)}</h4>
    <p>{t('species.' + dragon.speciesId)} · {t('net.bond', { n: n(dragon.bond) })}</p>
    <p>{t('stage.' + stage)} · {t('net.growth', { xp: n(dragon.xpSec), max: n(dragon.growthSec) })}</p>
    <progress value={dragon.xpSec} max={dragon.growthSec} aria-label={t('net.growth', { xp: n(dragon.xpSec), max: n(dragon.growthSec) })} />
    <p>{t('net.dailyBond', { n: n(dragon.bondDaily) })}</p>
    {dragon.speciesId === 'emberling' && <div className="row">
      <button type="button" disabled={disabled || feedWait > 0} onClick={() => { void game.care(dragon.id, 'feed'); }}>{feedWait > 0 ? t('net.feedWait', { n: feedWait }) : t('net.feed')}</button>
      <button type="button" disabled={disabled || petWait > 0} onClick={() => { void game.care(dragon.id, 'pet'); }}>{petWait > 0 ? t('net.petWait', { n: petWait }) : t('net.pet')}</button>
    </div>}
    <form onSubmit={rename}>
      <label>{t('net.nickname')} <input value={name} disabled={disabled} maxLength={48} onChange={e => setName(e.target.value)} /></label>
      <button type="submit" disabled={disabled || name.trim() === (dragon.nickname ?? '') || [...name.normalize('NFC').trim()].length > 24}>{t('net.rename')}</button>
    </form>
  </article>;
}
