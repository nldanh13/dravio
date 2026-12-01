import { useEffect, useMemo, useState, useSyncExternalStore } from 'react';
import type { FormEvent } from 'react';
import type { OnlineDragon, OriginState, Wallet } from './onlineApi';
import { RestOnlineApi, LAND_BREED_SPECIES } from './onlineApi';
import { OnlineGame } from './onlineGame';
import { OnlineWorld } from './OnlineWorld';
import { AccountPanel } from './AccountPanel';
import { StarterGuide } from './StarterGuide';
import { getSpecies } from '../data/dragons';
import { speciesDistribution, breedFeeG } from '../engine/genetics/breeding';
import { MICRO_PER_G } from '../data/economy';
import { LanguageContext, useTranslation } from '../i18n';
import type { LanguageCode } from '../types/game';

const emailFlows = import.meta.env.VITE_DRAVIO_EMAIL_OTP_ENABLED === 'true';
const api = RestOnlineApi.configured(import.meta.env.VITE_DRAVIO_SUPABASE_URL, import.meta.env.VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY, import.meta.env.MODE === 'local-e2e');
export function OnlineApp() {
  const [lang, setLang] = useState<LanguageCode>('vi');
  const game = useMemo(() => api ? new OnlineGame(api) : null, []);
  return <LanguageContext.Provider value={lang}>
    <main className="sanctuary-shell">
      <header className="sanctuary-hud"><div className="sanctuary-brand"><span className="brand-crest" aria-hidden="true">✦</span><h1>Dravio</h1></div><button type="button" onClick={() => setLang(l => l === 'vi' ? 'en' : 'vi')}>{lang === 'vi' ? 'English' : 'Tiếng Việt'}</button></header>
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
  const wallet = view.wallet;
  const [accountOpen,setAccountOpen] = useState(false);
  const [now, setNow] = useState(() => Date.now());
  const [connected,setConnected] = useState(() => navigator.onLine);
  const rateWait = Math.max(0, Math.ceil((view.rateUntil - now) / 1000));
  useEffect(() => {
    const tick = () => { if (!document.hidden) { setNow(Date.now()); if (navigator.onLine) void game.check(); } };
    const reconnect = () => { setConnected(navigator.onLine); if (!document.hidden && navigator.onLine) void game.check(true); };
    const disconnect = () => { setConnected(false); game.disconnected(); };
    if (!navigator.onLine) game.disconnected();
    const timer = window.setInterval(tick, 1000);
    window.addEventListener('online', reconnect);
    window.addEventListener('offline', disconnect);
    document.addEventListener('visibilitychange', reconnect);
    return () => { window.clearInterval(timer); window.removeEventListener('online', reconnect); window.removeEventListener('offline', disconnect); document.removeEventListener('visibilitychange', reconnect); };
  }, [game]);
  function login(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!connected) return;
    const data = new FormData(e.currentTarget);
    e.currentTarget.reset();
    void game.login(String(data.get('email') ?? '').trim(), String(data.get('password') ?? ''));
  }
  return <section className="online-shell-content" aria-label={t('net.title')}>
    <h2>{t('net.title')}</h2>
    <p role="status">{rateWait > 0 ? t('net.rateLimit', {n:n(rateWait)}) : t('net.' + view.phase)}</p>
    {view.phase === 'login' && !connected && <p role="alert">{t('net.offlineLogin')}</p>}
    {view.phase === 'login' && view.logoutUnconfirmed && <p role="alert">{t('account.logoutUnconfirmed')}</p>}
    {view.phase === 'login' && accountOpen && emailFlows && api && <AccountPanel api={api} now={now} close={()=>setAccountOpen(false)} />}
    {view.phase === 'login' && !accountOpen && <>
      {view.error && <p role="alert">{t('net.loginError')}</p>}
      <form onSubmit={login}>
        <label>{t('net.email')} <input type="email" name="email" autoComplete="username" required disabled={view.busy} /></label>
        <label>{t('net.password')} <input type="password" name="password" autoComplete="current-password" required disabled={view.busy} /></label>
        <button type="submit" disabled={!connected || view.busy || rateWait > 0}>{t('net.signIn')}</button>
      </form>
      {emailFlows && <button type="button" disabled={view.busy || rateWait > 0} onClick={()=>setAccountOpen(true)}>{t('account.title')}</button>}
    </>}
    {view.actionError && <p role="alert">{t('net.actionError')}</p>}
    {wallet && <>
      <div className="online-wallet-bar sanctuary-hud">
        <div className="resource-medallion"><span className="resource-coin" aria-hidden="true">G</span><strong>{t('net.gold', { n: n(wallet.gold / MICRO_PER_G) })}</strong></div>
        <div className="resource-medallion"><span className="resource-leaf" aria-hidden="true">✦</span><strong>{t('net.capacity',{n:n(wallet.origin.occupied),max:n(wallet.origin.capacity)})}</strong></div>
        <span>{t('net.availableGold', { n: n(wallet.available / MICRO_PER_G) })}</span>
        <button type="button" disabled={view.phase !== 'ready' || view.busy || wallet.available === 0} onClick={() => { void game.collect(); }}>{t('net.collect')}</button>
      </div>
      <StarterGuide wallet={wallet} />
      <OnlineWorld wallet={wallet} game={game} disabled={view.phase !== 'ready' || view.busy} elapsedMs={Math.max(0, now - view.receivedAt)} />
      <details className="sanctuary-drawer"><summary>{t('net.origin')}</summary><OriginPanel origin={wallet.origin} game={game} disabled={view.phase !== 'ready' || view.busy} /></details>
      <details className="sanctuary-drawer"><summary>{t('net.incubator')}</summary><EggPanel wallet={wallet} game={game} elapsedMs={Math.max(0, now - view.receivedAt)} disabled={view.phase !== 'ready' || view.busy} /></details>
      <details className="sanctuary-drawer"><summary>{t('net.breed')}</summary><BreedPanel wallet={wallet} game={game} elapsedMs={Math.max(0, now - view.receivedAt)} disabled={view.phase !== 'ready' || view.busy} /></details>
      <details className="sanctuary-drawer"><summary>{t('net.dragons')}</summary><section className="online-roster">
      {wallet.dragons.map(d => <DragonRow key={d.id + ':' + d.revision} dragon={d} origin={wallet.origin} elapsedMs={Math.max(0, now - view.receivedAt)} disabled={view.phase !== 'ready' || view.busy} game={game} />)}
      </section></details>
    </>}
    {(view.phase === 'occupied' || view.phase === 'sessionEnded') && <button type="button" disabled={!connected || view.busy || rateWait > 0} onClick={() => { if (window.confirm(t('net.takeoverConfirm'))) void game.takeover(); }}>{t('net.takeover')}</button>}
    {view.phase !== 'login' && <div className="row"><button type="button" disabled={view.busy} onClick={() => { void game.logout(); }}>{t('net.logout')}</button><button type="button" disabled={view.busy} onClick={()=>{if(window.confirm(t('account.logoutAllConfirm')))void game.logout('global');}}>{t('account.logoutAll')}</button></div>}
    <p className="muted">{t('net.pilot')}</p>
  </section>;
}

