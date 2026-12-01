import {test} from 'node:test';
import assert from 'node:assert/strict';
import {validateAlphaEnv} from './preflight.mjs';
const valid={VITE_DRAVIO_SUPABASE_URL:'https://ecyszmbcymvuftfdwiyk.supabase.co',VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY:'sb_publishable_0123456789abcdef',VITE_DRAVIO_EMAIL_OTP_ENABLED:'false'};
test('only designated staging URL, publishable key and disabled OTP accepted',()=>{
  assert.deepEqual(validateAlphaEnv(valid),{url:valid.VITE_DRAVIO_SUPABASE_URL,emailOtp:false});
  assert.throws(()=>validateAlphaEnv({...valid,VITE_DRAVIO_SUPABASE_URL:'https://other.supabase.co'}));
  assert.throws(()=>validateAlphaEnv({...valid,VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY:'sb_secret_x'}));
  assert.throws(()=>validateAlphaEnv({...valid,VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY:'sb_publishable_mock_only'}));
  assert.throws(()=>validateAlphaEnv({...valid,VITE_DRAVIO_EMAIL_OTP_ENABLED:'true'}));
  assert.throws(()=>validateAlphaEnv({}));
});
