import { describe, expect, it, vi } from 'vitest';
import { OnlineClient, decodePlay, decodeWallet, onlineConfig } from '../../src/platform/onlineClient';

const cfg = { url: 'https://example.supabase.co', key: 'sb_publishable_test' };
describe('O03B staging online client', () => {
  it('accepts only publishable key and HTTPS Supabase project URL', () => {
    expect(onlineConfig(cfg.url + '/', cfg.key)).toEqual(cfg);
    expect(onlineConfig(cfg.url, 'sb_secret_test')).toBeNull();
    expect(onlineConfig('http://example.supabase.co', cfg.key)).toBeNull();
    expect(onlineConfig(cfg.url + '/unexpected', cfg.key)).toBeNull();
  });
  it('rejects malformed session and wallet responses', () => {
    expect(decodePlay({ status: 'active', generation: 2 })).toEqual({ status: 'active', generation: 2 });
    expect(() => decodePlay({ status: 'active', generation: -1 })).toThrow();
    expect(() => decodePlay({ status: 'active', generation: '2' })).toThrow();
    expect(() => decodePlay({ status: 'bogus', generation: 1 })).toThrow();
    expect(decodeWallet({ status: 'not_enrolled' })).toBeNull();
    expect(() => decodeWallet({ status: 'ready', gold_micro: -1, revision: 1 })).toThrow();
    expect(decodeWallet({ status: 'ready', gold_micro: 100, revision: 2 })).toEqual({ goldMicro: 100, revision: 2 });
  });
  it('uses bearer token and explicit expected generation; no hidden retry', async () => {
    const send = vi.fn<typeof fetch>().mockResolvedValue(new Response(JSON.stringify({ status: 'conflict', generation: 7 })));
    const api = new OnlineClient(cfg, send);
    expect(await api.claim('user-token', 6)).toEqual({ status: 'conflict', generation: 7 });
    expect(send).toHaveBeenCalledTimes(1);
    expect(send).toHaveBeenCalledWith(cfg.url + '/rest/v1/rpc/dravio_play_claim', expect.objectContaining({
      headers: expect.objectContaining({ apikey: cfg.key, Authorization: 'Bearer user-token' }),
      body: JSON.stringify({ p_expected: 6 }), redirect: 'error',
    }));
  });
  it('fails closed on unauthorized, malformed and network responses', async () => {
    const send = vi.fn<typeof fetch>().mockResolvedValueOnce(new Response('', { status: 401 })).mockResolvedValueOnce(new Response('not json')).mockRejectedValueOnce(new Error('offline'));
    const api = new OnlineClient(cfg, send);
    await expect(api.status('token')).rejects.toMatchObject({ code: 'auth' });
    await expect(api.status('token')).rejects.toMatchObject({ code: 'protocol' });
    await expect(api.status('token')).rejects.toMatchObject({ code: 'network' });
  });
});
