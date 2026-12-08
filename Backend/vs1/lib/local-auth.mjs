// Local integration adapter only. No provider or production admission policy.
import { decodeRawMutation } from './mutation-wire.mjs';
const uuid=/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
export function localAuthConfig(info) {
  const api=new URL(info.API_URL);
  if(api.protocol!=='http:'||!['127.0.0.1','localhost','[::1]'].includes(api.hostname)||
    api.username||api.password||api.pathname!=='/'||api.search||api.hash)throw Error('Local Auth URL required');
  const apiKey=info.PUBLISHABLE_KEY||info.ANON_KEY;
  if(typeof apiKey!=='string'||!apiKey||apiKey.startsWith('sb_secret_'))throw Error('Public Auth key required');
  return {base:api.origin+'/auth/v1',apiKey};
}
export async function authCall(config,path,{token,body}={}) {
  if(!['/user','/signup','/token?grant_type=password','/logout?scope=local'].includes(path))throw Error('Unexpected local Auth path');
  const headers={apikey:config.apiKey};
  if(token)headers.authorization='Bearer '+token;
  if(body!==undefined)headers['content-type']='application/json';
  const response=await fetch(config.base+path,{method:body!==undefined||path.startsWith('/logout')?'POST':'GET',
    headers,body:body===undefined?undefined:JSON.stringify(body),redirect:'error',signal:AbortSignal.timeout(10000)});
  if(!response.ok)throw Error('Local Auth rejected request: '+response.status);
  if(response.status===204)return null;
  return response.json();
}
export async function verifyLocalAccessToken(config,token) {
  if(typeof token!=='string'||token.length>32768||!/^[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+$/.test(token))throw Error('Invalid access token');
  // The Auth server verifies the exact token before any decoded claim is trusted.
  const user=await authCall(config,'/user',{token});
  const claims=decodeRawMutation(Buffer.from(token.split('.')[1],'base64url'));
  if(claims.iss!==config.base||claims.aud!=='authenticated'||claims.role!=='authenticated'||
    !Number.isSafeInteger(claims.exp)||claims.exp<=Math.floor(Date.now()/1000)||
    (claims.nbf!==undefined&&(!Number.isSafeInteger(claims.nbf)||claims.nbf>Math.floor(Date.now()/1000)))||
    typeof claims.sub!=='string'||!uuid.test(claims.sub)||user.id!==claims.sub||
    typeof claims.session_id!=='string'||!uuid.test(claims.session_id))throw Error('Invalid verified claims');
  // Only verified UID/session returned; do not persist JWT or user_metadata.
  // Database must STILL check auth.sessions and current gameplay epoch under lock.
  return {uid:claims.sub,sessionId:claims.session_id};
}
