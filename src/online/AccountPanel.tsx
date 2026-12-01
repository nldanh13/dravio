import { useMemo, useState, useSyncExternalStore } from 'react';
import type { FormEvent } from 'react';
import { useTranslation } from '../i18n';
import { AccountFlow, validNewPassword } from './accountFlow';
import type { AccountApi, EmailPurpose } from './onlineApi';

export function AccountPanel({ api, now, close }: { api: AccountApi; now: number; close: () => void }) {
  const {t,n} = useTranslation();
  const flow = useMemo(() => new AccountFlow(api),[api]);
  const view = useSyncExternalStore(flow.subscribe,flow.snapshot);
  const [purpose,setPurpose] = useState<EmailPurpose>('signup');
  const wait = Math.max(0,Math.ceil((view.retryAt-now)/1000));
  const disabled = view.busy || wait > 0;
  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const data = new FormData(e.currentTarget);
    const password = String(data.get('password') ?? '');
    const confirm = String(data.get('confirm') ?? '');
    if ((view.step === 'password' || (view.step === 'request' && purpose === 'signup')) && (password !== confirm || !validNewPassword(password))) {
      window.alert(t('account.passwordRule')); return;
    }
    e.currentTarget.reset();
    if (view.step === 'request') void flow.request(String(data.get('email') ?? ''),purpose,password);
    else if (view.step === 'code') void flow.verify(String(data.get('code') ?? ''));
    else if (view.step === 'password') void flow.reset(password);
  }
  const passwords = <><label>{t('account.newPassword')} <input name="password" type="password" autoComplete="new-password" required minLength={12} disabled={disabled}/></label><label>{t('account.confirmPassword')} <input name="confirm" type="password" autoComplete="new-password" required minLength={12} disabled={disabled}/></label><p>{t('account.passwordRule')}</p></>;
  return <section aria-label={t('account.title')} className="sanctuary-drawer">
    <h3>{t('account.title')}</h3>
    {wait > 0 && <p role="status">{t('net.rateLimit',{n:n(wait)})}</p>}
    {view.error && <p role="alert">{t(view.step === 'revoke' ? 'account.revokeFailed' : 'account.failed')}</p>}
    {view.step === 'request' && <div className="row">
      <button type="button" aria-pressed={purpose==='signup'} disabled={disabled} onClick={()=>setPurpose('signup')}>{t('account.signup')}</button>
      <button type="button" aria-pressed={purpose==='recovery'} disabled={disabled} onClick={()=>setPurpose('recovery')}>{t('account.recover')}</button>
    </div>}
    {(view.step === 'request' || view.step === 'code' || view.step === 'password') && <form key={view.step+purpose} onSubmit={submit}>
      {view.step === 'request' && <><label>{t('net.email')} <input name="email" type="email" autoComplete="email" required disabled={disabled}/></label>{purpose==='signup' && passwords}</>}
      {view.step === 'code' && <><p>{t('account.emailHint')}</p><label>{t('account.code')} <input name="code" inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength={6} required disabled={disabled}/></label></>}
      {view.step === 'password' && passwords}
      <button type="submit" disabled={disabled}>{t(view.step==='request'?'account.send':view.step==='code'?'account.verify':'account.reset')}</button>
    </form>}
    {view.step === 'code' && <button type="button" disabled={disabled} onClick={()=>flow.backToRequest()}>{t('account.restart')}</button>}
    {view.step === 'revoke' && <><p>{t('account.revoking')}</p><button type="button" disabled={disabled} onClick={()=>void flow.retryRevoke()}>{t('account.retryRevoke')}</button></>}
    {view.step === 'done' && <p role="status">{t('account.done')}</p>}
    {(view.step==='request'||view.step==='code'||view.step==='done') && <button type="button" disabled={view.busy} onClick={close}>{t('account.back')}</button>}
    {(view.step==='password'||view.step==='revoke') && <button type="button" disabled={view.busy} onClick={()=>{if(window.confirm(t('account.abandonConfirm')))close();}}>{t('account.abandon')}</button>}
  </section>;
}
