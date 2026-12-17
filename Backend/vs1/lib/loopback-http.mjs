// Local-only transport. Identity, command planning and transaction execution
// are injected by the trusted fixture adapter, never by a request.
import { createServer } from 'node:http';
import { hatchRoutes,p1Mutations,p1Queries } from './p1-fixture.mjs';
export const isLocalSyncRoute=endpoint=>sync.has(endpoint);
const sync=new Set(['region.profile_confirm','intro.complete_or_skip','leader.create','tutorial.find_egg',
 'tutorial.place_egg','tutorial.hatch_complete','tutorial.dragon_seen','tutorial.build_farm',
 'building.collect','building.collect_all','building.create','building.upgrade','tutorial.feed','dragon.feed','tutorial.complete',...p1Mutations]);
const sessions=new Set(['session.bootstrap','session.delta','session.takeover']);
const MAX=1048576;
const fail=(status,code)=>Object.assign(new Error(code),{httpStatus:status,publicCode:code});
// Optional disposable PvE routes (VS2 ENGINE_V1): battle.resolve plus the
// fixture-only battle.replay read. A command may carry after(result,identity),
// called once its transaction has committed; it must not throw.
export async function startLoopbackHttp({verify,plan,transact,battleFixturePlan,replayPlan,supportsHatch=false}){
 let active=0;
 const server=createServer({requestTimeout:15000,headersTimeout:10000,maxHeaderSize:65536},async(req,res)=>{
   let counted=false;
   const send=(status,value)=>{res.writeHead(status,{'content-type':'application/json','cache-control':'no-store'});res.end(JSON.stringify(value));};
   try{
     if(req.socket.remoteAddress!=='127.0.0.1')throw fail(403,'FIXTURE_LOOPBACK_ONLY');
     if(req.method!=='POST')throw fail(405,'FIXTURE_METHOD');
     const endpoint=req.url?.slice(1);
     if(hatchRoutes.includes(endpoint)&&supportsHatch!==true)throw fail(404,'FIXTURE_ROUTE_DISABLED');
     if(!sync.has(endpoint)&&!sessions.has(endpoint)&&!p1Queries.includes(endpoint)&&!(endpoint==='battle.resolve'&&battleFixturePlan)&&!(endpoint==='battle.replay'&&replayPlan))throw fail(404,'FIXTURE_ROUTE_DISABLED');
     if(req.headers['content-type']!=='application/json')throw fail(415,'FIXTURE_CONTENT_TYPE');
     if(active>=8)throw fail(503,'FIXTURE_BUSY');
     active++;counted=true;
     const token=/^Bearer ([-_.A-Za-z0-9]+)$/.exec(req.headers.authorization||'')?.[1];
     if(!token||token.length>32768)throw fail(401,'FIXTURE_AUTH');
     if(Number(req.headers['content-length'])>MAX)throw fail(413,'FIXTURE_BODY_LIMIT');
     const chunks=[];let size=0;
     for await(const chunk of req.iterator({destroyOnReturn:false})){
       size+=chunk.length;if(size>MAX)throw fail(413,'FIXTURE_BODY_LIMIT');chunks.push(chunk);
     }
     const raw=Buffer.concat(chunks);
     let identity;
     try{identity=await verify(token);}catch{throw fail(401,'FIXTURE_AUTH');}
     let command;
     try{command=endpoint==='battle.resolve'?battleFixturePlan(identity,endpoint,raw):endpoint==='battle.replay'?replayPlan(identity,endpoint,raw):plan(identity,endpoint,raw);}catch(e){if(e instanceof TypeError)throw fail(400,'FIXTURE_MALFORMED');throw e;}
     const result=await transact(command.statement,command.validate);
     send(200,result);
     if(command.after)command.after(result,identity);
   }catch(e){
     if(!res.headersSent){
      if(!req.complete)res.setHeader('connection','close');
      send(e.httpStatus||500,{error:e.publicCode||'FIXTURE_INTERNAL'});
     }else res.destroy();
   }finally{if(counted)active--;}
 });
 await new Promise((resolve,reject)=>{server.once('error',reject);server.listen(0,'127.0.0.1',resolve);});
 return {base:'http://127.0.0.1:'+server.address().port,
   close:()=>new Promise((resolve,reject)=>server.close(e=>e?reject(e):resolve()))};
}
