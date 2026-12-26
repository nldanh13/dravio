using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WingsToLight.Integration.SliceWire;
using WingsToLight.Core.Network;
using System.Net;
using System.Net.Sockets;

static void Check(bool ok,string label){if(!ok)throw new Exception(label);}
static byte[] Raw(string s)=>Encoding.UTF8.GetBytes(s);
static byte[] Bytes(object o)=>JsonSerializer.SerializeToUtf8Bytes(o);
static void Reject(Action f){try{f();}catch(FormatException){return;}throw new Exception("Expected rejection");}
var codec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")));
var inventoryCodec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")),
    File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"p1-fixture-schema.json")));
var equipRequest=Bytes(new{request_id="00000000-0000-4000-8000-000000000001",session_epoch=1,config_version=1,
    expected_revision=0,payload=new{dragon_id="dragon",gear_id="gear",slot="attack"}});
Reject(()=>codec.FixtureAction("gear.equip","request",equipRequest));
Reject(()=>inventoryCodec.Request("gear.equip",equipRequest));
Reject(()=>inventoryCodec.ValidatePayload("gear.equip",Bytes(new{dragon_id="dragon",gear_id="gear",slot="attack"})));
_=inventoryCodec.FixtureAction("gear.equip","request",equipRequest);
byte[] GearReceipt(object?[] slots)=>Bytes(new{request_id="00000000-0000-4000-8000-000000000001",
    server_time="2026-12-08T00:00:01.000Z",revision=1,status="committed",
    result=new{dragon_id="dragon",gear_ids=slots},ledger_ids=Array.Empty<string>()});
_=inventoryCodec.FixtureAction("gear.equip","response",GearReceipt(new object?[]{"gear",null,null}));
_=inventoryCodec.FixtureAction("gear.unequip","response",GearReceipt(new object?[]{null,null,null}));
foreach(var slots in new[]{Array.Empty<object?>(),new object?[]{"gear",null},
    new object?[]{"gear",null,null,"extra"},new object?[]{"gear",7,null},new object?[]{"gear","",null}})
    Reject(()=>inventoryCodec.FixtureAction("gear.equip","response",GearReceipt(slots)));
Reject(()=>inventoryCodec.FixtureAction("mail.read","request",Bytes(new{})));
var promoted=JsonNode.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"p1-fixture-schema.json")))!;
promoted["production_allowed"]=true;
Reject(()=>new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")),Raw(promoted.ToJsonString())));
Console.WriteLine("PASS explicit inventory candidate schemas, closed gear tuples and unchanged default allowlist");
var localP1Codec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")),allowLocalP1:true);
var buildRequest=Bytes(new{request_id="00000000-0000-4000-8000-000000000002",session_epoch=1,config_version=1,
    expected_revision=0,payload=new{def_id="BLD_005",x=-15,y=-15,rotation=0}});
Reject(()=>codec.Request("building.create",buildRequest));
_=localP1Codec.Request("building.create",buildRequest);
localP1Codec.ValidatePayload("building.create",Bytes(new{def_id="BLD_005",x=-15,y=-15,rotation=0}));
Check(localP1Codec.LocalP1Enabled&&!codec.LocalP1Enabled&&!SliceCodec.Enabled("building.create"),"local instance scope");
var feedRequest=Bytes(new{request_id="00000000-0000-4000-8000-000000000002",session_epoch=1,config_version=1,
    expected_revision=0,payload=new{dragon_id="dragon",food_qty=17}});
Reject(()=>codec.Request("dragon.feed",feedRequest));
_=localP1Codec.Request("dragon.feed",feedRequest);
localP1Codec.ValidatePayload("dragon.feed",Bytes(new{dragon_id="dragon",food_qty=9007199254740991L}));
foreach(long quantity in new[]{0L,-1L,9007199254740992L})
    Reject(()=>localP1Codec.ValidatePayload("dragon.feed",Bytes(new{dragon_id="dragon",food_qty=quantity})));
Reject(()=>localP1Codec.ValidatePayload("dragon.feed_all",Bytes(new{})));
Reject(()=>localP1Codec.Request("gear.equip",equipRequest));
Reject(()=>localP1Codec.ValidatePayload("building.cancel_job",Bytes(new{job_id="job",preview_id="preview"})));
Console.WriteLine("PASS opt-in local post-tutorial shapes and closed unsupported actions");
var hatchCodec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")),
    allowLocalP1:true,allowHatch:true);
