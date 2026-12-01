import { useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { getSpecies } from '../data/dragons';
import { systemClock } from '../engine/core/clock';
import { useTranslation } from '../i18n';
import { browserImageLoader, createAssetAdapter } from '../rendering/assetAdapter';
import { defaultRenderManifest } from '../rendering/assetContract';
import { CanvasRenderer, type RenderView } from '../rendering/canvasRenderer';
import { LivingWorld, type RenderWorldSnapshot } from '../rendering/livingWorld';
import type { CareAction, Wallet } from './onlineApi';
import { LAND_BREED_SPECIES } from './onlineApi';
import type { OnlineGame } from './onlineGame';
import { projectOnlineWorld, unlockedOrigin } from './worldProjection';

export function OnlineWorld({ wallet, game, disabled, elapsedMs }: { wallet: Wallet; game: OnlineGame; disabled: boolean; elapsedMs: number }) {
  const { t, n } = useTranslation();
  const canvas = useRef<HTMLCanvasElement | null>(null);
  const worldRef = useRef<LivingWorld | null>(null);
  const viewRef = useRef<RenderView | null>(null);
  const projectionRef = useRef<RenderWorldSnapshot | null>(null);
  const [selected, setSelected] = useState<string | null>(null);
  const [fps, setFps] = useState<30 | 60>(60);
  const [reduced, setReduced] = useState(false);
  const [assets, setAssets] = useState<{ loading: boolean; failed: number; unsupported: boolean }>({ loading: true, failed: 0, unsupported: false });
  const projection = useMemo(() => projectOnlineWorld(wallet), [wallet]);
  const placed = wallet.dragons.filter(d => projection.dragons.some(p => p.uid === d.id));
  const dragon = placed.find(d => d.id === selected);
  useLayoutEffect(() => {
    viewRef.current = { unlockedHabitats: unlockedOrigin(wallet.origin), fpsLimit: fps, reducedMotionSetting: reduced, selectedUid: dragon?.id ?? null,
      habitatLabel: h => t('habitat.' + h), lockedLabel: t('world.locked'), placeholderNote: t('world.placeholderNote') };
    projectionRef.current = projection;
    worldRef.current?.sync(projection);
  }, [wallet.origin, fps, reduced, dragon?.id, t, projection]);

  useEffect(() => {
    const c = canvas.current;
    if (!c) return;
    const world = new LivingWorld({ seed: 'online-origin', isNight: () => { const h = new Date().getHours(); return h >= 20 || h < 6; },
      // Online-only: the renderer cannot consume local food or dispatch domain mutations.
      consume: () => 'rejected' });
    const adapter = createAssetAdapter(defaultRenderManifest(), browserImageLoader);
    let alive = true;
    if (!c.getContext('2d')) {
      queueMicrotask(() => { if (alive) setAssets({ loading: false, failed: 0, unsupported: true }); });
      return () => { alive = false; adapter.dispose(); };
    }
    worldRef.current = world;
    if (projectionRef.current) world.sync(projectionRef.current);
    const renderer = new CanvasRenderer({ canvas: c, world, assets: adapter, clock: systemClock,
      getView: () => viewRef.current!, onSelect: setSelected, onGroundTap: () => { /* deliberate no-op: server has direct care, not dropped food */ } });
    void adapter.preload().then(() => {
      if (!alive) return;
      setAssets({ loading: false, failed: adapter.failed.length, unsupported: false });
      renderer.draw();
    });
    renderer.start();
    return () => { alive = false; renderer.dispose(); adapter.dispose(); worldRef.current = null; };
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
  const missing = placed.some(d => d.speciesId !== 'emberling');
  return <section aria-label={t('world.heading')} className="online-world">
    <div className="row compact online-world-heading"><h2>{t('world.heading')}</h2>
      <label>{t('net.frameRate')} <select value={fps} onChange={ev => setFps(ev.target.value === '30' ? 30 : 60)}><option value="30">30 FPS</option><option value="60">60 FPS</option></select></label>
      <label className="inline"><input type="checkbox" checked={reduced} onChange={ev => setReduced(ev.target.checked)} />{t('net.reducedMotion')}</label>
    </div>
    <p className="muted">{t('net.worldHint')}</p>
    <div className="world-frame online-world-frame">
      <canvas ref={canvas} className="world-canvas" role="img" aria-label={t('world.canvasLabel')} data-testid="online-world-canvas" />
      {disabled && <div className="online-world-overlay" role="status">{t('net.worldReadOnly')}</div>}
    </div>
    {assets.loading && <p className="muted">{t('world.loading')}</p>}
    {assets.unsupported && <p role="alert">{t('net.canvasUnavailable')}</p>}
    {assets.failed > 0 && <p className="notice">{t('world.assetMissing', { n: assets.failed })}</p>}
    {missing && <p className="muted">{t('net.missingSpeciesArt')}</p>}
    <h3>{t('world.dragons')}</h3>
    {placed.length === 0 ? <p className="muted">{t('world.noDragons')}</p> : <div className="row compact">
      {placed.map(d => <button key={d.id} type="button" aria-pressed={selected === d.id} onClick={() => setSelected(selected === d.id ? null : d.id)}>{d.nickname ?? t('species.' + d.speciesId)}</button>)}
    </div>}
    {dragon && <div className="inspector">
      <h3>{dragon.nickname ?? t('species.' + dragon.speciesId)}</h3>
      <p>{t('habitat.' + dragon.habitatId)} · {t('net.bond', { n: n(dragon.bond) })}</p>
      <p>{t('net.growth', { xp: n(dragon.xpSec), max: n(dragon.growthSec) })}</p>
      <progress value={dragon.xpSec} max={dragon.growthSec} aria-label={t('net.growth', { xp: n(dragon.xpSec), max: n(dragon.growthSec) })} />
      <p className="muted">{getSpecies(dragon.speciesId).anatomy.dietIds.map(d => t('diet.' + d)).join(' · ')}</p>
      <div className="row compact">
        <button type="button" disabled={!canCare || feedWait > 0} onClick={() => care(dragon.id,'feed')}>{feedWait > 0 ? t('net.feedWait',{n:feedWait}) : t(dragon.speciesId === 'magma' ? 'net.feedAether' : 'net.feed')}</button>
        <button type="button" disabled={!canCare || petWait > 0} onClick={() => care(dragon.id,'pet')}>{petWait > 0 ? t('net.petWait',{n:petWait}) : t('net.pet')}</button>
        <button type="button" onClick={() => setSelected(null)}>{t('net.closeInspector')}</button>
      </div>
    </div>}
  </section>;
}
