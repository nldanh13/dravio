// Real end-to-end browser test. All requests target the isolated runner-local Supabase.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { randomUUID, randomBytes } from 'node:crypto';
import { spawn, spawnSync } from 'node:child_process';
import { pathToFileURL } from 'node:url';
const config=JSON.parse(readFileSync(process.argv[2],'utf8'));
const api='http://127.0.0.1:54321', local='http://127.0.0.1:4173';
assert.ok([api,'http://localhost:54321'].includes(config.API_URL),'Local API only');
const key=config.PUBLISHABLE_KEY, admin=config.SECRET_KEY??config.SERVICE_ROLE_KEY;
assert.match(key??'',/^sb_publishable_[A-Za-z0-9_-]+$/,'Missing modern local publishable key');
assert.ok(typeof admin==='string'&&admin.length>20,'Missing local admin credential');
const lib=process.env.DRAVIO_PLAYWRIGHT_CORE;
assert.ok(lib,'Missing isolated Playwright driver');
const {chromium}=await import(pathToFileURL(lib).href);
const env={...process.env,VITE_DRAVIO_SUPABASE_URL:api,VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY:key,VITE_DRAVIO_EMAIL_OTP_ENABLED:'false'};
const build=spawnSync(process.execPath,['node_modules/vite/bin/vite.js','build','--mode','local-e2e'],{env,stdio:'inherit'});
assert.equal(build.status,0,'Local-only browser build failed');
const email='dravio-e2e-'+randomUUID()+'@example.com',password=randomBytes(24).toString('hex');
async function adminRequest(path,method,body){
  const headers={apikey:admin,'Content-Type':'application/json'};
  if(admin.split('.').length===3)headers.Authorization='Bearer '+admin;
  const r=await fetch(api+path,{method,headers,...(body?{body:JSON.stringify(body)}:{}),redirect:'error',signal:AbortSignal.timeout(12000)});
  assert.ok(r.ok,'Local Admin API HTTP '+r.status);
  const text=await r.text();return text?JSON.parse(text):null;
}
let browser,server,userId,failed=false;
const errors=[],trace=[];
let stage='initialize';
async function context(viewport,mobile=false){
  const c=await browser.newContext({viewport,hasTouch:mobile,isMobile:mobile,serviceWorkers:'block'});
  c.on('response',r=>{const u=new URL(r.url());if(u.origin===api)trace.push(r.request().method()+' '+u.pathname+' '+r.status());});
  c.on('requestfailed',r=>{const u=new URL(r.url());if(u.origin===api)trace.push(r.method()+' '+u.pathname+' failed: '+(r.failure()?.errorText??'unknown'));});
  await c.route('**/*',async route=>{
    const origin=new URL(route.request().url()).origin;
    if(origin===local||origin===api){await route.continue();return;}
    errors.push('Unexpected network origin');await route.abort();
  });
  return c;
}
async function page(c){
  const p=await c.newPage();p.on('pageerror',e=>errors.push(e.message));p.on('dialog',d=>d.accept());
  p.setDefaultTimeout(20000);
  await p.goto(local);await p.getByRole('button',{name:'English',exact:true}).click();return p;
}
async function login(p){
  await p.locator('input[name=email]').fill(email);
  await p.locator('input[name=password]').fill(password);
  await p.getByRole('button',{name:'Sign in',exact:true}).click();
}
const status=p=>p.getByText('Connected · progress saved on server',{exact:true});
async function ready(p){await status(p).waitFor();}
async function layout(p){
  const r=await p.getByTestId('online-world-canvas').boundingBox();
  assert.ok(r&&r.width>100&&r.height>70,'Canvas size invalid');
  assert.ok(await p.evaluate(()=>document.documentElement.scrollWidth<=window.innerWidth+1),'Horizontal overflow');
}
try{
  const u=await adminRequest('/auth/v1/admin/users','POST',{email,password,email_confirm:true});userId=u.id;
  assert.match(userId,/^[0-9a-f-]{36}$/i);
  server=spawn(process.execPath,['node_modules/vite/bin/vite.js','preview','--host','127.0.0.1','--port','4173','--strictPort'],{stdio:'inherit'});
  for(let i=0;i<60;i++){
    try{if((await fetch(local)).ok)break;}catch{/* local preview boot */}
    if(i===59)throw Error('Local preview unavailable');
    await new Promise(r=>setTimeout(r,250));
  }
  browser=await chromium.launch({channel:'chrome',headless:true});
  const desktop=await context({width:1366,height:768});
  stage='desktop initial sign-in';
  const p=await page(desktop);await login(p);await ready(p);
  await p.getByText('Saved gold: 150 G',{exact:true}).waitFor();
  stage='desktop care and discovery';
  await p.getByRole('button',{name:'Emberling',exact:true}).click();
  await p.getByRole('button',{name:'Pet',exact:true}).click();
  await p.getByText('Open Origin zone, read the Emberling profile, survey and unlock Warm rocks.',{exact:true}).first().waitFor();
  await layout(p);
  await p.locator('details.sanctuary-drawer > summary').filter({hasText:'Origin zone'}).click();
  const origin=p.getByRole('region',{name:'Origin zone',exact:true});
  await origin.getByRole('button',{name:'Read Emberling profile'}).click();
  await origin.getByRole('button',{name:'Survey',exact:true}).first().click();
  await origin.getByRole('button',{name:'Unlock free',exact:true}).first().click();
  await origin.getByRole('button',{name:'Survey',exact:true}).click();
  await origin.getByRole('button',{name:'Unlock free',exact:true}).click();
  await p.locator('details.sanctuary-drawer > summary').filter({hasText:'Incubator'}).click();
  await p.getByRole('button',{name:'Buy and incubate'}).click();
  await p.getByText('Saved gold: 50 G',{exact:true}).waitFor();
  assert.equal(await p.getByRole('button',{name:'Hatch in meadow'}).count(),0,'Real incubation must not be skipped');
  stage='desktop reconnect';
  await desktop.setOffline(true);
  await p.getByText('Connection lost. Reconnecting…',{exact:true}).waitFor();
  assert.ok(await p.locator('.action-pet').isDisabled());
  await desktop.setOffline(false);await ready(p);
  stage='mobile takeover';
  const mobile=await context({width:390,height:844},true);
  const q=await page(mobile);await login(q);
  await q.getByRole('button',{name:'Play on this device'}).click();await ready(q);
  await q.getByText('Saved gold: 50 G',{exact:true}).waitFor();
  await layout(q);
  await p.bringToFront();await p.evaluate(()=>document.dispatchEvent(new Event('visibilitychange')));
  await p.getByText('Play session transferred to another device.',{exact:true}).waitFor();
  assert.equal(await p.getByTestId('online-world-canvas').count(),0);
  await q.bringToFront();
  await q.getByRole('button',{name:'Sign out all devices',exact:true}).click();
  await q.getByRole('button',{name:'Sign in',exact:true}).waitFor();
  stage='mobile sign-in after global revocation';
  // Fresh login after actual Auth global revocation, state survives.
  await login(q);await ready(q);
  await q.getByText('Saved gold: 50 G',{exact:true}).waitFor();
  await q.getByRole('button',{name:'Sign out',exact:true}).click();
  await q.getByRole('button',{name:'Sign in',exact:true}).waitFor();
  assert.deepEqual(errors,[]);
  console.log('Real local browser integration passed: desktop + mobile, real Auth, CORS/REST, care, unlocks, purchase, reconnect, takeover, global logout and persisted wallet.');
}catch(e){
  console.error('Real local browser scenario failed at:',stage,e.message.replaceAll(email,'[test email]').replaceAll(password,'[redacted]'));
  console.error('Local API method/path/status only:',trace.join(' | '));
  failed=true;
}finally{
  await browser?.close();server?.kill();
  if(userId){try{await adminRequest('/auth/v1/admin/users/'+userId,'DELETE');}catch{failed=true;console.error('Disposable account cleanup failed');}}
}
if(failed)process.exitCode=1;
