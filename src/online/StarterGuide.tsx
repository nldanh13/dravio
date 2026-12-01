import { useTranslation } from '../i18n';
import type { Wallet } from './onlineApi';
import { starterSteps } from './starterSteps';

export function StarterGuide({wallet}:{wallet:Wallet}) {
  const {t,n}=useTranslation();
  const steps=starterSteps(wallet);
  const completed=steps.filter(s=>s.done).length;
  const next=steps.find(s=>!s.done);
  if(!next)return null;
  return <section className="starter-guide" aria-label={t('guide.title')}>
    <div className="starter-guide-head"><h3>{t('guide.title')}</h3><span>{n(completed)}/{n(steps.length)}</span></div>
    <progress max={steps.length} value={completed} aria-label={t('guide.title')}/>
    <p>{t('guide.'+next.key)}</p>
    <details><summary>{t('guide.all')}</summary><ol>{steps.map(s=><li key={s.key} className={s.done?'done':undefined}>{t('guide.'+s.key)}{s.done&&' — '+t('guide.done')}</li>)}</ol></details>
  </section>;
}
