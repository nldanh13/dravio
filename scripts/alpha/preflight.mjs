import { loadEnv } from 'vite';
import { pathToFileURL } from 'node:url';

const STAGING='https://ecyszmbcymvuftfdwiyk.supabase.co';
export function validateAlphaEnv(env) {
  if (env.VITE_DRAVIO_SUPABASE_URL?.replace(/\/$/,'')!==STAGING) throw Error('Alpha must use the designated Seoul staging project.');
  if (!/^sb_publishable_[A-Za-z0-9_-]+$/.test(env.VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY??'') || /mock|placeholder|example/i.test(env.VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY??'')) throw Error('Configure a real staging publishable key; never use a secret or service-role key.');
  if (env.VITE_DRAVIO_EMAIL_OTP_ENABLED!=='false') throw Error('Alpha email OTP must remain disabled until delivery is verified.');
  return {url:STAGING,emailOtp:false};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href){
  try{
    validateAlphaEnv(loadEnv('alpha',process.cwd(),'VITE_DRAVIO_'));
    console.log('Alpha configuration passed (Seoul staging, OTP disabled). Credentials not printed. This is a local configuration check, not a connectivity test.');
  }catch(e){console.error(e.message);process.exitCode=1;}
}
