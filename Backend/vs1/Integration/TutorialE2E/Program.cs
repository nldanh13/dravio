using System.Net;
using System.Security.Cryptography;
using WingsToLight.Integration.PendingStorage;
using System.Text.Json;
using WingsToLight.Core.Network;
using WingsToLight.Integration.SliceWire;

// Disposable integration harness. Synthetic credentials arrive via stdin;
// C# obtains and verifies tokens from real local Auth. No token persistence.
// Actual encrypted envelope; key and atomic blob interfaces use ephemeral test doubles.
try
{
    if(args.Length==1&&args[0]=="--feed-process-probe")await FeedProcessProbe.Child(await ReadInput());
    else if(args.Length==1&&args[0]=="--battle-fixture")await BattleFixtureProbe.Run(await ReadInput());
    else if(args.Length==1&&args[0]=="--p1-fixture")await P1FixtureProbe.Run(await ReadInput(),gearOnly:false);
    else if(args.Length==1&&args[0]=="--p1-gear-fixture")await P1FixtureProbe.Run(await ReadInput(),gearOnly:true);
    else await Run(args);
}
catch(Exception e)
{
    // Deliberately omit message, stack, response body and credentials.
    Console.Error.WriteLine(e is ManualCareProbe.Failure careFailure
        ? "Manual care E2E failed: "+careFailure.Stage
        : "Tutorial E2E failed: "+e.GetType().Name);
    Environment.ExitCode=1;
}
static void Check(bool condition,string stage)
{
    if(!condition)throw new InvalidOperationException(stage);
}
static byte[] Bytes(object o)=>JsonSerializer.SerializeToUtf8Bytes(o);
static byte[] Raw(JsonElement e)=>JsonSerializer.SerializeToUtf8Bytes(e);
static string Text(JsonElement e,string key)=>e.GetProperty(key).GetString()!;
static long Number(JsonElement e,string key)=>e.GetProperty(key).GetInt64();
static int Steps(ReadCheckpoint c)=>TutorialReadView.From(c).CompletedSteps.Count;
static long Food(ReadCheckpoint c)=>TutorialReadView.From(c).ResourceById("food").Amount;
static async Task ExpectStatus(Func<Task<JsonElement>> send,HttpStatusCode status)
{
    try { await send(); }
    catch(HttpRequestException e) when(e.StatusCode==status){return;}
    throw new InvalidOperationException("Expected transport denial");
}
static async Task<JsonElement> ReadInput()
{
    using var stdin=Console.OpenStandardInput();
    using var memory=new MemoryStream();
    var buf=new byte[4096];
    int n;
    try{
        while((n=await stdin.ReadAsync(buf.AsMemory()))!=0){
            Check(memory.Length+n<=65536,"input bound");memory.Write(buf,0,n);
        }
        var raw=memory.ToArray();
        try{return SliceCodec.Raw(raw);}
        finally{System.Security.Cryptography.CryptographicOperations.ZeroMemory(raw);}
    }finally{
        System.Security.Cryptography.CryptographicOperations.ZeroMemory(buf);
        if(memory.TryGetBuffer(out var data))System.Security.Cryptography.CryptographicOperations.ZeroMemory(data.AsSpan());
    }
}
static async Task Run(string[] arguments)
{
    bool editor=arguments.Length==1&&arguments[0]=="--editor-bridge";
    bool care=arguments.Length==1&&arguments[0]=="--care-fixture";
    Check(editor||care||arguments.Length==0,"mode");
    var input=await ReadInput();
    if(editor){
        Check(Text(input,"scope")=="disposable_editor_only"&&Text(input,"approved_name")=="Moc Long"&&
            Number(input,"protocol_version")==1&&Number(input,"config_version")==1,"descriptor");
    }
    bool collectAll=false;
    if(editor&&input.TryGetProperty("collect_all",out var capability))
    {
        Check(capability.ValueKind==JsonValueKind.True,"collect_all descriptor");
        collectAll=true;
    }
    var codec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")),
        allowLocalP1:editor||care,allowCollectAll:collectAll);
    using var http=new LocalSliceHttp(new Uri(Text(input,editor?"api_base":"origin")),codec);
    using var auth=new LocalPasswordAuth(new Uri(Text(input,"auth_base")),Text(input,"auth_public_key"));
    var email=Text(input,"email");var password=Text(input,"password");
    var login=await auth.Login(email,password);
    var token=login.AccessToken;var uid=login.Uid;
    if(!editor)Check(uid==Text(input,"uid"),"verified uid");
    using var key=new EphemeralKey(uid);
    var blobs=new CiphertextFixture();
    var store=new EncryptedPendingStore(key,blobs,codec);
    var gate=new TutorialClientSession(codec,store);
    var boot=Bytes(new{protocol_version=1,app_version="csharp-local-test"});
    var first=await http.Send("session.bootstrap",boot,token);
    Check(Text(first,"status")=="ready","bootstrap");
    var epoch=Number(first,"session_epoch");Check(epoch==1,"initial epoch");
    gate.InstallVerifiedBinding(uid,epoch,1);
    Check(gate.AcceptRead(gate.BeginRead("csharp-local-test"),Raw(first))&&gate.CanStart,"initial ready");
    var transport=new LocalTutorialTransport(gate,http,login,epoch,"csharp-local-test");
    var state=gate.Checkpoint!;
    var initial=editor?Food(state):Number(input,"initial_food");Check(Food(state)==initial&&Steps(state)==0&&state.Revision==0,"fresh initial state");
    int retries=0;
    async Task Refresh()
    {
        Check((await transport.Refresh()).Status==LocalTutorialTransport.Outcome.Ready,"read rejected");
        state=gate.Checkpoint!;
    }
    DispatchTicket Start(string endpoint,object payload)
    {
        var bytes=Bytes(payload);codec.ValidatePayload(endpoint,bytes);
        Check(gate.TryStart(endpoint,bytes),"persist "+endpoint);
        Check(blobs.Count==1,"encrypted pending exists before dispatch");
        Check(gate.TryDispatch(out var ticket),"dispatch "+endpoint);
        return ticket;
    }
    async Task<JsonElement> Step(string endpoint,object payload,int expectedStep)
    {
        var submitted=await transport.Submit(endpoint,Bytes(payload));
        Check(submitted.Status==LocalTutorialTransport.Outcome.Terminal&&submitted.Receipt.HasValue,"terminal "+endpoint);
        var receipt=submitted.Receipt!.Value;
        Check(Text(receipt,"status")=="committed","commit "+endpoint);
        var pending=store.Load(uid);
        Check(pending!=null&&blobs.Count==1&&gate.HasPending&&!gate.CanStart,"pending before reconciliation");
        // Deliberate duplicate in the harness only; driver never auto-retries.
        var replay=await http.Send(endpoint,Bytes(new{request_id=pending.RequestId,session_epoch=epoch,
            config_version=pending.ConfigVersion,expected_revision=pending.ExpectedRevision,payload=SliceCodec.Raw(pending.CopyPayload())}),token);
        Check(receipt.GetRawText()==replay.GetRawText(),"exact receipt "+endpoint);retries++;
        await Refresh();
        Check(Steps(state)==expectedStep&&gate.CanStart&&!gate.HasPending&&blobs.Count==0,"reconcile "+endpoint);
        return receipt.GetProperty("result");
    }
    await Step("region.profile_confirm",new{},1);
    await Task.Delay(3100);
    await Step("intro.complete_or_skip",new{mode="skip"},2);
    await Step("leader.create",new{name="Moc Long",template="m"},3);
    var egg=await Step("tutorial.find_egg",new{},4);
    var hatch=await Step("tutorial.place_egg",new{egg_id=Text(egg,"egg_id"),nest_id="tutorial-2"},5);
    var hatchingView=TutorialReadView.From(state);
    Check(hatchingView.Jobs.Count==1&&hatchingView.Jobs[0].Id==Text(hatch,"job_id")&&
        hatchingView.Jobs[0].Kind=="hatch"&&hatchingView.Jobs[0].EndAt.HasValue&&
        hatchingView.ActiveDragons.Count==0,"typed hatch job");
    await Task.Delay(7100);
    var born=await Step("tutorial.hatch_complete",new{job_id=Text(hatch,"job_id")},6);
    string dragon=Text(born,"dragon_id");
    await Step("tutorial.dragon_seen",new{dragon_id=dragon},7);
    var farm=await Step("tutorial.build_farm",new{},8);
    string farmId=Text(farm,"building_id");
    await Step("building.collect",new{building_id=farmId},9);
    Check(Food(state)==initial+200,"harvest");
    // Simulated lost acknowledgement after a real server commit. The pending
    // command survives a fresh SessionBarrier instance; do not create new ID.
    var feeding=Start("tutorial.feed",new{dragon_id=dragon});
    // CI exercises actual transport process termination. Editor mode retains
    // its original direct harness; no credentials or keys written to disk.
    var lost=editor?await http.SendMutation(feeding,token):
        await FeedProcessProbe.Send(Text(input,"origin"),uid,token,epoch,state.Config,
            key,blobs,codec,terminateAfterCommit:true);
    Check(Text(lost,"status")=="committed","feed committed");
    Check(gate.TransportUnknown(feeding)&&store.Load(uid)!=null,"unknown retained");
    var oldToken=token;
    var secondLogin=await auth.Login(email,password);
    Check(secondLogin.Uid==uid&&secondLogin.AccessToken!=token,"second verified login");
    token=secondLogin.AccessToken;
    var handshake=new LocalSessionHandshake(codec,http,secondLogin,"csharp-local-test");
    var challenge=await handshake.Bootstrap();
    Check(challenge.Checkpoint==null&&challenge.ExpectedPreviousEpoch==epoch,"explicit challenge");
    var confirmation=handshake.Confirm(challenge);
    var replaced=await handshake.Execute(confirmation);
    epoch=replaced.Epoch;Check(epoch==2,"epoch advanced");
    var takeoverRetry=await http.Send("session.takeover",(byte[])confirmation.Request.Clone(),token);
    Check(Text(takeoverRetry,"status")=="committed"&&Text(takeoverRetry,"request_id")==confirmation.RequestId&&
        Number(takeoverRetry,"session_epoch")==epoch&&Number(takeoverRetry,"revision")==replaced.Revision,"takeover replay");
    var verifiedResume=await handshake.ReadAfterTakeover(replaced);
    Check(verifiedResume.Ready&&Steps(verifiedResume)==10&&Food(verifiedResume)==initial+150,"verified resume before binding");
    await ExpectStatus(()=>http.Send("session.delta",Bytes(new{session_epoch=1,config_version=1,since_revision=state.Revision}),oldToken),HttpStatusCode.Conflict);
    // Reconstruct from ciphertext, not from an object held by the old gate.
    const string slot="pending-command-v1";
    var sealedFeed=blobs.Read(uid,slot)??throw new InvalidOperationException("Missing encrypted feed");
    var damaged=(byte[])sealedFeed.Clone();damaged[^1]^=1;
    Check(blobs.TryDelete(uid,slot,sealedFeed)&&blobs.TryCreate(uid,slot,damaged),"fixture tamper");
    var blocked=new SessionBarrier(new EncryptedPendingStore(key,blobs,codec));
    var blockedStamp=blocked.InstallVerifiedBinding(uid,epoch);
    Check(blocked.StorageBlocked&&!blocked.CanStart&&!blocked.TryDispatch(out _),"tampered pending blocks writes");
    Check(blobs.TryDelete(uid,slot,damaged)&&blobs.TryCreate(uid,slot,sealedFeed),"restore test ciphertext");
    key.Available=false;
    blocked=new SessionBarrier(new EncryptedPendingStore(key,blobs,codec));
    blockedStamp=blocked.InstallVerifiedBinding(uid,epoch);
    Check(blocked.StorageBlocked&&!blocked.CanStart&&!blocked.TryDispatch(out _),"missing key blocks writes");
    key.Available=true;
    store=new EncryptedPendingStore(key,blobs,codec);
    gate=new TutorialClientSession(codec,store,state);
    gate.InstallVerifiedBinding(uid,epoch,1);
    transport=new LocalTutorialTransport(gate,http,secondLogin,epoch,"csharp-local-test");
    Check(gate.HasPending&&!gate.CanStart,"restart retained pending");
    var resumeRead=gate.BeginRead("csharp-local-test");
    var resume=await http.Send(resumeRead.Endpoint,resumeRead.CopyRequest(),token);
    Check(gate.AcceptRead(resumeRead,Raw(resume)),"restart read");
    state=gate.Checkpoint!;
    Check(Food(state)==initial+150&&Steps(state)==10,"committed before retry");
    Check(gate.TryDispatch(out var retry),"retry after takeover");
    Check(!ReferenceEquals(retry.Command,feeding.Command)&&retry.Command.RequestId==feeding.Command.RequestId&&retry.Command.ConfigVersion==feeding.Command.ConfigVersion&&
        retry.Command.ExpectedRevision==feeding.Command.ExpectedRevision&&retry.Command.CopyPayload().SequenceEqual(feeding.Command.CopyPayload()),"identity unchanged");
    var recovered=editor?await http.SendMutation(retry,token):
        await FeedProcessProbe.Send(Text(input,"origin"),uid,token,epoch,state.Config,
            key,blobs,codec,terminateAfterCommit:false);
    Check(lost.GetRawText()==recovered.GetRawText(),"same feed receipt");retries++;
    Check(gate.AcceptTerminal(retry,Raw(recovered)),"recovered receipt");
    await Refresh();
    Check(gate.CanStart&&Food(state)==initial+150&&blobs.Count==0,"no double debit and encrypted pending deleted");
    await Step("tutorial.complete",new{},11);
    var finalView=TutorialReadView.From(state);
    var roster=finalView.ActiveDragons;
    Check(roster.Count==1&&roster[0].Id==dragon&&roster[0].Level==2&&roster[0].Age=="baby","typed founder");
    Check(finalView.Buildings.Count(b=>b.DefinitionId=="BLD_004")==1,"one farm");
    Check(finalView.TutorialDone&&finalView.OwnedCount==1&&finalView.PreservedCount==0&&
        finalView.TutorialState.StarterDragonId==dragon&&finalView.TutorialState.StarterFarmId==farmId&&
        finalView.TutorialState.Leader?.Name=="Moc Long","typed tutorial state");
    Check(hatchingView.ActiveDragons.Count==0&&hatchingView.Jobs.Count==1,"old view unchanged");
    Check(retries==11&&Food(state)==initial+150&&Steps(state)==11,"final");
    if(editor||care)
    {
        var deadline=System.Diagnostics.Stopwatch.StartNew();
        while(TutorialReadView.From(state).Buildings.Single(b=>b.Id==farmId).BufferAmount==0)
        {
            Check(deadline.Elapsed<TimeSpan.FromSeconds(45),"farm produced food after tutorial");
            await Task.Delay(1000);
            await Refresh();
        }
        long before=Food(state);
        var harvest=await Step("building.collect",new{building_id=farmId},11);
        long collected=Number(harvest.GetProperty("entries")[0],"collected");
        Check(collected>0&&Food(state)==before+collected,"post-tutorial harvest reconciles with wallet");
        async Task<JsonElement> Place(string definition,int coordinate)
        {
            string id=Guid.NewGuid().ToString("D");
            var raw=Bytes(new{request_id=id,session_epoch=epoch,config_version=state.Config,expected_revision=state.Revision,
                payload=new{def_id=definition,x=coordinate,y=coordinate,rotation=0}});
            var receipt=await http.SendBuildFixture(raw,token);
            Check(Text(receipt,"request_id")==id,"build receipt identity");
            await Refresh();
            return receipt;
        }
        var built=(await Place("BLD_005",-15)).GetProperty("result");
        Check(state.Snapshot.GetProperty("jobs").EnumerateArray().Any(j=>
            Text(j,"job_id")==Text(built.GetProperty("job"),"job_id")),"construction visible after refresh");
        var outside=await Place("BLD_006",15);
        Check(Text(outside,"error_code")=="CELL_OCCUPIED","locked land rejected");
        var earned=TutorialReadView.From(state).Quests.First(q=>q.Id=="QST_021"&&q.Claimable);
        var claim=Bytes(new{request_id=Guid.NewGuid().ToString("D"),session_epoch=epoch,config_version=state.Config,
            expected_revision=state.Revision,payload=new{quest_id=earned.Id,period_id=earned.PeriodId}});
        var reward=await http.SendQuestFixture(claim,token);
        Check(Text(reward,"status")=="committed","earned quest receipt");
        Check((await http.SendQuestFixture(claim,token)).GetRawText()==reward.GetRawText(),"quest exact replay");
        await Refresh();
        Check(TutorialReadView.From(state).Quests.Single(q=>q.Id==earned.Id).Claimed,"quest recorded in delta");
        Console.WriteLine(JsonSerializer.Serialize(new{post_tutorial_harvest=collected,construction_job=Text(built.GetProperty("job"),"job_id"),
            outside_error=Text(outside,"error_code")}));
    }
    if(collectAll)
    {
        // Wait for actual production rather than inventing a quantity or sending
        // a client time. A transport loss still requires retrying the sealed ID.
        var deadline=System.Diagnostics.Stopwatch.StartNew();
        while(TutorialReadView.From(state).Buildings.Single(b=>b.Id==farmId).BufferAmount==0)
        {
            Check(deadline.Elapsed<TimeSpan.FromSeconds(45),"bulk harvest readiness");
            await Task.Delay(1000);
            await Refresh();
        }
        var before=TutorialReadView.From(state);
        var bulk=Start("building.collect_all",new{});
        Check(bulk.Command.ExpectedRevision==before.Revision,"bulk harvest revision");
        var committed=await http.SendMutation(bulk,token);
        Check(Text(committed,"status")=="committed","bulk harvest commit");
        Check(gate.TransportUnknown(bulk)&&gate.HasPending&&!gate.CanStart,"bulk reply withheld");
        await Refresh();
        Check(gate.HasPending&&!gate.CanStart,"bulk commit read does not resolve missing receipt");
        var after=TutorialReadView.From(state);
        var retryBulk=await transport.RetryPending();
        Check(retryBulk.Status==LocalTutorialTransport.Outcome.Terminal&&
            retryBulk.Receipt?.GetRawText()==committed.GetRawText(),"bulk exact receipt replay");
        await Refresh();
        var result=committed.GetProperty("result");
        Check(result.GetProperty("entries").EnumerateArray().Any(e=>Text(e,"building_id")==farmId&&
            Text(e,"resource_id")=="food"&&Number(e,"collected")>0),"bulk starter farm");
        foreach(var row in before.Wallet)
        {
            long earned=result.GetProperty("entries").EnumerateArray().Where(e=>Text(e,"resource_id")==row.Id)
                .Sum(e=>Number(e,"collected"));
            Check(after.ResourceById(row.Id).Amount==row.Amount+earned&&
                TutorialReadView.From(state).ResourceById(row.Id).Amount==row.Amount+earned,"bulk harvest credited once");
        }
        Check(gate.CanStart&&!gate.HasPending&&blobs.Count==0,"bulk recovery complete");
        Console.WriteLine(JsonSerializer.Serialize(new{collect_all=true,exact_replay=true,
            producers=result.GetProperty("entries").GetArrayLength()}));
    }
    object? careResult=null;
    if(care)
    {
        var completed=await ManualCareProbe.Run(http,Text(input,"origin"),codec,secondLogin,
            ()=>auth.Login(email,password),state,key,blobs,dragon,feeding.Command,lost);
        state=completed.Checkpoint;epoch=completed.Epoch;careResult=completed.Summary;
    }
    Console.WriteLine(JsonSerializer.Serialize(new{status="PASS",csharp_tutorial=new{steps=11,exact_retries=retries,epoch,
        food=Food(state),level=TutorialReadView.From(state).ActiveDragons.Single(d=>d.Id==dragon).Level,age="baby",revision=state.Revision,unknown_commit_recovered=true,rebound_checkpoint_verified=true,encrypted_pending_recovered=true,typed_read_view_verified=true,client_coordinator_verified=true,local_transport_driver_verified=true,feed_transport_process_recovered=!editor,tamper_blocked=true,missing_key_blocked=true,old_session_denied=true,csharp_password_auth=true,editor_bridge=editor},care=careResult,
        limits="Disposable backend + .NET 8; CI terminates a feed transport child; parent retains key/ciphertext/auth and prior read; not whole-app restart, durable storage or game client"}));
}
// Ephemeral fixture only. Never use as a platform keystore.
sealed class EphemeralKey:IAccountPendingKey,IDisposable
{
    readonly string uid;
    readonly byte[] key=RandomNumberGenerator.GetBytes(32);
    public bool Available=true;
    public EphemeralKey(string uid){this.uid=uid;}
    public byte[] CopyExistingKey(string account)=>
        Available&&account==uid?(byte[])key.Clone():throw new CryptographicException("Test key unavailable");
    public void Dispose(){Available=false;CryptographicOperations.ZeroMemory(key);}
}
// Atomic operations on a single-threaded test double. Holds ciphertext only.
sealed class CiphertextFixture:IAtomicPendingBlobStore
{
    readonly Dictionary<(string,string),byte[]> rows=new();
    public int Count=>rows.Count;
    public byte[]? Read(string uid,string slot)=>rows.TryGetValue((uid,slot),out var value)?(byte[])value.Clone():null;
    public bool TryCreate(string uid,string slot,byte[] ciphertext)=>rows.TryAdd((uid,slot),(byte[])ciphertext.Clone());
    public bool TryDelete(string uid,string slot,byte[] expectedCiphertext)=>
        rows.TryGetValue((uid,slot),out var value)&&value.SequenceEqual(expectedCiphertext)&&rows.Remove((uid,slot));
}
