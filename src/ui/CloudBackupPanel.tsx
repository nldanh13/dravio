import { useEffect, useRef, useState } from 'react';
import type { ChangeEvent } from 'react';
import { useTranslation } from '../i18n';
import { MAX_SAVE_BYTES, parseSaveText, previewOf } from '../persistence/saveFile';
import type { ImportPreview } from '../persistence/saveFile';
import type { OnlineClient, CloudBackup } from '../platform/onlineClient';
import { cloudOutbox, resumePending } from '../persistence/cloudOutbox';
import type { PendingCloudBackup, ResumeResult } from '../persistence/cloudOutbox';

type Checked = { text: string; preview: ImportPreview };
type Remote = Exclude<CloudBackup, { status: 'session_conflict' }>;
async function check(text: string): Promise<Checked | null> {
  const result = await parseSaveText(text);
  return result.ok ? { text, preview: previewOf(result.save) } : null;
}

function resultKey(result: ResumeResult): string {
  switch (result) {
    case 'saved': return 'cloud.saved';
    case 'review': return 'cloud.review';
    case 'conflict': return 'cloud.conflictPending';
    case 'session_conflict': return 'cloud.sessionConflict';
    case 'invalid': return 'cloud.invalidFile';
  }
}

export function CloudBackupPanel({ client, token, generation, disabled, scope }: {
  client: OnlineClient; token: string; generation: number; disabled: boolean; scope: string;
}) {
  const { t, n } = useTranslation();
  const [remote, setRemote] = useState<Remote | null>(null);
  const [remoteSave, setRemoteSave] = useState<Checked | null>(null);
  const [selected, setSelected] = useState<Checked | null>(null);
  const [confirm, setConfirm] = useState(false);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const lock = useRef(false);
  const [pending, setPending] = useState<PendingCloudBackup | null>(null);
  const [loaded, setLoaded] = useState(false);
  const blocked = disabled || busy || !loaded;

  // Recovery is scoped to the authenticated project/account; never rebase onto
  // a newer generation/revision. No timer loop and no credential persistence.
  useEffect(() => {
    let cancelled = false;
    async function recover() {
      if (cancelled || lock.current || document.hidden) return;
      lock.current = true;
      setBusy(true);
      try {
        const current = await cloudOutbox.get(scope);
        if (cancelled) return;
        setPending(current); setLoaded(true);
        if (!current) return;
        const result = await resumePending(client, token, generation, current);
        if (result === 'saved') await cloudOutbox.remove(scope, current.requestId);
        const remaining = await cloudOutbox.get(scope);
        if (!cancelled) {
          setPending(remaining);
          setRemote(null); setRemoteSave(null); setConfirm(false);
          setNotice(resultKey(result));
        }
      } catch {
        if (!cancelled) setNotice('cloud.recoveryError');
      } finally {
        lock.current = false;
        if (!cancelled) setBusy(false);
      }
    }
    void Promise.resolve().then(recover);
    window.addEventListener('online', recover);
    document.addEventListener('visibilitychange', recover);
    return () => {
      cancelled = true;
      window.removeEventListener('online', recover);
      document.removeEventListener('visibilitychange', recover);
    };
  }, [client, token, generation, scope]);

  async function run(task: () => Promise<void>) {
    if (blocked || lock.current) return;
    lock.current = true;
    setBusy(true); setNotice(null); setConfirm(false);
    try { await task(); }
    catch {
      // Unknown outcome: require a fresh read before another upload.
      setRemote(null); setRemoteSave(null); setNotice('cloud.error');
      try { setPending(await cloudOutbox.get(scope)); } catch { setLoaded(false); }
    } finally { lock.current = false; setBusy(false); }
  }
  async function read() {
    await run(async () => {
      const next = await client.cloudRead(token, generation);
      setRemote(null); setRemoteSave(null);
      if (next.status === 'session_conflict') { setNotice('cloud.sessionConflict'); return; }
      if (next.status === 'ready') {
        const checked = await check(next.payload);
        if (!checked) { setNotice('cloud.invalidRemote'); return; }
        setRemoteSave(checked);
      }
      setRemote(next);
    });
  }
  async function select(event: ChangeEvent<HTMLInputElement>) {
    const file = event.currentTarget.files?.[0];
    event.currentTarget.value = '';
    if (!file || pending) return;
    await run(async () => {
      setSelected(null);
      if (file.size > MAX_SAVE_BYTES) { setNotice('cloud.invalidFile'); return; }
      const checked = await check(await file.text());
      if (!checked) { setNotice('cloud.invalidFile'); return; }
      setSelected(checked);
    });
  }
  async function upload() {
    if (!confirm || !selected || !remote || pending) return;
    await run(async () => {
      const entry: PendingCloudBackup = { revision: remote.revision, generation, requestId: crypto.randomUUID(), payload: selected.text };
      // Write to durable local storage before the first request.
      await cloudOutbox.enqueue(scope, entry);
      setPending(entry); setSelected(null); setRemote(null); setRemoteSave(null);
      const result = await resumePending(client, token, generation, entry);
      if (result === 'saved') await cloudOutbox.remove(scope, entry.requestId);
      setPending(await cloudOutbox.get(scope)); setNotice(resultKey(result));
    });
  }
  async function retry() {
    if (!pending) return;
    await run(async () => {
      const entry = await cloudOutbox.get(scope);
      if (!entry || entry.requestId !== pending.requestId) { setPending(entry); return; }
      const result = await resumePending(client, token, generation, entry);
      if (result === 'saved') await cloudOutbox.remove(scope, entry.requestId);
      setPending(await cloudOutbox.get(scope)); setNotice(resultKey(result));
      setRemote(null); setRemoteSave(null);
    });
  }
  async function discard() {
    if (!pending || !window.confirm(t('cloud.discardConfirm'))) return;
    await run(async () => {
      await cloudOutbox.remove(scope, pending.requestId);
      setPending(await cloudOutbox.get(scope)); setRemote(null); setRemoteSave(null);
    });
  }
  function downloadText(text: string, filename: string) {
    if (blocked) return;
    const url = URL.createObjectURL(new Blob([text], { type: 'application/json' }));
    const a = document.createElement('a');
    a.href = url; a.download = filename;
    a.click(); window.setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
  const preview = (p: ImportPreview) => t('cloud.preview', { dragons: n(p.dragonCount), id: p.saveId });
  return <section aria-labelledby="cloud-backup-heading">
    <h3 id="cloud-backup-heading">{t('cloud.title')}</h3>
    <p className="muted">{t('cloud.note')}</p>
    {!loaded && <p>{t('cloud.storageRequired')}</p>}
    {pending && <div>
      <p role="status">{t('cloud.pending')}</p>
      {pending.generation !== generation && <p>{t('cloud.review')}</p>}
      <button type="button" disabled={blocked || pending.generation !== generation} onClick={() => { void retry(); }}>{t('cloud.retry')}</button>
      <button type="button" disabled={blocked} onClick={() => downloadText(pending.payload, 'dravio-pending-backup.json')}>{t('cloud.downloadPending')}</button>
      <button type="button" disabled={blocked} onClick={() => { void discard(); }}>{t('cloud.discard')}</button>
    </div>}
    <button type="button" disabled={blocked} onClick={() => { void read(); }}>{t('cloud.read')}</button>
    {remote && <p>{remote.status === 'empty' ? t('cloud.empty') : t('cloud.revision', { n: remote.revision })}</p>}
    {remoteSave && <>
      <p>{preview(remoteSave.preview)}</p>
      <button type="button" disabled={blocked} onClick={() => downloadText(remoteSave.text, 'dravio-cloud-backup.json')}>{t('cloud.download')}</button>
    </>}
    <label>{t('cloud.file')} <input type="file" accept=".json,application/json" disabled={blocked || !!pending} onChange={(event) => { void select(event); }} /></label>
    {selected && <p>{preview(selected.preview)}</p>}
    {selected && remote && !pending && !confirm && <button type="button" disabled={blocked} onClick={() => setConfirm(true)}>{t('cloud.prepare')}</button>}
    {confirm && selected && remote && !pending && <>
      <p role="alert">{t('cloud.confirmText')}</p>
      <button type="button" disabled={blocked} onClick={() => { void upload(); }}>{t('cloud.confirm')}</button>
      <button type="button" disabled={blocked} onClick={() => setConfirm(false)}>{t('online.cancel')}</button>
    </>}
    {notice && <p role="status">{t(notice)}</p>}
  </section>;
}
