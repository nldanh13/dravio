using System.Net;
using System.Text.Json;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

// Disposable integration harness. Synthetic credentials arrive via stdin;
// C# obtains and verifies tokens from real local Auth. No token persistence.
// The store is a test double, not secure storage.
try { await Run(args); }
catch(Exception e)
{
    // Deliberately omit message, stack, response body and credentials.
    Console.Error.WriteLine("Tutorial E2E failed: "+e.GetType().Name);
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
static int Steps(ReadCheckpoint c)=>c.Snapshot.GetProperty("tutorial_completed").GetArrayLength();
static long Food(ReadCheckpoint c)=>Number(c.Snapshot.GetProperty("wallet").EnumerateArray().Single(x=>Text(x,"resource_id")=="food"),"amount");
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
    Check(editor||arguments.Length==0,"mode");
    var input=await ReadInput();
    if(editor){
        Check(Text(input,"scope")=="disposable_editor_only"&&Text(input,"approved_name")=="Moc Long"&&
            Number(input,"protocol_version")==1&&Number(input,"config_version")==1,"descriptor");
    }
    var codec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")));
    using var http=new LocalSliceHttp(new Uri(Text(input,editor?"api_base":"origin")),codec);
    using var auth=new LocalPasswordAuth(new Uri(Text(input,"auth_base")),Text(input,"auth_public_key"));
    var email=Text(input,"email");var password=Text(input,"password");
    var login=await auth.Login(email,password);
    var token=login.AccessToken;var uid=login.Uid;
    if(!editor)Check(uid==Text(input,"uid"),"verified uid");
    var store=new TestStore();var gate=new SessionBarrier(store);
    var boot=Bytes(new{protocol_version=1,app_version="csharp-local-test"});
    var first=await http.Send("session.bootstrap",boot,token);
    Check(Text(first,"status")=="ready","bootstrap");
    var epoch=Number(first,"session_epoch");Check(epoch==1,"initial epoch");
    var stamp=gate.InstallVerifiedBinding(uid,epoch);
    var state=ReadCheckpoint.Accept(codec,uid,"session.bootstrap",Raw(first),epoch,1);
    Check(gate.AcceptRead(stamp,state.Config,state.Revision,state.Ready)&&gate.CanStart,"initial ready");
    var initial=editor?Food(state):Number(input,"initial_food");Check(Food(state)==initial&&Steps(state)==0&&state.Revision==0,"fresh initial state");
    int retries=0;
    async Task Refresh()
    {
        var readStamp=gate.Stamp;
        var result=await http.Send("session.delta",Bytes(new{session_epoch=epoch,config_version=state.Config,since_revision=state.Revision}),token);
        var next=ReadCheckpoint.Accept(codec,uid,"session.delta",Raw(result),epoch,state.Config,state);
        Check(gate.IsCurrent(readStamp),"stale read");
        Check(gate.AcceptRead(readStamp,next.Config,next.Revision,next.Ready),"read rejected");
        state=next;
    }
    DispatchTicket Start(string endpoint,object payload)
    {
        var bytes=Bytes(payload);codec.ValidatePayload(endpoint,bytes);
        Check(gate.TryStart(endpoint,bytes),"persist "+endpoint);
        Check(gate.TryDispatch(out var ticket),"dispatch "+endpoint);
        return ticket;
    }
    async Task<JsonElement> Step(string endpoint,object payload,int expectedStep)
    {
        var ticket=Start(endpoint,payload);
        var receipt=await http.SendMutation(ticket,token);
        Check(Text(receipt,"status")=="committed","commit "+endpoint);
        var replay=await http.SendMutation(ticket,token);
        Check(receipt.GetRawText()==replay.GetRawText(),"exact receipt "+endpoint);retries++;
        Check(gate.AcceptTerminal(ticket,Text(receipt,"request_id"),Number(receipt,"revision")),"terminal");
        await Refresh();
        Check(Steps(state)==expectedStep&&gate.CanStart&&!gate.HasPending,"reconcile "+endpoint);
        return receipt.GetProperty("result");
    }
    await Step("region.profile_confirm",new{},1);
    await Task.Delay(3100);
    await Step("intro.complete_or_skip",new{mode="skip"},2);
    await Step("leader.create",new{name="Moc Long",template="m"},3);
    var egg=await Step("tutorial.find_egg",new{},4);
    var hatch=await Step("tutorial.place_egg",new{egg_id=Text(egg,"egg_id"),nest_id="tutorial-2"},5);
    Check(state.Snapshot.GetProperty("jobs").GetArrayLength()==1&&state.Snapshot.GetProperty("active_dragons").GetArrayLength()==0,"started job");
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
    var lost=await http.SendMutation(feeding,token);
    Check(Text(lost,"status")=="committed","feed committed");
    Check(gate.TransportUnknown(feeding)&&store.Load(uid)!=null,"unknown retained");
    var oldToken=token;
    var secondLogin=await auth.Login(email,password);
    Check(secondLogin.Uid==uid&&secondLogin.AccessToken!=token,"second verified login");
    token=secondLogin.AccessToken;
    var challenge=await http.Send("session.bootstrap",boot,token);
    Check(Text(challenge,"status")=="takeover_required"&&!challenge.TryGetProperty("snapshot",out _),"explicit challenge");
    var takeover=Bytes(new{protocol_version=1,request_id=Guid.NewGuid().ToString("D"),expected_previous_epoch=epoch,confirm=true});
    var replaced=await http.Send("session.takeover",takeover,token);
    Check(Text(replaced,"status")=="committed","takeover");
    epoch=Number(replaced,"session_epoch");Check(epoch==2,"epoch advanced");
    var takeoverRetry=await http.Send("session.takeover",takeover,token);
    Check(takeoverRetry.GetRawText()==replaced.GetRawText(),"takeover replay");
    await ExpectStatus(()=>http.Send("session.delta",Bytes(new{session_epoch=1,config_version=1,since_revision=state.Revision}),oldToken),HttpStatusCode.Conflict);
    gate=new SessionBarrier(store);
    stamp=gate.InstallVerifiedBinding(uid,epoch);
    Check(gate.HasPending&&!gate.CanStart,"restart retained pending");
    var resume=await http.Send("session.bootstrap",boot,token);
    // Reconstructed barrier with prior read model still in memory: verify continuity
    // across the explicit takeover instead of dropping the prior account baseline.
    state=ReadCheckpoint.AcceptReboundSnapshot(codec,uid,Raw(resume),epoch,1,state);
    Check(gate.AcceptRead(stamp,state.Config,state.Revision,state.Ready),"restart read");
    Check(Food(state)==initial+150&&Steps(state)==10,"committed before retry");
    Check(gate.TryDispatch(out var retry),"retry after takeover");
    Check(retry.Command.RequestId==feeding.Command.RequestId&&retry.Command.ConfigVersion==feeding.Command.ConfigVersion&&
        retry.Command.ExpectedRevision==feeding.Command.ExpectedRevision&&retry.Command.CopyPayload().SequenceEqual(feeding.Command.CopyPayload()),"identity unchanged");
    var recovered=await http.SendMutation(retry,token);
    Check(lost.GetRawText()==recovered.GetRawText(),"same feed receipt");retries++;
    Check(gate.AcceptTerminal(retry,Text(recovered,"request_id"),Number(recovered,"revision")),"recovered receipt");
    await Refresh();
    Check(gate.CanStart&&Food(state)==initial+150,"no double debit");
    await Step("tutorial.complete",new{},11);
    var roster=state.Snapshot.GetProperty("active_dragons");
    Check(roster.GetArrayLength()==1&&Text(roster[0],"dragon_id")==dragon&&Number(roster[0],"level")==2&&Text(roster[0],"age")=="baby","founder");
    Check(state.Snapshot.GetProperty("buildings").EnumerateArray().Count(b=>Text(b,"def_id")=="BLD_004")==1,"one farm");
    Check(retries==11&&Food(state)==initial+150&&Steps(state)==11,"final");
    Console.WriteLine(JsonSerializer.Serialize(new{status="PASS",csharp_tutorial=new{steps=11,exact_retries=retries,epoch,
        food=Food(state),level=2,age="baby",revision=state.Revision,unknown_commit_recovered=true,rebound_checkpoint_verified=true,old_session_denied=true,csharp_password_auth=true,editor_bridge=editor},
        limits="Disposable backend + .NET 8; in-process test store and reconstructed barrier, not process/device restart or Unity"}));
}
sealed class TestStore:IPendingCommandStore
{
    readonly Dictionary<string,PendingCommand> rows=new(StringComparer.Ordinal);
    public PendingCommand Load(string uid)=>rows.TryGetValue(uid,out var value)?value:null!;
    public void Save(PendingCommand value)=>rows.Add(value.Uid,value);
    public void Delete(string uid,string requestId)
    {
        if(!rows.TryGetValue(uid,out var v)||v.RequestId!=requestId)throw new InvalidOperationException("Wrong pending identity");
        rows.Remove(uid);
    }
}