var previewEgg=Bytes(new{session_epoch=1,config_version=1,payload=new{egg_id="egg"}});
Reject(()=>localP1Codec.Request("egg.hatch_preview",previewEgg));
_=hatchCodec.Request("egg.hatch_preview",previewEgg);
Reject(()=>hatchCodec.ValidatePayload("egg.hatch_preview",Bytes(new{egg_id="egg"})));
var startEgg=Bytes(new{egg_id="egg",slot_id="nest",preview_id="preview"});
var claimEgg=Bytes(new{job_id="hatch"});
Reject(()=>localP1Codec.ValidatePayload("egg.hatch_start",startEgg));
Reject(()=>localP1Codec.ValidatePayload("egg.hatch_claim",claimEgg));
hatchCodec.ValidatePayload("egg.hatch_start",startEgg);
hatchCodec.ValidatePayload("egg.hatch_claim",claimEgg);
Reject(()=>hatchCodec.ValidatePayload("egg.hatch_start",Bytes(new{egg_id="egg",slot_id="nest"})));
Reject(()=>hatchCodec.ValidatePayload("egg.hatch_claim",Bytes(new{job_id="hatch",destination="active"})));
Reject(()=>hatchCodec.ValidatePayload("battle.resolve",Bytes(new{})));
Console.WriteLine("PASS hatch preview is read-only and hatch mutations require their own descriptor capability");
const string harvestAll="building.collect_all";
var bulkCodec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")),
    allowLocalP1:true,allowCollectAll:true);
byte[] BulkResponse(object[] entries,object[] deltas,string[] ledgers)=>Bytes(new{
    request_id="00000000-0000-4000-8000-000000000002",server_time="2026-12-08T00:00:01.000Z",
    revision=1,status="committed",result=new{entries,wallet_delta=deltas},ledger_ids=ledgers});
var noHarvest=BulkResponse(Array.Empty<object>(),Array.Empty<object>(),Array.Empty<string>());
Reject(()=>localP1Codec.Response(harvestAll,noHarvest));
_=bulkCodec.Response(harvestAll,noHarvest);
var farmYield=new{building_id="farm",resource_id="food",collected=5};
var millYield=new{building_id="mill",resource_id="wood",collected=8};
var pairIds=new[]{"ledger-a","ledger-b"};
_=bulkCodec.Response(harvestAll,BulkResponse(new object[]{farmYield,millYield},
    new object[]{new{resource_id="wood",amount=8},new{resource_id="food",amount=5}},pairIds));
Reject(()=>bulkCodec.Response(harvestAll,BulkResponse(
    new object[]{farmYield,new{building_id="farm2",resource_id="food",collected=SessionBarrier.MaxWireInteger}},
    new object[]{new{resource_id="food",amount=SessionBarrier.MaxWireInteger}},pairIds)));
