import { describe, expect, it, vi } from 'vitest';
import { OnlineGame } from '../../src/online/onlineGame';
import { ApiError, parseWallet } from '../../src/online/onlineApi';
import type { AuthSession, OnlineApi, Lease, Wallet, CollectResult } from '../../src/online/onlineApi';
const auth: AuthSession = { access: 'a', refresh: 'r', expiresAt: 1000000 };
const wallet: Wallet = { revision: 0, gold: 150000000, available: 5000000 };
function setup() {
  const api = {
    login: vi.fn<OnlineApi['login']>().mockResolvedValue(auth),
    refresh: vi.fn<OnlineApi['refresh']>().mockResolvedValue(auth),
    logout: vi.fn<OnlineApi['logout']>().mockResolvedValue(undefined),
    status: vi.fn<OnlineApi['status']>().mockResolvedValue({ status: 'active', generation: 1 } satisfies Lease),
    claim: vi.fn<OnlineApi['claim']>().mockResolvedValue({ status: 'active', generation: 1 } satisfies Lease),
    open: vi.fn<OnlineApi['open']>().mockResolvedValue(wallet),
    collect: vi.fn<OnlineApi['collect']>().mockResolvedValue({ status: 'collected' } satisfies CollectResult),
  };
  const game = new OnlineGame(api, () => 0, () => 'request-1');
  return { api, game };
}
describe('online-only session', () => {
  it('does not mutate progress offline; reconnects without login', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    game.disconnected();
    await game.collect();
    expect(api.collect).not.toHaveBeenCalled();
    expect(game.snapshot().phase).toBe('reconnecting');
    await game.check(true);
    expect(game.snapshot().phase).toBe('ready');
    expect(api.login).toHaveBeenCalledTimes(1);
  });
  it('does not replay committed collect after lost response', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.collect.mockRejectedValueOnce(new ApiError('network'));
    await game.collect();
    expect(game.snapshot().phase).toBe('reconnecting');
    api.open.mockResolvedValue({ ...wallet, revision: 1, gold: 155000000 });
    await game.check(true);
    expect(api.collect).toHaveBeenCalledTimes(1);
    expect(game.snapshot().wallet?.gold).toBe(155000000);
  });
  it('retries the same id when server revision has not advanced', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.collect.mockRejectedValueOnce(new ApiError('network'));
    await game.collect();
    await game.check(true);
    expect(api.collect).toHaveBeenCalledTimes(2);
    expect(api.collect.mock.calls[0]).toEqual(api.collect.mock.calls[1]);
  });
  it('never automatically reclaims a lost lease', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.status.mockResolvedValue({ status: 'occupied', generation: 2 });
    await game.check(true);
    expect(game.snapshot().phase).toBe('sessionEnded');
    expect(game.snapshot().wallet).toBeNull();
    expect(api.claim).not.toHaveBeenCalled();
    await game.collect();
    expect(api.collect).not.toHaveBeenCalled();
  });
  it('rejects untrusted wallet response', () => {
    expect(parseWallet({ status: 'session_conflict' })).toBeNull();
    expect(() => parseWallet({ status: 'ready', revision: 0, gold_micro: -1, habitats: [] })).toThrow();
  });
});
