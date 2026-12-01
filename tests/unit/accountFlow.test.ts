import { describe, expect, it, vi } from 'vitest';
import { AccountFlow, validNewPassword } from '../../src/online/accountFlow';
import { ApiError, RestOnlineApi } from '../../src/online/onlineApi';
import type { AccountApi, AuthSession } from '../../src/online/onlineApi';
const session: AuthSession = {access:'a',refresh:'r',expiresAt:100000};
function setup(now=()=>0) {
  const api = {
    requestSignup:vi.fn<AccountApi['requestSignup']>().mockResolvedValue(undefined),
    requestRecovery:vi.fn<AccountApi['requestRecovery']>().mockResolvedValue(undefined),
    verifyEmail:vi.fn<AccountApi['verifyEmail']>().mockResolvedValue(session),
    updatePassword:vi.fn<AccountApi['updatePassword']>().mockResolvedValue(undefined),
    logout:vi.fn<AccountApi['logout']>().mockResolvedValue(undefined),
  };
  return {api,flow:new AccountFlow(api,now)};
}
describe('account lifecycle',()=>{
  it('signup verifies then revokes locally, without entering gameplay',async()=>{
    const {api,flow}=setup();
    await flow.request('a@example.invalid','signup','strong-long-password');
    await flow.verify('123456');
    expect(api.verifyEmail).toHaveBeenCalledWith('a@example.invalid','123456','signup');
    expect(api.logout).toHaveBeenCalledWith(session,'local');
    expect(flow.snapshot().step).toBe('done');
  });
  it('recovery changes password once and retries failed global revoke',async()=>{
    const {api,flow}=setup();
    await flow.request('a@example.invalid','recovery');
    await flow.verify('123456');
    expect(flow.snapshot().step).toBe('password');
    api.logout.mockRejectedValueOnce(new ApiError('network'));
    await flow.reset('strong-long-password');
    expect(flow.snapshot().step).toBe('revoke');
    expect(flow.snapshot().error).toBe(true);
    await flow.retryRevoke();
    expect(api.updatePassword).toHaveBeenCalledTimes(1);
    expect(api.logout).toHaveBeenLastCalledWith(session,'global');
    expect(flow.snapshot().step).toBe('done');
  });
  it('does not enumerate accounts and blocks invalid passwords and codes',async()=>{
    const {api,flow}=setup();
    await flow.request('a@example.invalid','signup','short');
    expect(api.requestSignup).not.toHaveBeenCalled();
    api.requestRecovery.mockRejectedValueOnce(new ApiError('auth'));
    await flow.request('a@example.invalid','recovery');
    expect(flow.snapshot().step).toBe('code');
    await flow.verify('123');
    expect(api.verifyEmail).not.toHaveBeenCalled();
    expect(validNewPassword('🐉'.repeat(19))).toBe(false);
  });
  it('respects email rate limit',async()=>{
    let now=0;
    const {api,flow}=setup(()=>now);
    api.requestRecovery.mockRejectedValueOnce(new ApiError('rate',10000));
    await flow.request('a@example.invalid','recovery');
    await flow.request('a@example.invalid','recovery');
    expect(api.requestRecovery).toHaveBeenCalledTimes(1);
    now=10000;
    await flow.request('a@example.invalid','recovery');
    expect(flow.snapshot().step).toBe('code');
  });
  it('uses explicit recovery verification, PUT user and global logout',async()=>{
    const send=vi.fn<typeof fetch>().mockResolvedValueOnce(new Response(JSON.stringify({access_token:'a',refresh_token:'r',expires_in:3600}))).mockResolvedValueOnce(new Response('{}')).mockResolvedValueOnce(new Response(null,{status:204}));
    const api=new RestOnlineApi('https://example.supabase.co','sb_publishable_test',send);
    const s=await api.verifyEmail('a@example.invalid','123456','recovery');
    await api.updatePassword(s,'strong-long-password');
    await api.logout(s,'global');
    expect(send.mock.calls[0]?.[0]).toContain('/auth/v1/verify');
    expect(JSON.parse(String(send.mock.calls[0]?.[1]?.body))).toEqual({email:'a@example.invalid',token:'123456',type:'recovery'});
    expect(send.mock.calls[1]?.[1]?.method).toBe('PUT');
    expect(send.mock.calls[2]?.[0]).toContain('scope=global');
  });
});
