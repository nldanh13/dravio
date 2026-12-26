using System;
using System.Linq;
using System.Text.Json;
using WingsToLight.Core.Network;

namespace WingsToLight.Integration.SliceWire;

// Main-thread-only coordination candidate, not a transport or Auth provider.
// The caller independently verifies binding and delivers authenticated raw
// responses. No callbacks/events run between accepting a read and publishing it.
public sealed class TutorialClientSession
{
    public sealed class ReadTicket
    {
        internal BindingStamp Binding {get;}
        public string Endpoint {get;}
        readonly byte[] request;
        internal ReadTicket(BindingStamp binding,string endpoint,byte[] raw)
        {Binding=binding;Endpoint=endpoint;request=raw;}
        public byte[] CopyRequest()=>(byte[])request.Clone();
    }

    readonly SliceCodec codec;
    readonly SessionBarrier gate;
    ReadTicket? outstanding;
    long config;
    object bindingIdentity=new();
    internal object BindingIdentity=>bindingIdentity;
    // The Editor bridge's battle flow uses this same gate (one sealed command).
    internal SessionBarrier Gate=>gate;
    bool synchronized;
    public ReadCheckpoint? Checkpoint {get;private set;}
    public TutorialReadView? View {get;private set;}
    public bool IsSynchronized=>synchronized;
    public bool CanStart=>synchronized&&outstanding==null&&gate.CanStart;
    public bool HasPending=>gate.HasPending;
    public bool StorageBlocked=>gate.StorageBlocked;
    internal bool MatchesBinding(string uid,long epoch)
    {
        var stamp=gate.Stamp;
        return gate.IsCurrent(stamp)&&stamp.Uid==uid&&stamp.Epoch==epoch;
    }