Console.WriteLine("PASS bulk harvest capability, empty results, multiple resources and total overflow");
// Handshake cannot silently take over or invent a retry identity.
var handshakeLogin=new LocalPasswordAuth.VerifiedLogin("a","local.test.token");
const string handshakeTime="2026-12-08T00:00:01.000Z";
int handshakeCalls=0;
byte[]? firstTakeover=null;
var handshake=new LocalSessionHandshake(codec,handshakeLogin,"test",(endpoint,body,ct)=>{
    handshakeCalls++;
    if(endpoint=="session.bootstrap")return Task.FromResult(SliceCodec.Raw(Bytes(new{status="takeover_required",server_time=handshakeTime,expected_previous_epoch=1})));
    if(firstTakeover==null){firstTakeover=(byte[])body.Clone();throw new HttpRequestException("unknown");}
    Check(firstTakeover.SequenceEqual(body),"same confirmed request bytes");
    var req=SliceCodec.Raw(body);
    return Task.FromResult(SliceCodec.Raw(Bytes(new{status="committed",request_id=req.GetProperty("request_id").GetString(),server_time=handshakeTime,session_epoch=2,config_version=1,revision=10})));
});
var handshakeChallenge=await handshake.Bootstrap();
Check(handshakeChallenge.Checkpoint==null&&handshakeChallenge.ExpectedPreviousEpoch==1&&handshakeCalls==1,"challenge is not binding");
var handshakeConfirmation=handshake.Confirm(handshakeChallenge);
Check(handshakeCalls==1,"confirmation does not send");
try{handshake.Confirm(handshakeChallenge);throw new Exception("duplicate confirmation");}catch(InvalidOperationException){}
try{await handshake.Execute(handshakeConfirmation);throw new Exception("expected unknown");}catch(HttpRequestException){}
var handshakeReceipt=await handshake.Execute(handshakeConfirmation);
Check(handshakeReceipt.Epoch==2&&handshakeReceipt.Revision==10&&handshakeCalls==3,"exact takeover retry");
try{await handshake.Execute(handshakeConfirmation);throw new Exception("reused confirmation");}catch(InvalidOperationException){}
try{await handshake.ReadAfterTakeover(handshakeReceipt);throw new Exception("challenge cannot unlock gameplay");}catch(FormatException){}
using(var vectors=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"wire-vectors.json"))))
{
    foreach(var v in vectors.RootElement.GetProperty("raw").EnumerateArray())
    {
        var bytes=v.TryGetProperty("hex",out var hex)?Convert.FromHexString(hex.GetString()!):Raw(v.GetProperty("raw").GetString()!);
        if(v.GetProperty("accept").GetBoolean())
        {
            var parsed=SliceCodec.Raw(bytes);
            if(v.TryGetProperty("number",out var n))Check(parsed.GetProperty("n").GetInt64()==n.GetInt64(),v.GetProperty("id").GetString()!);
        }
        else Reject(()=>SliceCodec.Raw(bytes));
    }
    foreach(var v in vectors.RootElement.GetProperty("request").EnumerateArray())
    {
        var endpoint=v.GetProperty("endpoint").GetString()!;
        var bytes=Raw(v.GetProperty("raw").GetString()!);
        if(v.GetProperty("accept").GetBoolean())_=codec.Request(endpoint,bytes);
        else Reject(()=>codec.Request(endpoint,bytes));
    }
    Console.WriteLine("PASS 32 shared raw vectors and 6 shared request vectors");
}
var boot="session.bootstrap";
Check(codec.Request(boot,Raw("{\"protocol_version\":1.0,\"app_version\":\"test\"}")).GetProperty("protocol_version").GetInt64()==1,"exact integer normalization");
foreach(var invalid in new[]{
 "{\"protocol_version\":1,\"protocol_version\":1,\"app_version\":\"test\"}",
 "{\"protocol_version\":1,\"\\u0070rotocol_version\":1,\"app_version\":\"test\"}",
 "{\"protocol_version\":1.00000000000000001,\"app_version\":\"test\"}",
 "{\"protocol_version\":9007199254740992,\"app_version\":\"test\"}",
 "{\"protocol_version\":1,\"app_version\":\"\\u0000\"}",
 "{\"protocol_version\":1,\"app_version\":\"\\ud800\"}",
 "{\"protocol_version\":1,\"app_version\":\"test\",\"extra\":false}",
 "{\"protocol_version\":1,\"app_version\":null}"})Reject(()=>codec.Request(boot,Raw(invalid)));
Reject(()=>codec.Request(boot,new byte[]{0xef,0xbb,0xbf,123,125}));
Reject(()=>codec.Request(boot,new byte[]{123,34,0xff,34,58,49,125}));
Reject(()=>codec.ValidatePayload("tutorial.feed",Raw("{\"dragon_id\":\"d\",\"uid\":\"other\"}")));
Reject(()=>codec.ValidatePayload("dragon.feed",Raw("{}")));
codec.ValidatePayload("tutorial.feed",Raw("{\"dragon_id\":\"d\"}"));
var wallet=new[]{"gold","food","wood","stone","crystal","diamond"}.Select(resource_id=>new{resource_id,amount=100,reserved=0}).ToArray();
var tutorial=new {leader=(object?)null,intro_started_at=(string?)null,starter_egg_id=(string?)null,starter_hatch_job_id=(string?)null,starter_dragon_id=(string?)null,starter_farm_id=(string?)null};
var empty=Array.Empty<object>();
const string at="2026-12-08T00:00:00.000Z",server="2026-12-08T00:00:01.000Z";
var snap=new{revision=0,as_of=at,tutorial_completed=Array.Empty<string>(),hq_level=1,wallet,buildings=empty,active_dragons=empty,
 owned_count=0,preserved_count=0,eggs=empty,jobs=empty,quests=empty,tutorial_state=tutorial};