function DragonRow({ dragon, origin, disabled, game, elapsedMs }: { dragon: OnlineDragon; origin: OriginState; disabled: boolean; game: OnlineGame; elapsedMs: number }) {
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
    <p>{t('net.lineage', { n: n(dragon.lineageGeneration) })} · {Object.values(dragon.genotype).map(p => p.join('')).join(' / ')}</p>
    {LAND_BREED_SPECIES.some(s => s === dragon.speciesId) && dragon.habitatId !== null && <div className="row">
      <button type="button" disabled={disabled || feedWait > 0} onClick={() => { void game.care(dragon.id, 'feed'); }}>{feedWait > 0 ? t('net.feedWait', { n: feedWait }) : t(dragon.speciesId === 'magma' ? 'net.feedAether' : 'net.feed')}</button>
      <button type="button" disabled={disabled || petWait > 0} onClick={() => { void game.care(dragon.id, 'pet'); }}>{petWait > 0 ? t('net.petWait', { n: petWait }) : t('net.pet')}</button>
    </div>}
    <p>{t('net.location')}: {dragon.habitatId ? t('net.' + dragon.habitatId) : t('net.storage')} · {t(dragon.producing ? 'net.producing' : 'net.notProducing')}</p>
    {LAND_BREED_SPECIES.some(s => s === dragon.speciesId) && <div className="row">
      {dragon.speciesId !== 'magma' && dragon.habitatId !== 'origin_meadow' && <button type="button" disabled={disabled || (dragon.habitatId === null && origin.occupied >= origin.capacity)} onClick={() => { void game.place(dragon.id, 'origin_meadow', dragon.producing); }}>{t('net.moveMeadow')}</button>}
      {dragon.speciesId !== 'sprout' && origin.warmUnlocked && dragon.habitatId !== 'origin_warm_rocks' && <button type="button" disabled={disabled || (dragon.habitatId === null && origin.occupied >= origin.capacity)} onClick={() => { void game.place(dragon.id, 'origin_warm_rocks', dragon.producing); }}>{t('net.moveWarm')}</button>}
      {dragon.speciesId === 'sprout' && origin.pondUnlocked && dragon.habitatId !== 'origin_pondbank' && <button type="button" disabled={disabled || (dragon.habitatId === null && origin.occupied >= origin.capacity)} onClick={() => { void game.place(dragon.id, 'origin_pondbank', dragon.producing); }}>{t('net.movePond')}</button>}
      {dragon.habitatId !== null && <>
        <button type="button" disabled={disabled} onClick={() => { void game.place(dragon.id, null, false); }}>{t('net.toStorage')}</button>
        <button type="button" disabled={disabled || (!dragon.producing && origin.producing >= origin.budget)} onClick={() => { void game.place(dragon.id, dragon.habitatId, !dragon.producing); }}>{t(dragon.producing ? 'net.stopProduction' : 'net.startProduction')}</button>
      </>}
    </div>}
    <form onSubmit={rename}>
      <label>{t('net.nickname')} <input value={name} disabled={disabled} maxLength={48} onChange={e => setName(e.target.value)} /></label>
      <button type="submit" disabled={disabled || name.trim() === (dragon.nickname ?? '') || [...name.normalize('NFC').trim()].length > 24}>{t('net.rename')}</button>
    </form>
  </article>;
}

