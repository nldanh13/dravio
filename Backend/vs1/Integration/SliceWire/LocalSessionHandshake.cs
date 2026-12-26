using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WingsToLight.Core.Network;

namespace WingsToLight.Integration.SliceWire;

// Local review only. A login is verified by Auth; a game binding additionally
// requires a validated bootstrap. A takeover challenge is never a binding.
// One handshake instance per verified login; caller serializes lifecycle.
public sealed class LocalSessionHandshake
{
    public sealed class Probe
    {
        internal LocalSessionHandshake Owner {get;}
        public ReadCheckpoint? Checkpoint {get;}
        public long? ExpectedPreviousEpoch {get;}
        public string? ErrorCode {get;}
        internal Probe(LocalSessionHandshake owner,ReadCheckpoint? checkpoint,long? previous,string? error)
        {Owner=owner;Checkpoint=checkpoint;ExpectedPreviousEpoch=previous;ErrorCode=error;}
    }
    public sealed class Confirmation
    {
        internal LocalSessionHandshake Owner {get;}
        internal byte[] Request {get;}
        public string RequestId {get;}
        public long PreviousEpoch {get;}
        internal Confirmation(LocalSessionHandshake owner,string id,long previous,byte[] request)
        {Owner=owner;RequestId=id;PreviousEpoch=previous;Request=request;}
    }
    public sealed class TakeoverReceipt
    {
        internal LocalSessionHandshake Owner {get;}
        public long Epoch {get;}
        public long Config {get;}
        public long Revision {get;}
        internal TakeoverReceipt(LocalSessionHandshake owner,long epoch,long config,long revision)
        {Owner=owner;Epoch=epoch;Config=config;Revision=revision;}
    }
    readonly SliceCodec codec;
    readonly LocalPasswordAuth.VerifiedLogin login;
    readonly string appVersion;
    readonly Func<string,byte[],CancellationToken,Task<JsonElement>> send;
    Probe? latest;
    Confirmation? pending;
    int busy;
    public LocalSessionHandshake(SliceCodec codec,LocalSliceHttp http,LocalPasswordAuth.VerifiedLogin login,string appVersion)
        :this(codec,login,appVersion,(endpoint,body,ct)=>http.Send(endpoint,body,login.AccessToken,ct))
    {if(http==null)throw new ArgumentNullException(nameof(http));}
    internal LocalSessionHandshake(SliceCodec codec,LocalPasswordAuth.VerifiedLogin login,string appVersion,
        Func<string,byte[],CancellationToken,Task<JsonElement>> send)
    {
        this.codec=codec??throw new ArgumentNullException(nameof(codec));
        this.login=login??throw new ArgumentNullException(nameof(login));
        this.appVersion=appVersion;this.send=send??throw new ArgumentNullException(nameof(send));
        _=codec.Request("session.bootstrap",Boot());
    }
    byte[] Boot()=>JsonSerializer.SerializeToUtf8Bytes(new{protocol_version=1,app_version=appVersion});
    static byte[] Raw(JsonElement e)=>JsonSerializer.SerializeToUtf8Bytes(e);
    static string Text(JsonElement e,string name)=>e.GetProperty(name).GetString()!;
    static long Number(JsonElement e,string name)=>e.GetProperty(name).GetInt64();
    void Enter(){if(Interlocked.CompareExchange(ref busy,1,0)!=0)throw new InvalidOperationException("Handshake busy");}
    void Leave()=>Volatile.Write(ref busy,0);

    public async Task<Probe> Bootstrap(CancellationToken cancellation=default)
    {
        Enter();
        try
        {
            if(pending!=null)throw new InvalidOperationException("Resolve confirmed takeover first");
            latest=null;
            var result=codec.Response("session.bootstrap",Raw(await send("session.bootstrap",Boot(),cancellation)));
            cancellation.ThrowIfCancellationRequested();
            var status=Text(result,"status");
            latest=status switch
            {
                "takeover_required"=>new Probe(this,null,Number(result,"expected_previous_epoch"),null),
                "rejected"=>new Probe(this,null,null,Text(result,"error_code")),
                _=>new Probe(this,ReadCheckpoint.Accept(codec,login.Uid,"session.bootstrap",Raw(result),
                    Number(result,"session_epoch"),Number(result,"config_version")),null,null)
            };
            return latest;
        }
        finally{Leave();}
    }
    // User confirmation is explicit, single-use for the current challenge.
    // No network call and no request ID generation before confirmation.
    public Confirmation Confirm(Probe challenge)
    {
        if(Volatile.Read(ref busy)!=0||!ReferenceEquals(latest,challenge)||challenge.Owner!=this||
            !challenge.ExpectedPreviousEpoch.HasValue||pending!=null)throw new InvalidOperationException("No current challenge");
        long previous=challenge.ExpectedPreviousEpoch.Value;
        if(previous>=SessionBarrier.MaxWireInteger)throw new InvalidOperationException("Epoch overflow");
        var id=Guid.NewGuid().ToString("D");
        var request=JsonSerializer.SerializeToUtf8Bytes(new{protocol_version=1,request_id=id,expected_previous_epoch=previous,confirm=true});
        _=codec.Request("session.takeover",request);
        pending=new Confirmation(this,id,previous,request);
        return pending;
    }
    // A failed/unknown response leaves this exact confirmation pending. Retry
    // explicitly with the same object; never silently create another request ID.
    public async Task<TakeoverReceipt> Execute(Confirmation confirmation,CancellationToken cancellation=default)
    {
        Enter();
        try
        {
            if(confirmation.Owner!=this||!ReferenceEquals(pending,confirmation))throw new InvalidOperationException("Unknown confirmation");
            var result=codec.Response("session.takeover",Raw(await send("session.takeover",(byte[])confirmation.Request.Clone(),cancellation)));
            cancellation.ThrowIfCancellationRequested();
            if(Text(result,"request_id")!=confirmation.RequestId)throw new FormatException("Wrong takeover receipt");
            if(Text(result,"status")=="rejected")
            {
                pending=null;latest=null;
                throw new InvalidOperationException("Takeover rejected; fresh bootstrap required");
            }
            long epoch=Number(result,"session_epoch");
            if(epoch!=confirmation.PreviousEpoch+1)throw new FormatException("Unexpected takeover epoch");
            var receipt=new TakeoverReceipt(this,epoch,Number(result,"config_version"),Number(result,"revision"));
            pending=null;latest=null;
            return receipt;
        }
        finally{Leave();}
    }
    // The receipt alone cannot authorize gameplay: require a fresh coherent
    // full snapshot at the committed epoch/config/revision floor.
    public async Task<ReadCheckpoint> ReadAfterTakeover(TakeoverReceipt receipt,CancellationToken cancellation=default)
    {
        Enter();
        try
        {
            if(receipt.Owner!=this||pending!=null)throw new InvalidOperationException("Wrong takeover binding");
            var result=await send("session.bootstrap",Boot(),cancellation);
            cancellation.ThrowIfCancellationRequested();
            var checkpoint=ReadCheckpoint.Accept(codec,login.Uid,"session.bootstrap",Raw(result),receipt.Epoch,receipt.Config);
            if(checkpoint.Revision<receipt.Revision)throw new FormatException("Pre-takeover snapshot");
            return checkpoint;
        }
        finally{Leave();}
    }
}
