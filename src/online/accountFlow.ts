import { ApiError } from './onlineApi';
import type { AccountApi, AuthSession, EmailPurpose } from './onlineApi';

export type AccountStep = 'request' | 'code' | 'password' | 'revoke' | 'done';
export interface AccountView { step: AccountStep; busy: boolean; error: boolean; retryAt: number }
export function validNewPassword(p: string): boolean { return [...p].length >= 12 && new TextEncoder().encode(p).length <= 72; }

/** Separate, memory-only email flow. No gameplay/session claim API in this interface. */
export class AccountFlow {
  private state: AccountView = {step:'request',busy:false,error:false,retryAt:0};
  private email = '';
  private session: AuthSession | null = null;
  private purpose: EmailPurpose = 'signup';
  private listeners = new Set<() => void>();
  constructor(private readonly api: AccountApi, private readonly now = Date.now) {}
  snapshot = () => this.state;
  subscribe = (f: () => void) => { this.listeners.add(f); return () => { this.listeners.delete(f); }; };
  private set(patch: Partial<AccountView>) { this.state = {...this.state,...patch}; this.listeners.forEach(f => f()); }
  private async run(task: () => Promise<void>) {
    if (this.state.busy || this.now() < this.state.retryAt) return;
    this.set({busy:true,error:false,retryAt:0});
    try { await task(); } catch(e) {
      this.set({error:true,retryAt:e instanceof ApiError && e.kind === 'rate' ? this.now()+e.retryAfterMs : 0});
    } finally { this.set({busy:false}); }
  }
  async request(email: string, purpose: EmailPurpose, password = '') {
    if (this.state.step !== 'request') return;
    if (!email.trim() || (purpose === 'signup' && !validNewPassword(password))) {this.set({error:true});return;}
    await this.run(async () => {
      this.email = email.trim(); this.purpose = purpose;
      try {
        if (purpose === 'signup') await this.api.requestSignup(this.email,password);
        else await this.api.requestRecovery(this.email);
      } catch(e) {
        // Identical response for account-dependent 400/422 errors. Never claim mail arrived.
        if (!(e instanceof ApiError && e.kind === 'auth')) throw e;
      }
      this.set({step:'code'});
    });
  }
  async verify(token: string) {
    if (this.state.step !== 'code' || !/^\d{6}$/.test(token)) return;
    await this.run(async () => {
      this.session = await this.api.verifyEmail(this.email,token,this.purpose);
      if (this.purpose === 'recovery') this.set({step:'password'});
      else { this.set({step:'revoke'}); await this.revoke(); }
    });
  }
  async reset(password: string) {
    if (this.state.step !== 'password' || !this.session) return;
    if (!validNewPassword(password)) {this.set({error:true});return;}
    await this.run(async () => {
      const s = this.session;
      if (!s || s.expiresAt <= this.now()) throw new ApiError('auth');
      await this.api.updatePassword(s,password);
      this.set({step:'revoke'});
      await this.revoke();
    });
  }
  private async revoke() {
    if (!this.session) throw new ApiError('auth');
    await this.api.logout(this.session,this.purpose === 'recovery' ? 'global' : 'local');
    this.session = null; this.email = '';
    this.set({step:'done'});
  }
  async retryRevoke() {
    if (this.state.step !== 'revoke') return;
    await this.run(() => this.revoke());
  }
  backToRequest() {
    if (this.state.busy || this.state.step !== 'code') return;
    this.email = '';
    this.set({step:'request',error:false});
  }
}