function OriginPanel({ origin, game, disabled }: { origin: OriginState; game: OnlineGame; disabled: boolean }) {
  const { t, n } = useTranslation();
  return <section aria-label={t('net.origin')}>
    <h3>{t('net.origin')}</h3>
    <p>{t('net.capacity', { n: n(origin.occupied), max: n(origin.capacity) })} · {t('net.budget', { n: n(origin.producing), max: n(origin.budget) })}</p>
    <p>{t('net.origin_meadow')} — {t('net.unlocked')}</p>
    <div>
      <p>{t('net.origin_warm_rocks')} — {t(origin.warmUnlocked ? 'net.unlocked' : 'net.locked')}</p>
      {!origin.emberProfile && <>
        <p>{t('net.emberProfile')}</p>
        <button disabled={disabled} onClick={() => { void game.originAction('profile', 'origin_warm_rocks'); }}>{t('net.readProfile')}</button>
      </>}
      {!origin.thermalDiscovered && <button disabled={disabled || !origin.emberProfile} onClick={() => { void game.originAction('survey', 'origin_warm_rocks'); }}>{t('net.survey')}</button>}
      {!origin.warmUnlocked && <button disabled={disabled || !origin.thermalDiscovered} onClick={() => { void game.originAction('unlock', 'origin_warm_rocks'); }}>{t('net.unlock')}</button>}
    </div>
    <div>
      <p>{t('net.origin_pondbank')} — {t(origin.pondUnlocked ? 'net.unlocked' : 'net.locked')}</p>
      {!origin.aquaticDiscovered && <button disabled={disabled} onClick={() => { void game.originAction('survey', 'origin_pondbank'); }}>{t('net.survey')}</button>}
      {!origin.pondUnlocked && <button disabled={disabled || !origin.aquaticDiscovered} onClick={() => { void game.originAction('unlock', 'origin_pondbank'); }}>{t('net.unlock')}</button>}
    </div>
  </section>;
}

function EggPanel({ wallet, game, elapsedMs, disabled }: { wallet: Wallet; game: OnlineGame; elapsedMs: number; disabled: boolean }) {
  const { t, n } = useTranslation();
  const egg = wallet.starterEgg;
  const wait = egg.status === 'incubating' ? Math.max(0, Math.ceil((egg.waitMs - elapsedMs) / 1000)) : 0;
  const full = wallet.origin.occupied >= wallet.origin.capacity;
  return <section aria-label={t('net.incubator')}>
    <h3>{t('net.incubator')}</h3>
    <p>{t('net.starterEgg')}</p>
    {egg.status === 'available' && <>
      <p>{t('net.eggTerms')}</p>
      <button type="button" disabled={disabled || wallet.gold < 100 * MICRO_PER_G} onClick={() => { if (window.confirm(t('net.eggTerms'))) void game.buyEgg(); }}>{t('net.buyEgg')}</button>
    </>}
    {egg.status === 'incubating' && <>
      <p role="status">{wait > 0 ? t('net.eggWait', { n: n(wait) }) : t('net.eggReady')}</p>
      <progress value={Math.max(0, 300 - wait)} max={300} aria-label={t('net.incubator')} />
      {wait === 0 && <div className="row">
        <button type="button" disabled={disabled || full} onClick={() => { void game.claimEgg('origin_meadow'); }}>{t('net.hatchMeadow')}</button>
        {wallet.origin.pondUnlocked && <button type="button" disabled={disabled || full} onClick={() => { void game.claimEgg('origin_pondbank'); }}>{t('net.hatchPond')}</button>}
        <button type="button" disabled={disabled} onClick={() => { void game.claimEgg(null); }}>{t('net.hatchStorage')}</button>
      </div>}
    </>}
    {egg.status === 'hatched' && <p>{t('net.eggHatched')}</p>}
  </section>;
}

