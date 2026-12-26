using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace WingsToLight.Integration.SliceWire;

// Immutable validated projection. All updates use a candidate and return a new
// checkpoint only after every delta has passed validation. Never apply receipt math.
public sealed class ReadCheckpoint
{
    static readonly HashSet<string> Resources=new(new[]{"gold","food","wood","stone","crystal","diamond"},StringComparer.Ordinal);
    static readonly (string field,string up,string gone,string id)[] Collections={
        ("buildings","buildings_upsert","buildings_removed","building_id"),
        ("active_dragons","dragons_upsert","dragons_removed","dragon_id"),
        ("eggs","eggs_upsert","eggs_removed","egg_id"),
        ("jobs","jobs_upsert","jobs_removed","job_id"),
        ("quests","quests_upsert","quests_removed","quest_id")
    };
    public string Uid {get;}
    public long Epoch {get;}
    public long Config {get;}
    public long Revision=>Snapshot.GetProperty("revision").GetInt64();
    public JsonElement Snapshot {get;}
    public bool Ready {get;}
    // Envelope clock, independently validated against the snapshot watermark.
    // Empty deltas can advance this time without changing snapshot.as_of.
    public long ServerTimeMilliseconds {get;}
    ReadCheckpoint(string uid,long epoch,long config,JsonElement snapshot,bool ready,long serverTimeMilliseconds)
    {Uid=uid;Epoch=epoch;Config=config;Snapshot=snapshot.Clone();Ready=ready;ServerTimeMilliseconds=serverTimeMilliseconds;}
    static FormatException Invalid()=>new("Invalid read checkpoint");
    static string Key(JsonElement e,string id)=>id=="quest_id"?
        JsonSerializer.Serialize(new[]{e.GetProperty(id).GetString(),e.GetProperty("period_id").GetString()}):
        e.GetProperty(id).GetString()!;
    static Dictionary<string,JsonElement> Index(JsonElement arr,string id)
    {
        var map=new Dictionary<string,JsonElement>(StringComparer.Ordinal);
        foreach(var x in arr.EnumerateArray())if(!map.TryAdd(Key(x,id),x))throw Invalid();
        return map;
    }
    static void Common(JsonElement e)
    {
        var wallet=Index(e.GetProperty("wallet"),"resource_id");
        if(wallet.Count!=6||!Resources.SetEquals(wallet.Keys)||wallet.Values.Any(w=>w.GetProperty("reserved").GetInt64()>w.GetProperty("amount").GetInt64()))throw Invalid();
        var n=0;
        foreach(var step in e.GetProperty("tutorial_completed").EnumerateArray())
            if(step.GetString()!="TUT_"+(++n).ToString("D3",System.Globalization.CultureInfo.InvariantCulture))throw Invalid();
        if(e.GetProperty("preserved_count").GetInt64()>e.GetProperty("owned_count").GetInt64())throw Invalid();
    }
    static void SnapshotSemantics(JsonElement e)
    {
        Common(e);
        foreach(var (field,_,__,id) in Collections)_=Index(e.GetProperty(field),id);
        if(e.GetProperty("owned_count").GetInt64()!=e.GetProperty("preserved_count").GetInt64()+e.GetProperty("active_dragons").GetArrayLength())throw Invalid();
    }
    // Committed tutorial steps must not disappear, even in a schema-valid prefix.
    static void TutorialProgress(JsonElement previous,JsonElement current)
    {
        int before=previous.GetProperty("tutorial_completed").GetArrayLength();
        int after=current.GetProperty("tutorial_completed").GetArrayLength();
        if(after<before||(after!=before&&current.GetProperty("revision").GetInt64()==previous.GetProperty("revision").GetInt64()))throw Invalid();
    }
    // Only after independently verified authentication and explicit binding installation.
    // A full snapshot is required at a new epoch/config; an old delta baseline
    // must not be carried across that boundary. Keep account progress continuity.
    public static ReadCheckpoint AcceptReboundSnapshot(SliceCodec codec,string uid,byte[] raw,
        long verifiedEpoch,long verifiedConfig,ReadCheckpoint previous)
    {
        if(previous==null||previous.Uid!=uid||verifiedEpoch<previous.Epoch)throw Invalid();
        var candidate=Accept(codec,uid,"session.bootstrap",raw,verifiedEpoch,verifiedConfig);
        if(candidate.Revision<previous.Revision||
            SliceCodec.Time(candidate.Snapshot.GetProperty("as_of"))<SliceCodec.Time(previous.Snapshot.GetProperty("as_of")))throw Invalid();
        TutorialProgress(previous.Snapshot,candidate.Snapshot);
        return candidate;
    }
    public static ReadCheckpoint Accept(SliceCodec codec,string uid,string endpoint,byte[] raw,long expectedEpoch,long? expectedConfig=null,ReadCheckpoint? prior=null)
    {
        if(string.IsNullOrEmpty(uid)||endpoint is not ("session.bootstrap" or "session.delta"))throw Invalid();
        var r=codec.Response(endpoint,raw);var status=r.GetProperty("status").GetString();
        if(status is not ("ready" or "syncing" or "delta"))throw Invalid();
        long epoch=r.GetProperty("session_epoch").GetInt64(),config=r.GetProperty("config_version").GetInt64(),revision=r.GetProperty("revision").GetInt64();
        if(epoch!=expectedEpoch||(expectedConfig.HasValue&&config!=expectedConfig.Value))throw Invalid();
        if(prior!=null&&(prior.Uid!=uid||prior.Epoch!=epoch||prior.Config!=config||revision<prior.Revision))throw Invalid();
        var server=SliceCodec.Time(r.GetProperty("server_time"));
        if(status is "ready" or "syncing")
        {
            var snap=r.GetProperty("snapshot");
            if(snap.GetProperty("revision").GetInt64()!=revision||SliceCodec.Time(snap.GetProperty("as_of"))>server||
                (prior!=null&&SliceCodec.Time(snap.GetProperty("as_of"))<SliceCodec.Time(prior.Snapshot.GetProperty("as_of"))))throw Invalid();
            SnapshotSemantics(snap);
            if(prior!=null)TutorialProgress(prior.Snapshot,snap);
            return new ReadCheckpoint(uid,epoch,config,snap,status=="ready",server.ToUnixTimeMilliseconds());
        }
        if(prior==null||prior.Config!=config||r.GetProperty("from_revision").GetInt64()!=prior.Revision)throw Invalid();
        var changes=r.GetProperty("changes");
        if(changes.GetArrayLength()!=revision-prior.Revision)throw Invalid();
        var state=prior.Snapshot;long next=prior.Revision;
        var watermark=SliceCodec.Time(state.GetProperty("as_of"));
        if(server<watermark)throw Invalid();
        foreach(var c in changes.EnumerateArray())
        {
            var time=SliceCodec.Time(c.GetProperty("as_of"));
            if(c.GetProperty("revision").GetInt64()!=++next||time<watermark||time>server)throw Invalid();
            Common(c);TutorialProgress(state,c);watermark=time;
            var obj=state.EnumerateObject().ToDictionary(p=>p.Name,p=>p.Value,StringComparer.Ordinal);
            foreach(var (field,up,gone,id) in Collections)
            {
                var map=Index(state.GetProperty(field),id);
                var updates=Index(c.GetProperty(up),id);
                var removed=new HashSet<string>(StringComparer.Ordinal);
                foreach(var x in c.GetProperty(gone).EnumerateArray())
                {
                    var k=id=="quest_id"?Key(x,id):x.GetString()!;
                    if(!removed.Add(k)||updates.ContainsKey(k)||!map.Remove(k))throw Invalid();
                }
                foreach(var p in updates)map[p.Key]=p.Value;
                obj[field]=JsonSerializer.SerializeToElement(map.Values.ToArray());
            }
            foreach(var key in new[]{"revision","as_of","hq_level","tutorial_completed","wallet","owned_count","preserved_count","tutorial_state"})obj[key]=c.GetProperty(key);
            // Revalidate cumulative array bounds and required fields as a full snapshot.
            state=codec.Response("session.bootstrap",JsonSerializer.SerializeToUtf8Bytes(new {
                status="ready",server_time=r.GetProperty("server_time"),session_epoch=epoch,config_version=config,revision=next,snapshot=obj
            })).GetProperty("snapshot");
            SnapshotSemantics(state);
        }
        return new ReadCheckpoint(uid,epoch,config,state,true,server.ToUnixTimeMilliseconds());
    }
}
