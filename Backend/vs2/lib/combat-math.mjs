// D13 exact integer primitives, not a complete damage or simulation pipeline.
function integer(n,min=0,max=Number.MAX_SAFE_INTEGER){
 if(!Number.isSafeInteger(n)||n<min||n>max)throw new RangeError('Combat integer outside bounds');
 return BigInt(n);
}
function number(n){if(n>BigInt(Number.MAX_SAFE_INTEGER)||n<0n)throw new RangeError('Combat result outside bounds');return Number(n);}
// Inputs in milli-units, result whole HP for D13 §6 step 1 only.
export function baseDamage(atkMilli,defMilli,coefficientMilli){
 const n=integer(atkMilli)*integer(coefficientMilli)*100n,d=1000n*(100000n+integer(defMilli));
 const result=(2n*n+d)/(2n*d);
 return number(result<1n?1n:result);
}
// ceil(seconds * tick_hz); milliseconds supplied as exact integer.
export function durationTicks(milliseconds,tickHz){
 return number((integer(milliseconds)*integer(tickHz,1)+999n)/1000n);
}
// Max allowed shield only, floor to avoid exceeding cap at sub-milli boundary.
export function shieldLimit(maxHpMilli,capPercent){
 return number(integer(maxHpMilli,1)*integer(capPercent,0,100)/100n);
}
