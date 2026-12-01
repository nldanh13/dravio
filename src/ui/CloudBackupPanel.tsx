import { useRef, useState } from 'react';
import type { ChangeEvent } from 'react';
import { useTranslation } from '../i18n';
import { MAX_SAVE_BYTES, parseSaveText, previewOf } from '../persistence/saveFile';
import type { ImportPreview } from '../persistence/saveFile';
import type { OnlineClient, CloudBackup } from '../platform/onlineClient';

type Checked = { text: string; preview: ImportPreview };
type Remote = Exclude<CloudBackup, { status: 'session_conflict' }>;
async function check(text: string): Promise<Checked | null> {
  const result = await parseSaveText(text);
  return result.ok ? { text, preview: previewOf(result.save) } : null;
}

export function CloudBackupPanel({ client, token, generation, disabled }: {
  client: OnlineClient; token: string; generation: number; disabled: boolean;
}) {
  const { t, n } = useTranslation();
  const [remote, setRemote] = useState<Remote | null>(null);
  const [remoteSave, setRemoteSave] = useState<Checked | null>(null);
  const [selected, setSelected] = useState<Checked | null>(null);
  const [confirm, setConfirm] = useState(false);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const lock = useRef(false);
  const blocked = disabled || busy;

  async function run(task: () => Promise<void>) {
    if (disabled || lock.current) return;
    lock.current = true;
    setBusy(true); setNotice(null); setConfirm(false);
    try { await task(); }
    catch {
      // Unknown outcome: require a fresh read before another upload.
      setRemote(null); setRemoteSave(null); setNotice('cloud.error');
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
    if (!file) return;
    await run(async () => {
      setSelected(null);
      if (file.size > MAX_SAVE_BYTES) { setNotice('cloud.invalidFile'); return; }
      const checked = await check(await file.text());
      if (!checked) { setNotice('cloud.invalidFile'); return; }
      setSelected(checked);
    });
  }
  async function upload() {
    if (!confirm || !selected || !remote) return;
    await run(async () => {
      const expected = remote.revision;
      const result = await client.cloudWrite(token, generation, expected, crypto.randomUUID(), selected.text);
      setRemote(null); setRemoteSave(null);
      if (result.status === 'saved') {
        setSelected(null); setNotice('cloud.saved');
      } else if (result.status === 'conflict') setNotice('cloud.conflict');
      else if (result.status === 'session_conflict') setNotice('cloud.sessionConflict');
      else setNotice('cloud.invalidFile');
    });
  }
  function download() {
    if (blocked || !remoteSave) return;
    const url = URL.createObjectURL(new Blob([remoteSave.text], { type: 'application/json' }));
    const a = document.createElement('a');
    a.href = url; a.download = 'dravio-cloud-backup.json';
    a.click(); window.setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
  const preview = (p: ImportPreview) => t('cloud.preview', { dragons: n(p.dragonCount), id: p.saveId });
  return <section aria-labelledby="cloud-backup-heading">
    <h3 id="cloud-backup-heading">{t('cloud.title')}</h3>
    <p className="muted">{t('cloud.note')}</p>
    <button type="button" disabled={blocked} onClick={() => { void read(); }}>{t('cloud.read')}</button>
    {remote && <p>{remote.status === 'empty' ? t('cloud.empty') : t('cloud.revision', { n: remote.revision })}</p>}
    {remoteSave && <>
      <p>{preview(remoteSave.preview)}</p>
      <button type="button" disabled={blocked} onClick={download}>{t('cloud.download')}</button>
    </>}
    <label>{t('cloud.file')} <input type="file" accept=".json,application/json" disabled={blocked} onChange={(event) => { void select(event); }} /></label>
    {selected && <p>{preview(selected.preview)}</p>}
    {selected && remote && !confirm && <button type="button" disabled={blocked} onClick={() => setConfirm(true)}>{t('cloud.prepare')}</button>}
    {confirm && selected && remote && <>
      <p role="alert">{t('cloud.confirmText')}</p>
      <button type="button" disabled={blocked} onClick={() => { void upload(); }}>{t('cloud.confirm')}</button>
      <button type="button" disabled={blocked} onClick={() => setConfirm(false)}>{t('online.cancel')}</button>
    </>}
    {notice && <p role="status">{t(notice)}</p>}
  </section>;
}
