// Browser smoke only: production bundle + isolated mock server. Never calls hosted Supabase.
import assert from 'node:assert/strict';
import { pathToFileURL } from 'node:url';
import { spawn } from 'node:child_process';
import { mkdir } from 'node:fs/promises';
const lib=process.env.DRAVIO_PLAYWRIGHT_CORE;
assert.ok(lib,'Set absolute DRAVIO_PLAYWRIGHT_CORE to playwright-core/index.mjs');
const {chromium}=await import(pathToFileURL(lib).href);
const local='http://127.0.0.1:4173';
const fake='https://dravioalphamock.supabase.co';
const id='f3412f08-1718-4972-91bd-41de18000701', egg='f3412f08-1718-4972-91bd-41de18001701';
const specimen=(uid,species)=>({id:uid,species_id:species,nickname:null,mutation:'normal',xp_sec:0,bond:0,revision:0,growth_sec:species==='emberling'?300:480,feed_wait_ms:0,pet_wait_ms:0,bond_daily:0,habitat_id:'origin_meadow',producing:species==='emberling',genotype:{pigment:['R','r'],pattern:['P','p'],eye:['B','b']},parent_ids:[],grandparent_ids:[],lineage_generation:1,breed_wait_ms:0});
function mock(){
  let tokenNo=0,owner=null,generation=0,revision=0,gold=150000000,available=5000000,starter={status:'available'},calls=[];
  const dragons=[specimen(id,'emberling')], origin={ember_profile:false,thermal_discovered:false,aquatic_discovered:false,warm_unlocked:false,pond_unlocked:false,occupied:1,capacity:5,producing:1,budget:5};
  function handle(url,body,token){
    const op=url.pathname.split('/').at(-1);calls.push(op);
    if(op==='token')return {access_token:'test-'+(++tokenNo),refresh_token:'mock-refresh',expires_in:3600};
    if(op==='logout'){if(owner===token)owner=null;return null;}
    if(op==='dravio_play_status')return {status:owner===token?'active':owner?'occupied':'available',generation};
    if(op==='dravio_play_claim'){
      if(body.p_expected!==generation)return {status:'conflict',generation};
      if(owner!==token){owner=token;generation++;}
      return {status:'active',generation};
    }
    if(owner!==token||body.p_generation!==generation)return {status:'session_conflict'};
    if(op==='dravio_world_open_v5')return {status:'ready',revision,gold_micro:gold,habitats:[{available}],dragons,origin,starter_egg:starter,breed_egg:null};
    if(op==='dravio_dragon_care'){
      const d=dragons.find(x=>x.id===body.p_dragon);
      assert.equal(body.p_expected,d.revision);d.revision++;d.bond++;d.bond_daily++;d.xp_sec+=body.p_action==='feed'?8:0;
      return {status:'cared'};
    }
    if(op==='dravio_online_collect'){assert.equal(body.p_expected,revision);gold+=available;available=0;revision++;return {status:'collected'};}
    if(op==='dravio_origin_action'){
      if(body.p_habitat==='origin_warm_rocks'){
        if(body.p_action==='profile')origin.ember_profile=true;
        if(body.p_action==='survey'){assert.ok(origin.ember_profile);origin.thermal_discovered=true;}
        if(body.p_action==='unlock'){assert.ok(origin.thermal_discovered);origin.warm_unlocked=true;}
      }else{
        if(body.p_action==='survey')origin.aquatic_discovered=true;
        if(body.p_action==='unlock'){assert.ok(origin.aquatic_discovered);origin.pond_unlocked=true;}
      }
      return {status:'ok'};
    }
    if(op==='dravio_starter_egg_buy'){assert.equal(starter.status,'available');assert.equal(body.p_expected,revision);gold-=100000000;revision++;starter={status:'incubating',id:egg,wait_ms:0};return {status:'bought'};}
    if(op==='dravio_starter_egg_claim'){assert.equal(starter.id,body.p_egg);assert.equal(starter.status,'incubating');dragons.push(specimen(egg,'sprout'));origin.occupied++;starter={status:'hatched',id:egg};return {status:'hatched'};}
    throw Error('Unexpected mock RPC: '+op);
  }
  return {handle,calls,get gold(){return gold;},get dragons(){return dragons;}};
}
const errors=[];
async function contextFor(browser,viewport,server,mobile=false){
  const context=await browser.newContext({viewport,hasTouch:mobile,isMobile:mobile,serviceWorkers:'block'});
  // No real external network traffic, including the fake project.
  await context.route('**/*',async route=>{
    const url=new URL(route.request().url());
    if(url.origin===local){await route.continue();return;}
    errors.push('Unexpected external network request: '+url.origin);
    await route.abort();
  });
  await context.exposeBinding('__dravioTestRpc',async (_source, request)=>{
    try{
      const url=new URL(request.url);
      assert.equal(url.origin,fake);
      assert.equal(request.method,'POST');
      const result=server.handle(url,JSON.parse(request.body??'{}'),(request.authorization??'').replace(/^Bearer /,''));
      return {status:result===null?204:200,result};
    }catch(e){errors.push(String(e));return {status:500,result:{error:'mock assertion'}};}
  });
  await context.addInitScript(({origin})=>{
    const nativeFetch=window.fetch.bind(window);
    window.fetch=async (input,init)=>{
      const url=new URL(typeof input==='string'?input:input instanceof URL?input.href:input.url,location.href);
      if(url.origin!==origin)return nativeFetch(input,init);
      const headers=new Headers(init?.headers);
      if(init?.signal?.aborted)throw new DOMException('Aborted','AbortError');
      const r=await window.__dravioTestRpc({url:url.href,method:init?.method??'GET',body:init?.body,authorization:headers.get('Authorization')});
      if(init?.signal?.aborted)throw new DOMException('Aborted','AbortError');
      return new Response(r.status===204?null:JSON.stringify(r.result),{status:r.status,headers:{'Content-Type':'application/json'}});
    };
  },{origin:fake});
  return context;
}
async function openPage(context){
  const p=await context.newPage();
  p.on('pageerror',e=>errors.push(e.message));
  p.on('requestfailed',r=>{if(new URL(r.url()).origin!==local)errors.push('Network failure outside localhost');});
  p.on('dialog',d=>d.accept());
  await p.goto(local);
  await p.getByRole('button',{name:'English',exact:true}).click();
  return p;
}
async function login(p){
  await p.locator('input[name=email]').fill('alpha@example.invalid');
  await p.locator('input[name=password]').fill('fake-only-password');
  await p.getByRole('button',{name:'Sign in',exact:true}).click();
}
async function ready(p){await p.getByText('Connected · progress saved on server',{exact:true}).waitFor();}
async function layout(p,name){
  assert.ok(await p.evaluate(()=>document.documentElement.scrollWidth<=window.innerWidth+1),name+' horizontal overflow');
  const bounds=await p.getByTestId('online-world-canvas').boundingBox();
  assert.ok(bounds&&bounds.width>100&&bounds.height>70,name+' canvas size');
  await p.screenshot({path:'browser-artifacts/'+name+'.png',fullPage:true});
}
async function scenario(browser,viewport,mobile,name){
  const s=mock(),ctx=await contextFor(browser,viewport,s,mobile);
  let p;
  try{
    p=await openPage(ctx);await login(p);await ready(p);
    await p.getByTestId('online-world-canvas').waitFor();
    await p.getByRole('button',{name:'Emberling',exact:true}).click();
    await p.getByRole('button',{name:'Pet',exact:true}).click();
    await p.getByText('Open Origin zone, read the Emberling profile, survey and unlock Warm rocks.',{exact:true}).first().waitFor();
    assert.equal(s.dragons[0].bond,1);
    await p.getByRole('button',{name:'Inspect 3D',exact:true}).click();
    await p.getByRole('heading',{name:'Emberling 360° inspection'}).waitFor();
    await layout(p,name+'-inspector');
    await p.getByRole('button',{name:'Close 3D inspection',exact:true}).click();
    await p.getByRole('button',{name:'Collect gold',exact:true}).click();
    await p.getByText('Saved gold: 155 G',{exact:true}).waitFor();
    await p.locator('details.sanctuary-drawer > summary').filter({hasText:'Origin zone'}).click();
    const panel=p.getByRole('region',{name:'Origin zone',exact:true});
    await panel.getByRole('button',{name:'Read Emberling profile'}).click();
    await panel.getByRole('button',{name:'Survey',exact:true}).first().click();
    await panel.getByRole('button',{name:'Unlock free',exact:true}).first().click();
    await panel.getByRole('button',{name:'Survey',exact:true}).click();
    await panel.getByRole('button',{name:'Unlock free',exact:true}).click();
    await p.locator('details.sanctuary-drawer > summary').filter({hasText:'Incubator'}).click();
    await p.getByRole('button',{name:'Buy and incubate'}).click();
    await p.getByRole('button',{name:'Hatch in meadow'}).click();
    await p.getByText('Sproutling claimed',{exact:true}).waitFor();
    assert.equal(s.gold,55000000);assert.equal(s.dragons.length,2);
    await p.getByRole('button',{name:'Sproutling',exact:true}).waitFor();
    await layout(p,name+'-hatch');
    const before=s.calls.filter(x=>x==='dravio_dragon_care').length;
    await ctx.setOffline(true);
    await p.getByText('Connection lost. Reconnecting…',{exact:true}).waitFor();
    assert.ok(await p.locator('.action-pet').isDisabled());
    assert.equal(s.calls.filter(x=>x==='dravio_dragon_care').length,before);
    await ctx.setOffline(false);
    await ready(p);
    if(!mobile){
      const other=await contextFor(browser,viewport,s);
      try{
        const q=await openPage(other);await login(q);
        await q.getByRole('button',{name:'Play on this device'}).click();await ready(q);
        await p.bringToFront();
        await p.evaluate(()=>document.dispatchEvent(new Event('visibilitychange')));
        await p.getByText('Play session transferred to another device.',{exact:true}).waitFor();
        assert.equal(await p.getByTestId('online-world-canvas').count(),0);
        assert.equal(await q.getByRole('button',{name:'Sproutling',exact:true}).count(),1);
        await q.getByRole('button',{name:'Sign out',exact:true}).click();
        await q.getByRole('button',{name:'Sign in',exact:true}).waitFor();
      }finally{await other.close();}
    }
  }catch(e){
    console.error('Scenario failed:',name,'RPC sequence:',s.calls.join(', '),'mock/page errors:',errors);
    if(p){try{await p.screenshot({path:'browser-artifacts/'+name+'-failure.png',fullPage:true,timeout:5000});}catch{/* retain original error */}}
    throw e;
  }finally{await ctx.close();}
}
await mkdir('browser-artifacts',{recursive:true});
const server=spawn(process.execPath,['node_modules/vite/bin/vite.js','preview','--host','127.0.0.1','--port','4173','--strictPort'],{stdio:'inherit'});
let browser;
try{
  for(let i=0;i<60;i++){
    try{if((await fetch(local)).ok)break;}catch{/* wait for local preview */}
    if(i===59)throw Error('preview failed');
    await new Promise(r=>setTimeout(r,250));
  }
  browser=await chromium.launch({channel:'chrome',headless:true});
  await scenario(browser,{width:1366,height:768},false,'desktop');
  await scenario(browser,{width:390,height:844},true,'mobile');
  assert.deepEqual(errors,[]);
  console.log('Browser smoke passed: desktop + mobile; mock transport only.');
}finally{await browser?.close();server.kill();}
