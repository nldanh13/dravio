import { lazy, Suspense, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { getSpecies } from '../data/dragons';
import { growthStage } from '../engine/economy/rates';
import { systemClock } from '../engine/core/clock';
import { useTranslation } from '../i18n';
import { browserImageLoader, createImageCache } from '../rendering/assetAdapter';
import { ORIGIN_HABITAT_IDS, type OriginHabitatId } from '../assets/habitats/origin/manifest';
import { getCommonDragonSprite } from '../assets/dragons/manifest';
import { HABITAT_UNLOCK_RULES } from '../data/habitatUnlocks';
import { FOCUS_ZOOM, ZOOM_MIN, ZOOM_MAX, type CameraMode } from '../rendering/camera';
import { timeOfDayFor } from '../ui/sceneInput';
import type { GameSettings } from '../types/state';
import { CanvasRenderer, type RenderView } from '../rendering/canvasRenderer';
import { LivingWorld, type RenderWorldSnapshot } from '../rendering/livingWorld';
import type { CareAction, OnlineDragon, Wallet } from './onlineApi';
import { LAND_BREED_SPECIES } from './onlineApi';
import type { OnlineGame } from './onlineGame';
import { projectOnlineWorld, unlockedOrigin } from './worldProjection';

// The WebGL viewer is a separate lazy-loaded, read-only species reference.
const LazyDragonInspection = lazy(() => import('../ui/DragonInspection').then(m => ({default:m.DragonInspection})));

function SpeciesInspection() {
  const {t} = useTranslation();
  const [open,setOpen] = useState(false);
  return <div className="online-inspection">
    <button type="button" aria-expanded={open} onClick={() => setOpen(v => !v)}>{t(open ? 'inspect3d.close' : 'inspect3d.open')}</button>
    {open && <Suspense fallback={<p role="status">{t('inspect3d.loading')}</p>}><LazyDragonInspection /></Suspense>}
  </div>;
}

export function OnlineWorld({ wallet, game, disabled, elapsedMs }: { wallet: Wallet; game: OnlineGame; disabled: boolean; elapsedMs: number }) {
  const { t, n } = useTranslation();
  const canvas = useRef<HTMLCanvasElement | null>(null);
  const worldRef = useRef<LivingWorld | null>(null);
  const rendererRef = useRef<CanvasRenderer | null>(null);
  const viewRef = useRef<RenderView | null>(null);
  const projectionRef = useRef<RenderWorldSnapshot | null>(null);
  const [selected, setSelected] = useState<string | null>(null);
  const [habitat, setHabitat] = useState<OriginHabitatId>('origin_meadow');
  const [cam, setCam] = useState<{mode:CameraMode;zoom:number}>({mode:'overview',zoom:1});
  const [timeMode,setTimeMode] = useState<GameSettings['timeMode']>('auto');
  const [hour,setHour] = useState(() => new Date().getHours());
  const [fps, setFps] = useState<30 | 60>(60);
  const [reduced, setReduced] = useState(false);
  const [unsupported,setUnsupported] = useState(false);
  const [assetFailures,setAssetFailures] = useState(0);
  const timeOfDay = timeOfDayFor(timeMode,hour);
  const projection = useMemo(() => projectOnlineWorld(wallet), [wallet]);
  const placed = wallet.dragons.filter(d => projection.dragons.some(p => p.uid === d.id));
  const dragon = placed.find(d => d.id === selected);
  const selectedHere = !!dragon && dragon.habitatId === habitat;
  const unlocked = unlockedOrigin(wallet.origin);
  useEffect(() => { const timer = window.setInterval(() => setHour(new Date().getHours()),60000); return () => window.clearInterval(timer); }, []);
  useLayoutEffect(() => {
    viewRef.current = { unlockedHabitats: unlockedOrigin(wallet.origin), fpsLimit: fps, reducedMotionSetting: reduced, selectedUid: selectedHere ? (dragon?.id ?? null) : null,
      habitatId: habitat, timeOfDay, lockedLabel: t('world.locked'), lockedHint: h => { const rule = HABITAT_UNLOCK_RULES[h as OriginHabitatId]; return rule?.requires ? t('zone.requires.' + rule.requires) : null; } };
    projectionRef.current = projection;
    worldRef.current?.sync(projection);
  }, [wallet.origin, fps, reduced, dragon?.id, t, projection, habitat, timeOfDay, selectedHere]);

  useEffect(() => {
    const c = canvas.current;
    if (!c) return;
    const world = new LivingWorld({ seed: 'online-origin', isNight: () => viewRef.current?.timeOfDay === 'night',
      consume: () => 'rejected' });
    const images = createImageCache(browserImageLoader, {idleMs:30000});
    let alive = true;
    if (!c.getContext('2d')) {
      queueMicrotask(() => { if (alive) setUnsupported(true); });
      return () => { alive = false; images.dispose(); };
    }
    worldRef.current = world;
    if (projectionRef.current) world.sync(projectionRef.current);
    const renderer = new CanvasRenderer({ canvas: c, world, images, clock: systemClock,
      getView: () => viewRef.current!, onSelect: setSelected, onCamera: setCam,
      onGroundTap: () => { /* No local food commands. Server supports direct selected-dragon care. */ } });
    rendererRef.current = renderer;
    renderer.start();
    const timer = window.setInterval(() => { if (alive) setAssetFailures(images.stats().failed); },2000);
    return () => { alive = false; window.clearInterval(timer); renderer.dispose(); images.dispose(); worldRef.current = null; rendererRef.current = null; };
  }, []);

  function care(id: string, action: CareAction) {
    const world = worldRef.current;
    void game.care(id, action).then(ok => {
      if (!ok || !world || worldRef.current !== world) return;
      if (action === 'pet') world.petReact(id);
      else world.feedReact(id);
    });
  }

  const feedWait = dragon ? Math.max(0, Math.ceil((dragon.feedWaitMs - elapsedMs) / 1000)) : 0;
  const petWait = dragon ? Math.max(0, Math.ceil((dragon.petWaitMs - elapsedMs) / 1000)) : 0;
  const canCare = !disabled && dragon && LAND_BREED_SPECIES.some(s => s === dragon.speciesId);
  const missing = placed.some(d => !['emberling','droplet','sprout','zephyr'].includes(d.speciesId));
  const stage = dragon ? growthStage(dragon.xpSec,getSpecies(dragon.speciesId)) : 'baby';
  const portrait = dragon && getCommonDragonSprite(dragon.speciesId, stage, projection.dragons.find(p => p.uid === dragon.id)?.mutation ?? 'normal');
  const idx = ORIGIN_HABITAT_IDS.indexOf(habitat);
  function navigate(i:number) { const h = ORIGIN_HABITAT_IDS[i]; if (h) setHabitat(h); }
  function selectDragon(d: OnlineDragon) { const next = selected === d.id ? null : d.id; setSelected(next); if(next && d.habitatId) setHabitat(d.habitatId); }
  return <section aria-label={t('world.heading')} className="online-world sanctuary-world">
    <h2>{t('world.heading')}</h2>
    <p className="muted sanctuary-hint">{t('net.worldHint')}</p>
    <nav className="habitat-nav" aria-label={t('world.nav')}>
      <button type="button" disabled={idx <= 0} onClick={() => navigate(idx-1)} aria-label={t('world.prev')}>‹</button>
      {ORIGIN_HABITAT_IDS.map(h => <button key={h} type="button" aria-pressed={habitat === h} onClick={() => setHabitat(h)}>{t('habitat.' + h)} {unlocked.includes(h) ? t('world.dragonCount',{n:placed.filter(d=>d.habitatId===h).length}) : t('world.lockedTag')}</button>)}
      <button type="button" disabled={idx >= ORIGIN_HABITAT_IDS.length-1} onClick={() => navigate(idx+1)} aria-label={t('world.next')}>›</button>
    </nav>
    <div className="row compact camera-controls" role="group" aria-label={t('world.camera')}>
      <button type="button" disabled={unsupported} aria-pressed={cam.mode==='overview'} onClick={() => rendererRef.current?.overview()}>{t('world.overview')}</button>
      <button type="button" disabled={!selectedHere || !dragon || unsupported} aria-pressed={cam.mode==='focus'} onClick={() => { if(dragon) rendererRef.current?.focus(dragon.id); }}>{t('world.focus',{x:FOCUS_ZOOM})}</button>
      <button type="button" disabled={cam.zoom<=ZOOM_MIN || unsupported} onClick={() => rendererRef.current?.zoomAt(null,cam.zoom-.5)} aria-label={t('world.zoomOut')}>−</button>
      <span>{t('world.zoomLevel',{x:cam.zoom.toFixed(1)})}</span>
      <button type="button" disabled={cam.zoom>=ZOOM_MAX || unsupported} onClick={() => rendererRef.current?.zoomAt(null,cam.zoom+.5)} aria-label={t('world.zoomIn')}>+</button>
    </div>
    <div className="world-frame online-world-frame">
      <canvas ref={canvas} className="world-canvas" role="img" aria-label={t('net.onlineCanvas',{habitat:t('habitat.'+habitat)})} data-habitat={habitat} data-testid="online-world-canvas" />
      {disabled && <div className="online-world-overlay" role="status">{t('net.worldReadOnly')}</div>}
    </div>
    <div className="row compact world-controls">
      <label>{t('world.timeMode')} <select value={timeMode} onChange={ev=>setTimeMode(ev.target.value as GameSettings['timeMode'])}>{(['auto','day','sunset','night'] as const).map(m=><option key={m} value={m}>{t('timeMode.'+m)}</option>)}</select></label>
      <label>{t('net.frameRate')} <select value={fps} onChange={ev => setFps(ev.target.value === '30' ? 30 : 60)}><option value="30">30 FPS</option><option value="60">60 FPS</option></select></label>
      <label className="inline"><input type="checkbox" checked={reduced} onChange={ev => setReduced(ev.target.checked)} />{t('net.reducedMotion')}</label>
    </div>
    <div className="online-world-feedback">
      {unsupported && <p role="alert">{t('net.canvasUnavailable')}</p>}
      {assetFailures > 0 && <p role="status">{t('world.assetMissing', {n:assetFailures})}</p>}
      {missing && <p className="muted">{t('net.missingSpeciesArt')}</p>}
    </div>
    <aside className="sanctuary-dragon-panel">
      <h3>{t('world.dragons')}</h3>
      {placed.length === 0 ? <p className="muted">{t('world.noDragons')}</p> : <div className="row compact">
        {placed.map(d => <button key={d.id} type="button" aria-pressed={selected === d.id} onClick={() => selectDragon(d)}>{d.nickname ?? t('species.' + d.speciesId)}</button>)}
      </div>}
      {dragon && <div className="inspector">
        <div className="dragon-portrait">{portrait && <img src={portrait.url} width={144} height={120} alt="" />}<h3>{dragon.nickname ?? t('species.' + dragon.speciesId)}</h3><span>{t('stage.'+stage)} · {t('mutation.'+dragon.mutation)}</span></div>
        <p>{t('habitat.' + dragon.habitatId)} · {t('net.bond', { n: n(dragon.bond) })}</p>
        <div className="dragon-meters">
          <label>{t('net.bond',{n:n(dragon.bond)})}<progress value={dragon.bond} max={100} /></label>
          <label>{t('net.growth', { xp: n(dragon.xpSec), max: n(dragon.growthSec) })}<progress value={dragon.xpSec} max={dragon.growthSec} /></label>
        </div>
        <p className="muted">{getSpecies(dragon.speciesId).anatomy.dietIds.map(d => t('diet.' + d)).join(' · ')}</p>
        {dragon.speciesId === 'emberling' && <SpeciesInspection key={dragon.id} />}
        <div className="dragon-actions">
          <button className="action-feed" type="button" disabled={!canCare || feedWait > 0} onClick={() => care(dragon.id,'feed')}>{feedWait > 0 ? t('net.feedWait',{n:feedWait}) : t(dragon.speciesId === 'magma' ? 'net.feedAether' : 'net.feed')}</button>
          <button className="action-pet" type="button" disabled={!canCare || petWait > 0} onClick={() => care(dragon.id,'pet')}>{petWait > 0 ? t('net.petWait',{n:petWait}) : t('net.pet')}</button>
          <button type="button" onClick={() => setSelected(null)}>{t('net.closeInspector')}</button>
        </div>
      </div>}
    </aside>
  </section>;
}