var ready=Bytes(new{status="ready",server_time=server,session_epoch=1,config_version=1,revision=0,snapshot=snap});
var checkpoint=ReadCheckpoint.Accept(codec,"a",boot,ready,1);
Check(checkpoint.Ready&&checkpoint.Revision==0,"bootstrap");
Check(checkpoint.ServerTimeMilliseconds==DateTimeOffset.Parse(server).ToUnixTimeMilliseconds(),"validated envelope clock survives bootstrap");
var changedConfig=JsonNode.Parse(ready)!;changedConfig["config_version"]=2;
Reject(()=>ReadCheckpoint.Accept(codec,"a",boot,Raw(changedConfig.ToJsonString()),1,prior:checkpoint));
var bad=JsonNode.Parse(ready)!;bad["snapshot"]!["wallet"]![0]!["reserved"]=101;
Reject(()=>ReadCheckpoint.Accept(codec,"a",boot,Raw(bad.ToJsonString()),1));
bad=JsonNode.Parse(ready)!;bad["snapshot"]!["owned_count"]=1;
Reject(()=>ReadCheckpoint.Accept(codec,"a",boot,Raw(bad.ToJsonString()),1));
bad=JsonNode.Parse(ready)!;bad["snapshot"]!["tutorial_completed"]=new JsonArray("TUT_002");
Reject(()=>ReadCheckpoint.Accept(codec,"a",boot,Raw(bad.ToJsonString()),1));
var change=new{revision=1,as_of=server,hq_level=1,tutorial_completed=new[]{"TUT_001"},wallet,owned_count=0,preserved_count=0,
 buildings_upsert=empty,buildings_removed=empty,dragons_upsert=empty,dragons_removed=empty,eggs_upsert=empty,eggs_removed=empty,
 jobs_upsert=empty,jobs_removed=empty,quests_upsert=empty,quests_removed=empty,tutorial_state=tutorial};
var delta=Bytes(new{status="delta",server_time=server,session_epoch=1,config_version=1,revision=1,from_revision=0,changes=new[]{change}});
var next=ReadCheckpoint.Accept(codec,"a","session.delta",delta,1,1,checkpoint);
Check(next.Revision==1&&checkpoint.Revision==0,"atomic update");
Reject(()=>ReadCheckpoint.Accept(codec,"b","session.delta",delta,1,1,checkpoint));
Reject(()=>ReadCheckpoint.Accept(codec,"a","session.delta",delta,2,1,checkpoint));
Reject(()=>ReadCheckpoint.Accept(codec,"a","session.delta",delta,1,2,checkpoint));
Reject(()=>ReadCheckpoint.Accept(codec,"a","session.delta",delta,1,1,next));
bad=JsonNode.Parse(delta)!;bad["revision"]=2;
Reject(()=>ReadCheckpoint.Accept(codec,"a","session.delta",Raw(bad.ToJsonString()),1,1,checkpoint));
bad=JsonNode.Parse(delta)!;bad["changes"]![0]!["eggs_removed"]=new JsonArray("nonexistent");
Reject(()=>ReadCheckpoint.Accept(codec,"a","session.delta",Raw(bad.ToJsonString()),1,1,checkpoint));
// A reconnect must not roll back committed progress.
var rollback=JsonNode.Parse(ready)!;
rollback["revision"]=2;rollback["snapshot"]!["revision"]=2;rollback["snapshot"]!["as_of"]=server;
Reject(()=>ReadCheckpoint.Accept(codec,"a",boot,Raw(rollback.ToJsonString()),1,1,next));
rollback["revision"]=1;rollback["snapshot"]!["revision"]=1;
Reject(()=>ReadCheckpoint.Accept(codec,"a",boot,Raw(rollback.ToJsonString()),1,1,next));
var sameRevision=JsonNode.Parse(ready)!;
sameRevision["snapshot"]!["tutorial_completed"]=new JsonArray("TUT_001");
Reject(()=>ReadCheckpoint.Accept(codec,"a",boot,Raw(sameRevision.ToJsonString()),1,1,checkpoint));
var reconnect=Bytes(new{status="ready",server_time=server,session_epoch=1,config_version=1,revision=1,snapshot=next.Snapshot});
Check(ReadCheckpoint.Accept(codec,"a",boot,reconnect,1,1,next).Revision==1,"valid reconnect");
var advancing=JsonNode.Parse(reconnect)!;
advancing["revision"]=2;advancing["snapshot"]!["revision"]=2;
advancing["snapshot"]!["tutorial_completed"]=new JsonArray("TUT_001","TUT_002");
Check(ReadCheckpoint.Accept(codec,"a",boot,Raw(advancing.ToJsonString()),1,1,next).Revision==2,"forward reconnect");
var second=JsonNode.Parse(Bytes(change))!;
second["revision"]=2;second["tutorial_completed"]=new JsonArray();
var restored=JsonNode.Parse(Bytes(change))!;restored["revision"]=3;
var regressing=Bytes(new{status="delta",server_time=server,session_epoch=1,config_version=1,revision=3,from_revision=0,
    changes=new[]{JsonNode.Parse(Bytes(change))!,second,restored}});
