// Passive, bounded closed-realm observation. Regular requests alone are not
// proof of automation: accessible controls and legitimate automation exist.
export class BehaviorWindow {
  #lastSequence = 0n;
  #lastTime = null;
  #periods = [];
  get review() {
    if (this.#periods.length !== 12) return false;
    const mean = this.#periods.reduce((a,b)=>a+b,0)/12;
    return mean >= 500 && mean <= 30000 &&
      this.#periods.every(p=>Math.abs(p-mean)<=Math.max(50,mean*0.05));
  }
  sample(sequence, now) {
    if (typeof sequence !== 'bigint' || sequence <= this.#lastSequence ||
        !Number.isFinite(now)) return; // Reads, repeats and stale commands.
    this.#lastSequence = sequence;
    if (this.#lastTime !== null) {
      const period = now-this.#lastTime;
      if (period < 500 || period > 30000) this.#periods = [];
      else {
        this.#periods.push(period);
        if (this.#periods.length > 12) this.#periods.shift();
      }
    }
    this.#lastTime=now;
  }
}
