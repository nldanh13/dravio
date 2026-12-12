using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Dravio.Integration.SliceWire;

// Read-only local integration projection for UI consumers. All values come
// from a previously validated checkpoint; no reward, timer or eligibility
// simulation. Outside Unity Assets until runtime/AOT integration is reviewed.
public sealed class TutorialReadView
{
    public sealed record Resource(string Id,long Amount,long Reserved)
    {
        public long Available=>Amount-Reserved;
    }
    public sealed record Building(string Id,string DefinitionId,long Level,int X,int Y,int Rotation,long BufferAmount,string? BufferResource);
    public sealed record Dragon(string Id,string SpeciesId,long Level,string Age,int SatietyMilli,int EnergyMilli,int HealthMilli,string Activity,IReadOnlyList<string> EquippedSkillIds);
    public sealed record Egg(string Id,string SpeciesId);
    public sealed record Job(string Id,string Kind,string State,string TargetId,DateTimeOffset? EndAt);
    public sealed record Quest(string Id,string PeriodId,long Progress,bool Claimable,bool Claimed);
    public sealed record Leader(string Template,string Name);
    public sealed record Tutorial(Leader? Leader,DateTimeOffset? IntroStartedAt,string? StarterEggId,string? StarterHatchJobId,string? StarterDragonId,string? StarterFarmId);

    public string Uid {get;}
    public long Epoch {get;}
    public long ConfigVersion {get;}
    public long Revision {get;}
    public DateTimeOffset AsOf {get;}
    public long ServerTimeMilliseconds {get;}
    // This is the checkpoint's server readiness, not permission to mutate.
    // The session/pending barrier must independently authorize every action.
    public bool ServerReady {get;}
    public int HqLevel {get;}
    public int OwnedCount {get;}
    public int PreservedCount {get;}
    public IReadOnlyList<string> CompletedSteps {get;}
    public bool TutorialDone=>CompletedSteps.Count==11;
    public IReadOnlyList<Resource> Wallet {get;}
    public IReadOnlyList<Building> Buildings {get;}
    public IReadOnlyList<Dragon> ActiveDragons {get;}
    public IReadOnlyList<Egg> Eggs {get;}
    public IReadOnlyList<Job> Jobs {get;}
    public IReadOnlyList<Quest> Quests {get;}
    public Tutorial TutorialState {get;}

    static string S(JsonElement e,string key)=>e.GetProperty(key).GetString()!;
    static string? Optional(JsonElement e,string key)=>e.GetProperty(key).GetString();
    static long N(JsonElement e,string key)=>e.GetProperty(key).GetInt64();
    static int I(JsonElement e,string key)=>e.GetProperty(key).GetInt32();
    static bool B(JsonElement e,string key)=>e.GetProperty(key).GetBoolean();
    static DateTimeOffset? T(JsonElement e,string key)
    {
        var v=e.GetProperty(key);
        return v.ValueKind==JsonValueKind.Null?null:SliceCodec.Time(v);
    }
    static IReadOnlyList<TItem> Map<TItem>(JsonElement e,string key,Func<JsonElement,TItem> map)=>
        Array.AsReadOnly(e.GetProperty(key).EnumerateArray().Select(map).ToArray());
    static IReadOnlyList<string> Strings(JsonElement e,string key)=>Map(e,key,v=>v.GetString()!);

    public static TutorialReadView From(ReadCheckpoint checkpoint)=>
        new(checkpoint??throw new ArgumentNullException(nameof(checkpoint)));

    TutorialReadView(ReadCheckpoint c)
    {
        Uid=c.Uid;Epoch=c.Epoch;ConfigVersion=c.Config;Revision=c.Revision;ServerReady=c.Ready;
        ServerTimeMilliseconds=c.ServerTimeMilliseconds;
        var s=c.Snapshot;
        AsOf=SliceCodec.Time(s.GetProperty("as_of"));
        HqLevel=I(s,"hq_level");OwnedCount=I(s,"owned_count");PreservedCount=I(s,"preserved_count");
        CompletedSteps=Strings(s,"tutorial_completed");
        Wallet=Map(s,"wallet",v=>new Resource(S(v,"resource_id"),N(v,"amount"),N(v,"reserved")));
        Buildings=Map(s,"buildings",v=>new Building(S(v,"building_id"),S(v,"def_id"),N(v,"level"),
            I(v,"x"),I(v,"y"),I(v,"rotation"),N(v,"buffer_amount"),Optional(v,"buffer_resource")));
        ActiveDragons=Map(s,"active_dragons",v=>new Dragon(S(v,"dragon_id"),S(v,"species_id"),N(v,"level"),
            S(v,"age"),I(v,"satiety_milli"),I(v,"energy_milli"),I(v,"health_milli"),S(v,"activity"),Strings(v,"equipped_skill_ids")));
        Eggs=Map(s,"eggs",v=>new Egg(S(v,"egg_id"),S(v,"species_id")));
        Jobs=Map(s,"jobs",v=>new Job(S(v,"job_id"),S(v,"kind"),S(v,"state"),S(v,"target_id"),T(v,"end_at")));
        Quests=Map(s,"quests",v=>new Quest(S(v,"quest_id"),S(v,"period_id"),N(v,"progress"),B(v,"claimable"),B(v,"claimed")));
        var tutorial=s.GetProperty("tutorial_state");
        var leader=tutorial.GetProperty("leader");
        TutorialState=new Tutorial(leader.ValueKind==JsonValueKind.Null?null:new Leader(S(leader,"template"),S(leader,"name")),
            T(tutorial,"intro_started_at"),Optional(tutorial,"starter_egg_id"),Optional(tutorial,"starter_hatch_job_id"),
            Optional(tutorial,"starter_dragon_id"),Optional(tutorial,"starter_farm_id"));
    }
    // Explicit lookup: a missing resource is never represented as invented zero.
    public Resource ResourceById(string id)=>Wallet.Single(v=>v.Id==id);
}
