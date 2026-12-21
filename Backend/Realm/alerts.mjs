// Outbound operator alerts. Only two fixed destinations are accepted: a Slack
// incoming webhook and a Telegram bot chat. Secrets come from the host
// environment (or a secret manager that injects it), never from the repo.
// Messages carry realm, metric, numbers and a suggested command: no account
// ids, names, tokens or chat text.
import { createBreaker } from './breaker.mjs';

export function createAlerts(env = process.env, { fetchImpl = fetch, log = line => process.stderr.write(line + '\n') } = {}) {
  const targets = [];
  const slack = env.DRAVIO_ALERT_SLACK_WEBHOOK;
  if (slack) {
    const url = new URL(slack);
    if (url.protocol !== 'https:' || url.hostname !== 'hooks.slack.com') throw Error('DRAVIO_ALERT_SLACK_WEBHOOK');
    targets.push(text => fetchImpl(url.href, { method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ text }), signal: AbortSignal.timeout(5000) }));
  }
  const token = env.DRAVIO_ALERT_TELEGRAM_TOKEN, chat = env.DRAVIO_ALERT_TELEGRAM_CHAT;
  if (token || chat) {
    if (!/^\d+:[A-Za-z0-9_-]{20,}$/.test(token ?? '') || !/^-?\d+$/.test(chat ?? '')) throw Error('DRAVIO_ALERT_TELEGRAM');
    targets.push(text => fetchImpl('https://api.telegram.org/bot' + token + '/sendMessage', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ chat_id: chat, text, disable_web_page_preview: true }), signal: AbortSignal.timeout(5000) }));
  }
  // Test hook: any http(s) URL, only when explicitly named as such.
  if (env.DRAVIO_ALERT_TEST_WEBHOOK) {
    const url = new URL(env.DRAVIO_ALERT_TEST_WEBHOOK);
    if (!['127.0.0.1', 'localhost', '[::1]'].includes(url.hostname)) throw Error('DRAVIO_ALERT_TEST_WEBHOOK');
    targets.push(text => fetchImpl(url.href, { method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ text }), signal: AbortSignal.timeout(5000) }));
  }
  const breakers = targets.map((_, i) => createBreaker('alert-' + i, { threshold: 3, cooldownMs: 60_000, log }));
  return {
    configured: targets.length > 0,
    breakers: () => breakers.map(b => b.stats()),
    async send(text) {
      // Always leave a local trace, even with no destination configured.
      log(JSON.stringify({ msg: 'realm alert', text }));
      // One breaker per destination: a dead Slack does not slow Telegram.
      const results = await Promise.allSettled(targets.map((t, i) =>
        breakers[i].run(() => t(text).then(r => { if (!r.ok) throw Error(); }))));
      const failed = results.filter(r => r.status === 'rejected').length;
      if (failed) log('Realm alert delivery failed for ' + failed + ' destination(s).');
      return { delivered: results.length - failed, failed };
    },
  };
}