    public TutorialClientSession(SliceCodec codec,IPendingCommandStore store,ReadCheckpoint? retained=null)
    {
        this.codec=codec??throw new ArgumentNullException(nameof(codec));
        gate=new SessionBarrier(store,allowBattle:codec.LocalBattleEnabled,allowLocalP1:codec.LocalP1Enabled,
            allowCollectAll:codec.CollectAllEnabled,allowHatch:codec.HatchEnabled);
        // An optional prior validated in-memory checkpoint is a continuity
        // baseline only. Never expose it until a new binding is accepted.
        Checkpoint=retained;
    }
    public void InstallVerifiedBinding(string uid,long epoch,long verifiedConfig)
    {
        if(verifiedConfig<1||verifiedConfig>SessionBarrier.MaxWireInteger)throw new ArgumentException("Invalid config");
        if(Checkpoint!=null&&Checkpoint.Uid==uid&&epoch<Checkpoint.Epoch)throw new InvalidOperationException("Epoch regression");
        gate.InstallVerifiedBinding(uid,epoch);
        bindingIdentity=new object();
        if(Checkpoint?.Uid!=uid)Checkpoint=null;
        View=null;outstanding=null;synchronized=false;config=verifiedConfig;
    }
    public ReadTicket BeginRead(string appVersion,bool full=false)
    {
        var binding=gate.Stamp;
        if(!gate.IsCurrent(binding))throw new InvalidOperationException("No verified binding");
        var prior=Checkpoint;
        bool bootstrap=full||prior==null||prior.Epoch!=binding.Epoch||prior.Config!=config;
        string endpoint=bootstrap?"session.bootstrap":"session.delta";
        byte[] raw=bootstrap?
            JsonSerializer.SerializeToUtf8Bytes(new{protocol_version=1,app_version=appVersion}):
            JsonSerializer.SerializeToUtf8Bytes(new{session_epoch=binding.Epoch,config_version=config,since_revision=prior!.Revision});
        _=codec.Request(endpoint,raw);
        // A new read supersedes the old one even in the same generation.
        outstanding=new ReadTicket(binding,endpoint,raw);
        return outstanding;
    }
    internal bool Current(ReadTicket ticket)=>ReferenceEquals(outstanding,ticket)&&gate.IsCurrent(ticket.Binding);
    public bool AcceptRead(ReadTicket ticket,byte[] raw)
    {
        if(!Current(ticket))return false;
        try
        {
            var prior=Checkpoint;
            var candidate=prior!=null&&ticket.Endpoint=="session.bootstrap"?
                ReadCheckpoint.AcceptReboundSnapshot(codec,ticket.Binding.Uid,raw,ticket.Binding.Epoch,config,prior):
                ReadCheckpoint.Accept(codec,ticket.Binding.Uid,ticket.Endpoint,raw,ticket.Binding.Epoch,config,prior);
            var view=TutorialReadView.From(candidate);
            if(!gate.AcceptRead(ticket.Binding,candidate.Config,candidate.Revision,candidate.Ready))
            {InvalidateTransport();return false;}
            Checkpoint=candidate;View=view;synchronized=candidate.Ready;outstanding=null;
            return true;
        }
        catch(FormatException){InvalidateTransport();return false;}
    }
    public bool ReadFailed(ReadTicket ticket)
    {
        if(!Current(ticket))return false;
        InvalidateTransport();return true;
    }
    public bool TryStart(string endpoint,byte[] payload)
    {
        if(!CanStart||!codec.MutationEnabled(endpoint))return false;
        if((endpoint=="building.collect_all"||SessionBarrier.IsHatchMutation(endpoint))&&View?.TutorialDone!=true)return false;
        var copy=(byte[])payload.Clone();
        codec.ValidatePayload(endpoint,copy);
        if(SessionBarrier.IsHatchMutation(endpoint))
        {
            // Admission applies only to a new selection. A recovery can
            // already see the resulting job or dragon in a later read.
            var view=View!;
            if(view.ConfigVersion!=1)return false;
            var selected=SliceCodec.Raw(copy);
            if(endpoint=="egg.hatch_start")
            {
                string egg=selected.GetProperty("egg_id").GetString()!;
                if(egg==view.TutorialState.StarterEggId||!view.Eggs.Any(e=>e.Id==egg))return false;
            }
            else
            {
                string id=selected.GetProperty("job_id").GetString()!;
                var job=view.Jobs.FirstOrDefault(j=>j.Id==id&&j.Kind=="hatch");
                if(job?.EndAt==null||id==view.TutorialState.StarterHatchJobId||
                    job.TargetId==view.TutorialState.StarterEggId||job.State is not ("started" or "ready")||
                    job.EndAt.Value.ToUnixTimeMilliseconds()>view.ServerTimeMilliseconds)return false;
            }
        }
        return gate.TryStart(endpoint,copy);
    }
    public bool TryDispatch(out DispatchTicket ticket)
    {
        ticket=default;
        return synchronized&&outstanding==null&&gate.TryDispatch(out ticket);
    }
    void ValidateHarvestSources(DispatchTicket ticket,JsonElement receipt)
    {
        if(ticket.Command.Endpoint!="building.collect_all")return;
        long revision=receipt.GetProperty("revision").GetInt64();
        if(revision<ticket.Command.ExpectedRevision)throw new FormatException("Invalid harvest receipt");
        if(receipt.GetProperty("status").GetString()!="committed")return;
        var view=View;
        if(view==null||!view.TutorialDone||revision!=ticket.Command.ExpectedRevision+1)throw new FormatException("Invalid harvest receipt");
        // A newly completed building may appear at settlement. Known producers
        // must agree now. Reconcile every source against the post-command read.
        foreach(var entry in receipt.GetProperty("result").GetProperty("entries").EnumerateArray())
        {
            string id=entry.GetProperty("building_id").GetString()!;
            var source=view.Buildings.FirstOrDefault(b=>b.Id==id);
            if(source!=null ? source.BufferResource!=entry.GetProperty("resource_id").GetString() :
                !view.Jobs.Any(j=>j.Kind=="build"&&j.TargetId==id))throw new FormatException("Invalid harvest receipt");
        }
    }
    // Only a transport-verified durable terminal response, not an HTTP error.
    public bool AcceptTerminal(DispatchTicket ticket,byte[] raw)
    {
        if(!gate.IsCurrent(ticket.Binding))return false;
        var receipt=codec.Response(ticket.Command.Endpoint,raw);
        codec.ValidateResult(ticket.Command,receipt);
        ValidateHarvestSources(ticket,receipt);
        if(!gate.AcceptTerminal(ticket,receipt.GetProperty("request_id").GetString()!,
            receipt.GetProperty("revision").GetInt64()))return false;
        outstanding=null;synchronized=false;
        return true;
    }
    public bool TransportUnknown(DispatchTicket ticket)
    {
        if(!gate.TransportUnknown(ticket))return false;
        outstanding=null;synchronized=false;return true;
    }
    public void InvalidateTransport()
    {gate.InvalidateTransport();outstanding=null;synchronized=false;}
    public void SignOut()
    {gate.SignOut();bindingIdentity=new object();outstanding=null;synchronized=false;Checkpoint=null;View=null;config=0;}
}