Reject(()=>ReadCheckpoint.Accept(codec,"a","session.delta",regressing,1,1,checkpoint));
var emptyStale=Bytes(new{status="delta",server_time=at,session_epoch=1,config_version=1,revision=1,from_revision=1,changes=empty});
Reject(()=>ReadCheckpoint.Accept(codec,"a","session.delta",emptyStale,1,1,next));
var emptyFresh=Bytes(new{status="delta",server_time=server,session_epoch=1,config_version=1,revision=1,from_revision=1,changes=empty});
Check(ReadCheckpoint.Accept(codec,"a","session.delta",emptyFresh,1,1,next).Revision==1,"fresh empty delta");
var laterEmpty=Bytes(new{status="delta",server_time="2026-12-08T00:00:02.000Z",session_epoch=1,config_version=1,revision=1,from_revision=1,changes=empty});
var clockOnly=ReadCheckpoint.Accept(codec,"a","session.delta",laterEmpty,1,1,next);
Check(clockOnly.Snapshot.GetProperty("as_of").GetString()==next.Snapshot.GetProperty("as_of").GetString()&&
    clockOnly.ServerTimeMilliseconds==next.ServerTimeMilliseconds+1000,"empty delta advances server clock without snapshot changes");
Check(TutorialReadView.From(clockOnly).ServerTimeMilliseconds==clockOnly.ServerTimeMilliseconds,"read view retains verified envelope clock");
Check(checkpoint.Revision==0&&next.Snapshot.GetProperty("tutorial_completed").GetArrayLength()==1,"rejected reads are atomic");
// A verified rebind requires a full snapshot and preserves account continuity.
var rebound=JsonNode.Parse(advancing.ToJsonString())!;
rebound["session_epoch"]=2;rebound["config_version"]=2;
var reboundBytes=Raw(rebound.ToJsonString());
var reboundState=ReadCheckpoint.AcceptReboundSnapshot(codec,"a",reboundBytes,2,2,next);
Check(reboundState.Epoch==2&&reboundState.Config==2&&reboundState.Revision==2&&reboundState.Ready,"verified rebind");
Reject(()=>ReadCheckpoint.Accept(codec,"a",boot,reboundBytes,2,2,next));
Reject(()=>ReadCheckpoint.AcceptReboundSnapshot(codec,"b",reboundBytes,2,2,next));
Reject(()=>ReadCheckpoint.AcceptReboundSnapshot(codec,"a",reboundBytes,3,2,next));
Reject(()=>ReadCheckpoint.AcceptReboundSnapshot(codec,"a",reboundBytes,2,3,next));
Reject(()=>ReadCheckpoint.AcceptReboundSnapshot(codec,"a",reboundBytes,1,2,reboundState));
Reject(()=>ReadCheckpoint.AcceptReboundSnapshot(codec,"a",delta,2,2,next));
var reboundOld=JsonNode.Parse(ready)!;
reboundOld["session_epoch"]=2;reboundOld["config_version"]=2;
Reject(()=>ReadCheckpoint.AcceptReboundSnapshot(codec,"a",Raw(reboundOld.ToJsonString()),2,2,next));
reboundOld["revision"]=2;reboundOld["snapshot"]!["revision"]=2;
reboundOld["snapshot"]!["as_of"]=server;
Reject(()=>ReadCheckpoint.AcceptReboundSnapshot(codec,"a",Raw(reboundOld.ToJsonString()),2,2,next));
var olderTime=JsonNode.Parse(rebound.ToJsonString())!;
olderTime["snapshot"]!["as_of"]=at;
Reject(()=>ReadCheckpoint.AcceptReboundSnapshot(codec,"a",Raw(olderTime.ToJsonString()),2,2,next));
var reboundSync=JsonNode.Parse(rebound.ToJsonString())!;
reboundSync["status"]="syncing";reboundSync["retry_after_ms"]=1000;
Check(!ReadCheckpoint.AcceptReboundSnapshot(codec,"a",Raw(reboundSync.ToJsonString()),2,2,next).Ready,"syncing remains blocked");
Check(next.Epoch==1&&next.Config==1&&next.Revision==1,"prior checkpoint unchanged");
// The UI projection is immutable and never grants permission to mutate.
var initialView=TutorialReadView.From(checkpoint);
var updatedView=TutorialReadView.From(next);
Check(initialView.Revision==0&&initialView.CompletedSteps.Count==0&&!initialView.TutorialDone,"initial typed view");
Check(updatedView.Revision==1&&updatedView.CompletedSteps.Single()=="TUT_001"&&updatedView.ServerReady,"typed progress");
Check(updatedView.ResourceById("food").Amount==100&&updatedView.ResourceById("food").Available==100,"absolute wallet");
Check(initialView.TutorialState.Leader==null&&initialView.Jobs.Count==0&&initialView.ActiveDragons.Count==0,"null and empty fields");
Check(initialView.Uid=="a"&&initialView.Epoch==1&&initialView.ConfigVersion==1&&initialView.HqLevel==1,"view identity");
Check(initialView.CompletedSteps.Count==0,"prior view remains unchanged");
try{((IList<TutorialReadView.Resource>)initialView.Wallet)[0]=new("gold",0,0);throw new Exception("mutable wallet");}
catch(NotSupportedException){}
try{_=initialView.ResourceById("unknown");throw new Exception("invented resource");}
catch(InvalidOperationException){}
// A single main-thread coordinator publishes only the newest validated read.
var coordinationStore=new CoordinatorTestStore();
var session=new TutorialClientSession(codec,coordinationStore);
session.InstallVerifiedBinding("a",1,1);
var read1=session.BeginRead("test");
var read2=session.BeginRead("test");
Check(!session.AcceptRead(read1,ready)&&session.View==null&&!session.CanStart,"superseded read");
Check(session.AcceptRead(read2,ready)&&session.CanStart&&session.View!.Revision==0,"published ready");
var rDelta=session.BeginRead("test");
Check(rDelta.Endpoint=="session.delta"&&!session.CanStart,"read blocks new mutation");
var requestCopy=rDelta.CopyRequest();requestCopy[0]=0;
Check(rDelta.CopyRequest()[0]==(byte)'{',"immutable read request");
Check(session.AcceptRead(rDelta,delta)&&session.View!.Revision==1,"published delta");
Check(!session.AcceptRead(rDelta,delta),"single-use callback");
var oldView=session.View;
var invalidRead=session.BeginRead("test");
Check(!session.AcceptRead(invalidRead,Raw("{}"))&&!session.IsSynchronized&&!session.CanStart&&ReferenceEquals(oldView,session.View),"invalid read retains last view but blocks actions");
var afterFailure=session.BeginRead("test",full:true);
Check(session.AcceptRead(afterFailure,reconnect)&&session.CanStart,"recover full snapshot");
Check(session.TryStart("tutorial.feed",Raw("{\"dragon_id\":\"d\"}")),"coordinator persists");
Check(session.TryDispatch(out var dispatch),"coordinator dispatch");
var concurrent=session.BeginRead("test");
Check(session.TransportUnknown(dispatch)&&!session.AcceptRead(concurrent,emptyFresh)&&!session.CanStart,"unknown fences callbacks");
var recoverRead=session.BeginRead("test",full:true);
Check(session.AcceptRead(recoverRead,reconnect)&&session.TryDispatch(out _),"fresh read permits exact retry");
session.InstallVerifiedBinding("a",2,2);
Check(session.View==null&&!session.CanStart,"rebind hides stale view");
var rebindRead=session.BeginRead("test");
Check(rebindRead.Endpoint==boot&&session.AcceptRead(rebindRead,reboundBytes)&&session.View!.Epoch==2,"rebind snapshot");
var staleUid=session.BeginRead("test");
session.SignOut();
Check(session.View==null&&session.Checkpoint==null&&!session.AcceptRead(staleUid,emptyFresh)&&!session.CanStart,"sign-out clears view and callbacks");
session.InstallVerifiedBinding("b",1,1);
Check(session.AcceptRead(session.BeginRead("test"),ready)&&session.View!.Uid=="b"&&session.CanStart&&coordinationStore.Load("a")!=null,"UID isolation");
// Local driver: deterministic network faults and overlapping operations.
var driverStore=new CoordinatorTestStore();
var driverSession=new TutorialClientSession(codec,driverStore);
driverSession.InstallVerifiedBinding("a",1,1);
var readReply=new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
var sendReply=new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
DispatchTicket lastSent=default;
int sent=0;
var driver=new LocalTutorialTransport(driverSession,"a",1,"test",
    (t,ct)=>readReply.Task,(t,ct)=>{lastSent=t;sent++;return sendReply.Task;});
