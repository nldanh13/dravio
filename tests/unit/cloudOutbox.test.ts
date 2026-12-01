import { describe, expect, it, vi } from 'vitest';
import { pendingDecision, resumePending } from '../../src/persistence/cloudOutbox';
import type { PendingCloudBackup } from '../../src/persistence/cloudOutbox';
import { OnlineClient } from '../../src/platform/onlineClient';

const p: PendingCloudBackup = { requestId: 'request', generation: 3, revision: 7, payload: 'save' };
describe('O03D durable cloud recovery', () => {
  it('retries only the approved generation and revision', () => {
    expect(pendingDecision(p, 3, { status: 'ready', revision: 7, payload: 'old' })).toBe('send');
    expect(pendingDecision(p, 4, { status: 'ready', revision: 7, payload: 'old' })).toBe('review');
    expect(pendingDecision(p, 3, { status: 'ready', revision: 8, payload: 'different' })).toBe('conflict');
    expect(pendingDecision(p, 3, { status: 'session_conflict' })).toBe('session_conflict');
    expect(pendingDecision(p, 3, { status: 'ready', revision: 8, payload: 'save' })).toBe('saved');
    expect(pendingDecision(p, 3, { status: 'ready', revision: 9, payload: 'save' })).toBe('conflict');
  });
  it('does not call server for changed generation or invalid file', async () => {
    const api = { cloudRead: vi.fn(), cloudWrite: vi.fn() };
    expect(await resumePending(api, 'token', 4, p)).toBe('review');
    expect(await resumePending(api, 'token', 3, p)).toBe('invalid');
    expect(api.cloudRead).not.toHaveBeenCalled();
    expect(api.cloudWrite).not.toHaveBeenCalled();
  });
  it('scopes durable records to project and authenticated user', async () => {
    const id = '12345678-1234-1234-1234-123456789abc';
    const send = vi.fn<typeof fetch>().mockResolvedValue(new Response(JSON.stringify({ access_token: 'token', user: { id } })));
    const api = new OnlineClient({ url: 'https://one.supabase.co', key: 'sb_publishable_test' }, send);
    expect(await api.login('test@example.invalid', 'test-password')).toEqual({ token: 'token', userId: id });
    expect(api.accountScope(id)).not.toBe(api.accountScope('another'));
    expect(api.accountScope(id)).not.toBe(new OnlineClient({ url: 'https://two.supabase.co', key: 'sb_publishable_test' }).accountScope(id));
  });
});