function BreedPanel({ wallet, game, elapsedMs, disabled }: { wallet: Wallet; game: OnlineGame; elapsedMs: number; disabled: boolean }) {
  const { t, n } = useTranslation();
  const [aId, setA] = useState('');
  const [bId, setB] = useState('');
  const adults = wallet.dragons.filter(d => LAND_BREED_SPECIES.some(s => s === d.speciesId) && d.xpSec >= d.growthSec && d.breedWaitMs <= elapsedMs);
  const a = adults.find(d => d.id === aId);
  const b = adults.find(d => d.id === bId);
  const related = !!(a && b && ([...a.parentIds,...a.grandparentIds].includes(b.id) || [...b.parentIds,...b.grandparentIds].includes(a.id) || a.parentIds.some(id => b.parentIds.includes(id)) || a.grandparentIds.some(id => b.grandparentIds.includes(id))));
  const valid = a && b && a.id !== b.id && !related;
  const fee = valid ? breedFeeG(getSpecies(a.speciesId), getSpecies(b.speciesId)) : 0;
  const odds = valid ? [...speciesDistribution(getSpecies(a.speciesId), getSpecies(b.speciesId))] : [];
  const egg = wallet.breedEgg;
  const wait = egg ? Math.max(0, Math.ceil((egg.waitMs - elapsedMs) / 1000)) : 0;
  const full = wallet.origin.occupied >= wallet.origin.capacity;
  const options = adults.map(d => <option key={d.id} value={d.id}>{d.nickname ?? t('species.' + d.speciesId)} ({d.id.slice(0, 8)})</option>);
  return <section aria-label={t('net.breed')}>
    <h3>{t('net.breed')}</h3>
    {egg ? <>
      <p>{t('species.' + egg.speciesId)} · {wait > 0 ? t('net.eggWait', { n: n(wait) }) : t('net.eggReady')}</p>
      {wait === 0 && <>
        {egg.speciesId !== 'magma' && <button type="button" disabled={disabled || full} onClick={() => { void game.claimBreed('origin_meadow'); }}>{t('net.hatchMeadow')}</button>}
        {egg.speciesId !== 'sprout' && wallet.origin.warmUnlocked && <button type="button" disabled={disabled || full} onClick={() => { void game.claimBreed('origin_warm_rocks'); }}>{t('net.hatchWarm')}</button>}
        {egg.speciesId === 'sprout' && wallet.origin.pondUnlocked && <button type="button" disabled={disabled || full} onClick={() => { void game.claimBreed('origin_pondbank'); }}>{t('net.hatchPond')}</button>}
        <button type="button" disabled={disabled} onClick={() => { void game.claimBreed(null); }}>{t('net.hatchStorage')}</button>
      </>}
    </> : <>
      <p>{t('net.breedRules')}</p>
      <label>{t('net.parentA')} <select value={aId} disabled={disabled} onChange={ev => setA(ev.target.value)}><option value="">{t('net.choose')}</option>{options}</select></label>
      <label>{t('net.parentB')} <select value={bId} disabled={disabled} onChange={ev => setB(ev.target.value)}><option value="">{t('net.choose')}</option>{options}</select></label>
      {related && <p role="alert">{t('net.related')}</p>}
      {valid && <>
        <p>{t('net.breedFee', { n: n(fee) })}</p>
        <ul>{odds.map(([species, p]) => <li key={species}>{t('species.' + species)}: {n(Math.round(p * 10000) / 100)}%</li>)}</ul>
      </>}
      <button type="button" disabled={disabled || !valid || wallet.gold < fee * MICRO_PER_G} onClick={() => { if (window.confirm(t('net.breedFee', { n: n(fee) }))) void game.startBreed(aId,bId); }}>{t('net.startBreed')}</button>
    </>}
  </section>;
}
