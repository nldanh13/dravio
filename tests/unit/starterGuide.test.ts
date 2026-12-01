import {describe,it,expect} from 'vitest';
import {starterSteps} from '../../src/online/starterGuide';
import type {Wallet, OnlineDragon, OriginState} from '../../src/online/onlineApi';
const origin:OriginState={emberProfile:false,thermalDiscovered:false,aquaticDiscovered:false,warmUnlocked:false,pondUnlocked:false,occupied:1,capacity:5,producing:1,budget:5};
const dragon:OnlineDragon={id:'f3412f08-1718-4972-91bd-41de18000701',speciesId:'emberling',nickname:null,mutation:'normal',xpSec:0,bond:0,revision:0,growthSec:300,feedWaitMs:0,petWaitMs:0,bondDaily:0,habitatId:'origin_meadow',producing:true,genotype:{pigment:['R','r'],pattern:['P','p'],eye:['B','b']},parentIds:[],grandparentIds:[],lineageGeneration:1,breedWaitMs:0};
const w:Wallet={revision:0,gold:150000000,available:0,dragons:[dragon],origin,starterEgg:{status:'available'},breedEgg:null};
describe('server-derived starter guide',()=>{
  it('starts with five incomplete steps',()=>expect(starterSteps(w).map(s=>s.done)).toEqual([false,false,false,false,false]));
  it('reads confirmation, not elapsed time or local events',()=>{
    expect(starterSteps({...w,dragons:[{...dragon,bond:1}],starterEgg:{status:'incubating',id:dragon.id,waitMs:0}}).map(s=>s.done)).toEqual([true,false,false,true,false]);
  });
  it('completes based on existing account data without resetting it',()=>{
    const done={...w,origin:{...origin,warmUnlocked:true,pondUnlocked:true},dragons:[{...dragon,bond:1}],starterEgg:{status:'hatched' as const,id:dragon.id}};
    expect(starterSteps(done).every(s=>s.done)).toBe(true);
    expect(w.gold).toBe(150000000);
  });
});
