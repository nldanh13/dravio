import { describe, expect, it, vi } from 'vitest';
import { OnlineClient, decodeCloudBackup, decodeCloudWrite } from '../../src/platform/onlineClient';

describe('O03C cloud backup protocol', () => {
  it('requires valid revisions and payloads', () => {
    expect(decodeCloudBackup({ status: 'empty', revision: 0 })).toEqual({ status: 'empty', revision: 0 });
    expect(decodeCloudBackup({ status: 'session_conflict' })).toEqual({ status: 'session_conflict' });
    expect(decodeCloudBackup({ status: 'ready', revision: 1, payload: 'file' })).toEqual({ status: 'ready', revision: 1, payload: 'file' });
    expect(() => decodeCloudBackup({ status: 'ready', revision: 0, payload: 'file' })).toThrow();
    expect(() => decodeCloudBackup({ status: 'ready', revision: 1, payload: {} })).toThrow();
    expect(() => decodeCloudWrite({ status: 'saved', revision: -1 })).toThrow();
    expect(decodeCloudWrite({ status: 'conflict', revision: 2 })).toEqual({ status: 'conflict', revision: 2 });
  });
  it('sends generation, expected revision and one request id without retry', async () => {
    const send = vi.fn<typeof fetch>().mockResolvedValue(new Response(JSON.stringify({ status: 'session_conflict' })));
    const api = new OnlineClient({ url: 'https://example.supabase.co', key: 'sb_publishable_test' }, send);
    expect(await api.cloudWrite('token', 3, 7, 'req', 'file')).toEqual({ status: 'session_conflict' });
    expect(send).toHaveBeenCalledTimes(1);
    expect(send).toHaveBeenCalledWith('https://example.supabase.co/rest/v1/rpc/dravio_cloud_write', expect.objectContaining({
      body: JSON.stringify({ p_generation: 3, p_expected: 7, p_request: 'req', p_payload: 'file' }),
    }));
  });
});
