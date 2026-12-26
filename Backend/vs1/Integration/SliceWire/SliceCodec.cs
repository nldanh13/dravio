using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using WingsToLight.Core.Network;

namespace WingsToLight.Integration.SliceWire;

// Local-review codec. Uses the existing generated schema, not a second DTO spec.
// This .NET 8 candidate is intentionally outside Assets until STJ/AOT support is reviewed.
public sealed class SliceCodec
{
    public const int MaxBytes = 1048576;
    static readonly UTF8Encoding Utf8 = new(false, true);
    static readonly JsonDocumentOptions Options = new() { MaxDepth = 65, AllowTrailingCommas = false, CommentHandling = JsonCommentHandling.Disallow };
    static readonly Regex Number = new(@"^(-?)(\d+)(?:\.(\d+))?(?:[eE]([+-]?\d+))?$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    static readonly HashSet<string> Keywords = new(StringComparer.Ordinal) {
        "type","properties","required","additionalProperties","enum","minLength","maxLength",
        "oneOf","anyOf","format","minimum","maximum","items","prefixItems","minItems","maxItems","uniqueItems","pattern"
    };
    readonly JsonElement endpoints;
    readonly JsonElement inventoryFixtures;
    public bool LocalP1Enabled {get;}
    // Disposable Editor PvE (ENGINE_V1 loopback). Shares the P1 gate; the
    // default codec still rejects battle.resolve everywhere.
    public bool LocalBattleEnabled {get;}
    public bool CollectAllEnabled {get;}
    public bool HatchEnabled {get;}
    bool LocalP1Endpoint(string endpoint)=>SessionBarrier.IsLocalP1Endpoint(endpoint)&&
        (endpoint!="building.collect_all"||CollectAllEnabled)&&(!SessionBarrier.IsHatchMutation(endpoint)||HatchEnabled);
    bool LocalBattleEndpoint(string endpoint)=>LocalBattleEnabled&&endpoint=="battle.resolve";
    internal bool MutationEnabled(string endpoint)=>SessionBarrier.IsTutorialEndpoint(endpoint)||(LocalP1Enabled&&LocalP1Endpoint(endpoint))||LocalBattleEndpoint(endpoint);
    internal static readonly string[] InventoryFixtureEndpoints={"skill.learn","skill.upgrade","skill.equip",
        "gear.equip","gear.unequip","gear.enhance_preview","gear.enhance","craft.preview","craft.commit","mail.claim"};
    public SliceCodec(byte[] generatedSchema,bool allowLocalP1=false,bool allowLocalBattle=false,bool allowCollectAll=false,
        bool allowHatch=false)
    {
        if(allowLocalBattle&&!allowLocalP1)throw new ArgumentException("Local battle is an Editor P1 capability");
        if(allowCollectAll&&!allowLocalP1)throw new ArgumentException("Bulk harvest is an Editor P1 capability");
        if(allowHatch&&!allowLocalP1)throw new ArgumentException("Hatching is an Editor P1 capability");
        HatchEnabled=allowHatch;
        LocalP1Enabled=allowLocalP1;LocalBattleEnabled=allowLocalBattle;CollectAllEnabled=allowCollectAll;
        var schema = Raw(generatedSchema);
        if (schema.GetProperty("id").GetString() != "VERTICAL_SLICE_WIRE_V1" ||
            schema.GetProperty("status").GetString() != "integration_contract_for_local_review" ||
            schema.GetProperty("production_allowed").GetBoolean()) throw Invalid();
        endpoints = schema.GetProperty("endpoints");
        foreach (var entry in endpoints.EnumerateObject())
        {
            Inspect(entry.Value.GetProperty("request")); Inspect(entry.Value.GetProperty("response"));
        }
    }
    // Explicit disposable probe only. Loading the candidate shapes does not
    // change Enabled, Request, Response or the pending-command allowlist.
    internal SliceCodec(byte[] generatedSchema,byte[] inventoryFixtureSchema):this(generatedSchema)
    {
        var schema=Raw(inventoryFixtureSchema);
        if(schema.GetProperty("schema_version").GetString()!="1.0.0"||
            schema.GetProperty("status").GetString()!="design_candidate_not_runtime"||
            schema.GetProperty("production_allowed").GetBoolean()||
            schema.GetProperty("json_schema_dialect").GetString()!="https://json-schema.org/draft/2020-12/schema")throw Invalid();
        inventoryFixtures=schema.GetProperty("endpoints");
        foreach(var endpoint in InventoryFixtureEndpoints)
        {
            var candidate=inventoryFixtures.GetProperty(endpoint);
            if(candidate.GetProperty("operation").GetString()!=(endpoint.EndsWith("preview",StringComparison.Ordinal)?"preview":"mutation"))throw Invalid();
            Inspect(candidate.GetProperty("request"));Inspect(candidate.GetProperty("response"));
        }
    }
    public static bool Enabled(string endpoint) => SessionBarrier.IsTutorialEndpoint(endpoint) ||
        endpoint is "session.bootstrap" or "session.delta" or "session.takeover";
    static FormatException Invalid() => new("Invalid slice wire");
    static void CheckString(string s)
    {
        if (s.IndexOf('\0') >= 0) throw Invalid();
        for (int i = 0; i < s.Length; i++)
        {
            if (char.IsHighSurrogate(s[i])) { if (++i >= s.Length || !char.IsLowSurrogate(s[i])) throw Invalid(); }
            else if (char.IsLowSurrogate(s[i])) throw Invalid();
        }
    }
    // Exact decimal/exponent interpretation, before rounding through double.
    static long Integer(string token)
    {
        var m = Number.Match(token);
        if (!m.Success) throw Invalid();
        var digits = (m.Groups[2].Value + m.Groups[3].Value).TrimStart('0');
        if (digits.Length == 0) return 0;
        long exponent = 0;
        if (m.Groups[4].Success && !long.TryParse(m.Groups[4].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out exponent)) throw Invalid();
        if (exponent < -MaxBytes || exponent > MaxBytes) throw Invalid();
        var trimmed = digits.TrimEnd('0');
        long scale = exponent - m.Groups[3].Length + digits.Length - trimmed.Length;
        if (scale < 0 || scale + trimmed.Length > 16) throw Invalid();
        if (!long.TryParse(m.Groups[1].Value + trimmed + new string('0',(int)scale), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ||
            value < -SessionBarrier.MaxWireInteger || value > SessionBarrier.MaxWireInteger) throw Invalid();
        return value;
    }
    // Backend depth counts root value as zero, including a final empty container.
    static void WriteChecked(Utf8JsonWriter w, JsonElement e, int depth = 0)
    {
        if(depth>64)throw Invalid();
        switch(e.ValueKind)
        {
            case JsonValueKind.Object:
                w.WriteStartObject();
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach(var p in e.EnumerateObject())
                {
                    CheckString(p.Name); if(!names.Add(p.Name)) throw Invalid();
                    w.WritePropertyName(p.Name); WriteChecked(w,p.Value,depth+1);
                }
                w.WriteEndObject(); break;
            case JsonValueKind.Array:
                w.WriteStartArray(); foreach(var item in e.EnumerateArray()) WriteChecked(w,item,depth+1); w.WriteEndArray();break;
            case JsonValueKind.String:
                var s=e.GetString()!;CheckString(s);w.WriteStringValue(s);break;
            case JsonValueKind.Number:w.WriteNumberValue(Integer(e.GetRawText()));break;
            case JsonValueKind.True:w.WriteBooleanValue(true);break;
            case JsonValueKind.False:w.WriteBooleanValue(false);break;
            case JsonValueKind.Null:w.WriteNullValue();break;
            default:throw Invalid();
        }
    }
    public static JsonElement Raw(byte[] bytes)
    {
        if(bytes==null||bytes.Length==0||bytes.Length>MaxBytes||
            (bytes.Length>=3&&bytes[0]==0xef&&bytes[1]==0xbb&&bytes[2]==0xbf))throw Invalid();
        try
        {
            _=Utf8.GetString(bytes);
            using var source=JsonDocument.Parse(bytes,Options);
            if(source.RootElement.ValueKind!=JsonValueKind.Object)throw Invalid();
            var buffer=new ArrayBufferWriter<byte>();
            using(var w=new Utf8JsonWriter(buffer,new JsonWriterOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}))
                WriteChecked(w,source.RootElement);
            using var normalized=JsonDocument.Parse(buffer.WrittenMemory,Options);
            return normalized.RootElement.Clone();
        }
        catch(Exception e) when(e is JsonException or ArgumentException or InvalidOperationException or OverflowException or RegexMatchTimeoutException)
        { throw Invalid(); }
    }
    static void Inspect(JsonElement s)
    {
        if(s.ValueKind==JsonValueKind.False)return; // Draft 2020-12 closed tuple tail.
        if(s.ValueKind!=JsonValueKind.Object||s.EnumerateObject().Any(p=>!Keywords.Contains(p.Name)))throw Invalid();
        if(s.TryGetProperty("type",out var t))
        {
            if(t.GetString() is not ("object" or "array" or "integer" or "string" or "null" or "boolean"))throw Invalid();
            if(t.GetString()=="object" && (!s.TryGetProperty("additionalProperties",out var a)||a.GetBoolean()))throw Invalid();
        }
        if(s.TryGetProperty("format",out var f)&&f.GetString()!="date-time")throw Invalid();
        foreach(var k in new[]{"oneOf","anyOf","prefixItems"})if(s.TryGetProperty(k,out var v))foreach(var child in v.EnumerateArray())Inspect(child);
        if(s.TryGetProperty("properties",out var props))foreach(var p in props.EnumerateObject())Inspect(p.Value);
        if(s.TryGetProperty("items",out var item))Inspect(item);
    }
    static string Key(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Object => "{"+string.Join(",",e.EnumerateObject().OrderBy(p=>p.Name,StringComparer.Ordinal).Select(p=>JsonSerializer.Serialize(p.Name)+":"+Key(p.Value)))+"}",
        JsonValueKind.Array => "["+string.Join(",",e.EnumerateArray().Select(Key))+"]",
        JsonValueKind.String=>JsonSerializer.Serialize(e.GetString()),
        _=>e.GetRawText()
    };
    public static DateTimeOffset Time(JsonElement e)
    {
        var s=e.GetString();
        if(s==null||!DateTimeOffset.TryParseExact(s,new[]{"yyyy-MM-dd'T'HH:mm:ss'Z'","yyyy-MM-dd'T'HH:mm:ss.FFF'Z'"},
            CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out var t)||
            !Regex.IsMatch(s,@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,3})?Z$"))throw Invalid();
        return t;
    }
    static bool Valid(JsonElement s,JsonElement v)
    {
        if(s.ValueKind==JsonValueKind.False)return false;
        if(s.TryGetProperty("enum",out var en)&&!en.EnumerateArray().Any(x=>Key(x)==Key(v)))return false;
        if(s.TryGetProperty("oneOf",out var one)&&one.EnumerateArray().Count(x=>Valid(x,v))!=1)return false;
        if(s.TryGetProperty("anyOf",out var any)&&!any.EnumerateArray().Any(x=>Valid(x,v)))return false;
        if(!s.TryGetProperty("type",out var t))return true;
        long Bound(string name,long fallback)=>s.TryGetProperty(name,out var n)?n.GetInt64():fallback;
        switch(t.GetString())
        {
            case "object":
                if(v.ValueKind!=JsonValueKind.Object)return false;
                var props=s.GetProperty("properties");
                return s.GetProperty("required").EnumerateArray().All(k=>v.TryGetProperty(k.GetString()!,out _))&&
                    v.EnumerateObject().All(p=>props.TryGetProperty(p.Name,out var rule)&&Valid(rule,p.Value));
            case "array":
                if(v.ValueKind!=JsonValueKind.Array)return false;
                var length=v.GetArrayLength();
                if(length<Bound("minItems",0)||length>Bound("maxItems",long.MaxValue))return false;
                var prefix=s.TryGetProperty("prefixItems",out var tuple)?tuple.GetArrayLength():0;
                int index=0;
                foreach(var element in v.EnumerateArray())
                {
                    var itemSchema=index<prefix?tuple[index]:s.GetProperty("items");
                    if(!Valid(itemSchema,element))return false;
                    index++;
                }
                return !s.TryGetProperty("uniqueItems",out var unique)||!unique.GetBoolean()||
                    v.EnumerateArray().Select(Key).Distinct(StringComparer.Ordinal).Count()==length;
            case "integer":
                return v.ValueKind==JsonValueKind.Number&&v.TryGetInt64(out var i)&&i>=Bound("minimum",long.MinValue)&&i<=Bound("maximum",long.MaxValue);
            case "string":
                if(v.ValueKind!=JsonValueKind.String)return false;
                var str=v.GetString()!;int count=str.EnumerateRunes().Count();
                if(count<Bound("minLength",0)||count>Bound("maxLength",long.MaxValue))return false;
                if(s.TryGetProperty("pattern",out var pattern))
                {
                    var rule=pattern.GetString()!;
                    // The pinned schema has an anchored UUID pattern. JS '$'
                    // rejects a trailing LF; .NET '$' may match before it.
                    if(!rule.StartsWith("^",StringComparison.Ordinal)||!rule.EndsWith("$",StringComparison.Ordinal))throw Invalid();
                    var match=Regex.Match(str,rule,RegexOptions.CultureInvariant,TimeSpan.FromSeconds(1));
                    if(!match.Success||match.Index!=0||match.Length!=str.Length)return false;
                }
                if(s.TryGetProperty("format",out _)){try{_=Time(v);}catch(FormatException){return false;}}
                return true;
            case "null":return v.ValueKind==JsonValueKind.Null;
            case "boolean":return v.ValueKind is JsonValueKind.True or JsonValueKind.False;
            default:return false;
        }
    }
    JsonElement Decode(string endpoint,string kind,byte[] raw)
    {
        if((!Enabled(endpoint)&&!MutationEnabled(endpoint)&&!(HatchEnabled&&endpoint=="egg.hatch_preview"))||
            !endpoints.TryGetProperty(endpoint,out var schema))throw Invalid();
        var value=Raw(raw);
        if(!Valid(schema.GetProperty(kind),value))throw Invalid();
        return value;
    }
    // Explicit disposable probes. Default Enabled/Request/Response and the
    // tutorial mutation codec remain unchanged.
    internal JsonElement FixtureAction(string endpoint,string kind,byte[] raw)
    {
        if(kind!="request"&&kind!="response")throw Invalid();
        JsonElement schema;
        if(endpoint is "battle.resolve" or "building.create" or "building.upgrade" or "quest.claim")schema=endpoints.GetProperty(endpoint);
        else if(inventoryFixtures.ValueKind==JsonValueKind.Object&&InventoryFixtureEndpoints.Contains(endpoint,StringComparer.Ordinal))schema=inventoryFixtures.GetProperty(endpoint);
        else throw Invalid();
        var value=Raw(raw);
        if(!Valid(schema.GetProperty(kind),value))throw Invalid();
        return value;
    }
    public JsonElement Request(string endpoint,byte[] raw)=>Decode(endpoint,"request",raw);
    public JsonElement Response(string endpoint,byte[] raw)
    {
        var receipt=Decode(endpoint,"response",raw);
        if(endpoint=="building.collect_all"&&receipt.GetProperty("status").GetString()=="committed")
            ValidateHarvest(receipt);
        return receipt;
    }

