import type { Wallet } from './onlineApi';

/** Derived guidance only: no tutorial save, grants, rewards, or optimistic state. */
export function starterSteps(wallet: Wallet) {
  return [
    {key:'care',done:wallet.dragons.some(d=>d.bond>0)},
    {key:'warm',done:wallet.origin.warmUnlocked},
    {key:'pond',done:wallet.origin.pondUnlocked},
    {key:'egg',done:wallet.starterEgg.status!=='available'},
    {key:'hatch',done:wallet.starterEgg.status==='hatched'},
  ] as const;
}