var runningRead=driver.Refresh();
Check(driver.Busy&&(await driver.Submit("region.profile_confirm",Raw("{}"))).Status==LocalTutorialTransport.Outcome.Busy,"single operation");
readReply.SetResult(SliceCodec.Raw(ready));
Check((await runningRead).Status==LocalTutorialTransport.Outcome.Ready&&driverSession.CanStart,"driver ready");
var submitting=driver.Submit("region.profile_confirm",Raw("{}"));
Check(sent==1&&driverStore.Load("a")!=null,"driver persisted before send");
Check((await driver.RetryPending()).Status==LocalTutorialTransport.Outcome.Busy,"no concurrent retry");
sendReply.SetException(new HttpRequestException("synthetic disconnect"));
Check((await submitting).Status==LocalTutorialTransport.Outcome.Unknown&&driverSession.HasPending&&!driverSession.CanStart,"unknown keeps pending");
var originalId=lastSent.Command.RequestId;
Check((await driver.RetryPending()).Status==LocalTutorialTransport.Outcome.NotReady&&sent==1,"fresh read required");
readReply=new(TaskCreationOptions.RunContinuationsAsynchronously);
var recoveryRead=driver.Refresh(full:true);
readReply.SetResult(SliceCodec.Raw(ready));
Check((await recoveryRead).Status==LocalTutorialTransport.Outcome.Ready,"recovery ready");
sendReply=new(TaskCreationOptions.RunContinuationsAsynchronously);
var retrying=driver.RetryPending();
Check(sent==2&&lastSent.Command.RequestId==originalId,"exact retry");
var receiptBytes=Bytes(new{status="committed",request_id=originalId,server_time=server,revision=1,result=new{step_id="TUT_001"},ledger_ids=empty});
sendReply.SetResult(SliceCodec.Raw(receiptBytes));
Check((await retrying).Status==LocalTutorialTransport.Outcome.Terminal&&driverSession.HasPending&&!driverSession.CanStart,"terminal waits for read");
readReply=new(TaskCreationOptions.RunContinuationsAsynchronously);
var settling=driver.Refresh();
readReply.SetResult(SliceCodec.Raw(delta));
Check((await settling).Status==LocalTutorialTransport.Outcome.Ready&&driverSession.CanStart&&driverStore.Load("a")==null,"settled");
using(var cancelled=new CancellationTokenSource()){
    cancelled.Cancel();
    Check((await driver.Submit("region.profile_confirm",Raw("{}"),cancelled.Token)).Status==LocalTutorialTransport.Outcome.Cancelled&&sent==2,"cancel before save");
}
readReply=new(TaskCreationOptions.RunContinuationsAsynchronously);
var staleDriverRead=driver.Refresh();
driverSession.SignOut();
driverSession.InstallVerifiedBinding("b",1,1);
readReply.SetResult(SliceCodec.Raw(emptyFresh));
Check((await staleDriverRead).Status==LocalTutorialTransport.Outcome.Superseded&&driverSession.View==null,"late callback fenced");
Check((await driver.Refresh()).Status==LocalTutorialTransport.Outcome.Superseded,"old login cannot read new UID");
driverSession.InstallVerifiedBinding("a",1,1);
Check((await driver.Refresh()).Status==LocalTutorialTransport.Outcome.Superseded,"old driver cannot revive after same UID and epoch rebind");
// Transport smoke via a real ephemeral loopback listener, not Supabase.
var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();
var port=((IPEndPoint)listener.LocalEndpoint).Port;
var serve=Task.Run(async()=>{
 using var socket=await listener.AcceptTcpClientAsync();
 using var stream=socket.GetStream();
 using var reader=new StreamReader(stream,Encoding.UTF8,false,1024,true);
 var first=await reader.ReadLineAsync();
 Check(first=="POST /session.bootstrap HTTP/1.1","route");
 string? line;bool bearer=false;int len=0;
 while(!string.IsNullOrEmpty(line=await reader.ReadLineAsync())){
  if(line.Equals("Authorization: Bearer local.test.token",StringComparison.OrdinalIgnoreCase))bearer=true;
  if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))len=int.Parse(line.Split(':')[1]);
 }
 Check(bearer&&len>0,"request headers");
 var body=new char[len];await reader.ReadBlockAsync(body,0,len);
 codec.Request(boot,Raw(new string(body)));
 await stream.WriteAsync(Raw("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: "+ready.Length+"\r\nConnection: close\r\n\r\n"));
 await stream.WriteAsync(ready);
});
try{
 using var http=new LocalSliceHttp(new Uri("http://127.0.0.1:"+port+"/"),codec);
 var response=await http.Send(boot,Raw("{\"protocol_version\":1,\"app_version\":\"test\"}"),"local.test.token");
 Check(response.GetProperty("status").GetString()=="ready","HTTP");
 await serve;
}finally{listener.Stop();}
Console.WriteLine("PASS slice codec, strict raw JSON, snapshot/delta atomic guards and loopback HTTP");