    // These sums check the event internally. Only the next read can publish balances.
    static void ValidateHarvest(JsonElement receipt)
    {
        var result=receipt.GetProperty("result");
        var seen=new HashSet<string>(StringComparer.Ordinal);
        var totals=new Dictionary<string,long>(StringComparer.Ordinal);
        foreach(var row in result.GetProperty("entries").EnumerateArray())
        {
            string id=row.GetProperty("building_id").GetString()!;
            string resource=row.GetProperty("resource_id").GetString()!;
            long amount=row.GetProperty("collected").GetInt64();
            totals.TryGetValue(resource,out long current);
            if(string.IsNullOrWhiteSpace(id)||!seen.Add(id)||amount<=0||
                amount>SessionBarrier.MaxWireInteger-current)throw Invalid();
            totals[resource]=current+amount;
        }
        var ledgers=receipt.GetProperty("ledger_ids");
        if(ledgers.GetArrayLength()!=seen.Count||ledgers.EnumerateArray().Any(id=>string.IsNullOrWhiteSpace(id.GetString())))
            throw Invalid();
        foreach(var delta in result.GetProperty("wallet_delta").EnumerateArray())
        {
            string resource=delta.GetProperty("resource_id").GetString()!;
            if(!totals.TryGetValue(resource,out long amount)||amount!=delta.GetProperty("amount").GetInt64())throw Invalid();
            totals.Remove(resource);
        }
        if(totals.Count!=0)throw Invalid();
    }

