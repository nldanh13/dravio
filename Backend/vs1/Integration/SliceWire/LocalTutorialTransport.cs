using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WingsToLight.Core.Network;

namespace WingsToLight.Integration.SliceWire;

// Local-only async transport driver. Caller owns verified binding installation,
// UI thread/serialized lifecycle, explicit takeover and the HTTP client's lifetime.
// No automatic retry, offline write queue or local asset grants.
public sealed class LocalTutorialTransport
{
    public enum Outcome { Busy, NotReady, Cancelled, Ready, Syncing, ReadFailed, Terminal, Unknown, Superseded }
    public sealed record Result(Outcome Status,JsonElement? Receipt=null);

    readonly TutorialClientSession session;
    readonly string uid,appVersion;
    readonly long epoch;
    readonly object bindingIdentity;
    readonly Func<TutorialClientSession.ReadTicket,CancellationToken,Task<JsonElement>> read;
    readonly Func<DispatchTicket,CancellationToken,Task<JsonElement>> send;
    int busy;
    public bool Busy=>Volatile.Read(ref busy)!=0;

    public LocalTutorialTransport(TutorialClientSession session,LocalSliceHttp http,
        LocalPasswordAuth.VerifiedLogin login,long epoch,string appVersion)
        :this(session,login.Uid,epoch,appVersion,
            (ticket,ct)=>http.Send(ticket.Endpoint,ticket.CopyRequest(),login.AccessToken,ct),
            (ticket,ct)=>http.SendMutation(ticket,login.AccessToken,ct))
    {if(http==null)throw new ArgumentNullException(nameof(http));}

    // Internal seam for deterministic transport faults, not a public auth bypass.
    internal LocalTutorialTransport(TutorialClientSession session,string uid,long epoch,string appVersion,
        Func<TutorialClientSession.ReadTicket,CancellationToken,Task<JsonElement>> read,
        Func<DispatchTicket,CancellationToken,Task<JsonElement>> send)
    {
        this.session=session??throw new ArgumentNullException(nameof(session));
        this.uid=uid;this.epoch=epoch;this.appVersion=appVersion;
        this.read=read??throw new ArgumentNullException(nameof(read));
        this.send=send??throw new ArgumentNullException(nameof(send));
        if(!session.MatchesBinding(uid,epoch))throw new InvalidOperationException("Verified binding required");
        bindingIdentity=session.BindingIdentity;
    }
    bool Enter()=>Interlocked.CompareExchange(ref busy,1,0)==0;
    void Leave()=>Volatile.Write(ref busy,0);
    bool Bound()=>ReferenceEquals(bindingIdentity,session.BindingIdentity)&&session.MatchesBinding(uid,epoch);
    static byte[] Raw(JsonElement e)=>JsonSerializer.SerializeToUtf8Bytes(e);
    static bool Expected(Exception e)=>e is HttpRequestException or OperationCanceledException or FormatException or IOException;

    // Await on the caller's synchronization context. No concurrent operations
    // through this driver; lifecycle invalidation fences an outstanding callback.
    public async Task<Result> Refresh(bool full=false,CancellationToken cancellation=default)
    {
        if(!Enter())return new(Outcome.Busy);
        try
        {
            if(!Bound())return new(Outcome.Superseded);
            if(cancellation.IsCancellationRequested)return new(Outcome.Cancelled);
            var ticket=session.BeginRead(appVersion,full);
            try
            {
                var response=await read(ticket,cancellation);
                if(!session.Current(ticket))return new(Outcome.Superseded);
                cancellation.ThrowIfCancellationRequested();
                if(!session.AcceptRead(ticket,Raw(response)))return new(Outcome.ReadFailed);
                return new(session.IsSynchronized?Outcome.Ready:Outcome.Syncing);
            }
            catch(Exception e)
            {
                bool current=session.ReadFailed(ticket);
                if(!Expected(e))throw;
                return new(current?Outcome.ReadFailed:Outcome.Superseded);
            }
        }
        finally{Leave();}
    }
    public async Task<Result> Submit(string endpoint,byte[] payload,CancellationToken cancellation=default)
    {
        if(!Enter())return new(Outcome.Busy);
        try
        {
            if(!Bound())return new(Outcome.Superseded);
            if(cancellation.IsCancellationRequested)return new(Outcome.Cancelled);
            if(!session.TryStart(endpoint,payload))return new(Outcome.NotReady);
            return await Dispatch(cancellation);
        }
        finally{Leave();}
    }
    // Explicit recovery only. The session requires a fresh coherent read
    // before an unknown request may be dispatched again.
    public async Task<Result> RetryPending(CancellationToken cancellation=default)
    {
        if(!Enter())return new(Outcome.Busy);
        try
        {
            if(!Bound())return new(Outcome.Superseded);
            if(cancellation.IsCancellationRequested)return new(Outcome.Cancelled);
            return await Dispatch(cancellation);
        }
        finally{Leave();}
    }
    async Task<Result> Dispatch(CancellationToken cancellation)
    {
        if(!session.TryDispatch(out var ticket))return new(Outcome.NotReady);
        try
        {
            cancellation.ThrowIfCancellationRequested();
            var response=await send(ticket,cancellation);
            cancellation.ThrowIfCancellationRequested();
            if(session.AcceptTerminal(ticket,Raw(response)))return new(Outcome.Terminal,response);
            return new(session.TransportUnknown(ticket)?Outcome.Unknown:Outcome.Superseded);
        }
        catch(Exception e)
        {
            bool current=session.TransportUnknown(ticket);
            if(!Expected(e))throw;
            return new(current?Outcome.Unknown:Outcome.Superseded);
        }
    }
}