// Constructor boundary: refuse remote hosts, non-Auth paths, and secret keys.
// Actual login is covered by TutorialE2E against pinned local Auth.
static void RejectAuth(Uri uri,string key){
    try{using var a=new LocalPasswordAuth(uri,key);}
    catch(ArgumentException){return;}
    throw new Exception("Unsafe Auth configuration accepted");
}
RejectAuth(new Uri("https://example.invalid/auth/v1"),"sb_publishable_test");
RejectAuth(new Uri("http://127.0.0.1:54321/other"),"sb_publishable_test");
RejectAuth(new Uri("http://127.0.0.1:54321/auth/v1?x=1"),"sb_publishable_test");
RejectAuth(new Uri("http://127.0.0.1:54321/auth/v1"),"sb_secret_test");
RejectAuth(new Uri("http://127.0.0.1:54321/auth/v1"),"e30.eyJyb2xlIjoic2VydmljZV9yb2xlIn0.fake");
using(var auth=new LocalPasswordAuth(new Uri("http://127.0.0.1:54321/auth/v1"),"sb_publishable_test")){
    try{await auth.Login("real@example.com","password");throw new Exception("Non-fixture account accepted");}
    catch(ArgumentException){}
}
Console.WriteLine("PASS local Auth configuration guards");

sealed class CoordinatorTestStore:IPendingCommandStore
{
    readonly Dictionary<string,PendingCommand> rows=new();
    public PendingCommand Load(string uid)=>rows.TryGetValue(uid,out var command)?command:null!;
    public void Save(PendingCommand command)=>rows.Add(command.Uid,command);
    public void Delete(string uid,string requestId)
    {
        if(!rows.TryGetValue(uid,out var command)||command.RequestId!=requestId)throw new InvalidOperationException();
        rows.Remove(uid);
    }
}