    internal void ValidateResult(PendingCommand command,JsonElement receipt)
    {
        if(SessionBarrier.IsHatchMutation(command.Endpoint))
        {
            long revision=receipt.GetProperty("revision").GetInt64();
            if(revision<command.ExpectedRevision)throw Invalid();
            if(receipt.GetProperty("status").GetString()!="committed")return;
            if(revision!=command.ExpectedRevision+1||receipt.GetProperty("ledger_ids").GetArrayLength()!=0)throw Invalid();
            var hatch=receipt.GetProperty("result");
            if(command.Endpoint=="egg.hatch_start")
            {
                var job=hatch.GetProperty("job");
                if(!hatch.GetProperty("reserved_owned_slot").GetBoolean()||
                    job.GetProperty("config_version").GetInt64()!=command.ConfigVersion||
                    string.IsNullOrWhiteSpace(job.GetProperty("job_id").GetString())||
                    Time(job.GetProperty("ready_at"))<Time(receipt.GetProperty("server_time")))throw Invalid();
            }
            else
            {
                var counts=hatch.GetProperty("counts");
                long owned=counts.GetProperty("owned").GetInt64(), active=counts.GetProperty("active").GetInt64();
                if(string.IsNullOrWhiteSpace(hatch.GetProperty("dragon_id").GetString())||
                    string.IsNullOrWhiteSpace(hatch.GetProperty("species_id").GetString())||active>owned||
                    (hatch.GetProperty("destination").GetString()=="active"?active==0:owned==active))throw Invalid();
            }
            return;
        }
        if(command.Endpoint!="dragon.feed"||receipt.GetProperty("status").GetString()!="committed")return;
        var sent=Raw(command.CopyPayload());
        var result=receipt.GetProperty("result");
        if(result.GetProperty("dragon_id").GetString()!=sent.GetProperty("dragon_id").GetString()||
            result.GetProperty("consumed_food").GetInt64()!=sent.GetProperty("food_qty").GetInt64()||
            result.GetProperty("xp_granted").GetInt64()!=result.GetProperty("consumed_food").GetInt64()||
            result.GetProperty("satiety_after_milli").GetInt64()<result.GetProperty("satiety_before_milli").GetInt64())throw Invalid();
    }
    public byte[] Mutation(DispatchTicket ticket)
    {
        var cmd=ticket.Command;
        if(cmd==null||ticket.Binding.Uid!=cmd.Uid||ticket.Binding.Epoch<1)throw Invalid();
        var payload=Raw(cmd.CopyPayload());
        var bytes=JsonSerializer.SerializeToUtf8Bytes(new {request_id=cmd.RequestId,session_epoch=ticket.Binding.Epoch,
            config_version=cmd.ConfigVersion,expected_revision=cmd.ExpectedRevision,payload});
        _=Request(cmd.Endpoint,bytes);
        return bytes;
    }
    // Validate before persisting a new pending payload; no command ID is reserved here.
    public void ValidatePayload(string endpoint,byte[] bytes)
    {
        if(!MutationEnabled(endpoint))throw Invalid();
        var payload=Raw(bytes);
        _=Request(endpoint,JsonSerializer.SerializeToUtf8Bytes(new {request_id="00000000-0000-4000-8000-000000000001",
            session_epoch=1,config_version=1,expected_revision=0,payload}));
    }
}
