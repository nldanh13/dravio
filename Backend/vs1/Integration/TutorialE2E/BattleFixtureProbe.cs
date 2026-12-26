using System.Net;
using System.Text.Json;
using WingsToLight.Integration.SliceWire;

// Explicit lifecycle-only probe; no engine, synthetic fixture team, no grants.
// The Node parent coordinates the private worker after the competing request.
internal static class BattleFixtureProbe
{
    static void Check(bool ok,string label)
    { if(!ok)throw new InvalidOperationException(label); }
    static string Text(JsonElement e,string key)=>e.GetProperty(key).GetString()!;
    static byte[] Bytes(object o)=>JsonSerializer.SerializeToUtf8Bytes(o);
    static async Task Denied(Func<Task<JsonElement>> send,HttpStatusCode status)
    {
        try { await send(); }
        catch(HttpRequestException e) when(e.StatusCode==status){return;}
        throw new InvalidOperationException("Expected fixture denial");
    }
    internal static async Task Run(JsonElement input)
    {
        Check(Text(input,"scope")=="disposable_battle_lifecycle_only","scope");
        var codec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")));
        using var http=new LocalSliceHttp(new Uri(Text(input,"origin")),codec);
        using var disabled=new LocalSliceHttp(new Uri(Text(input,"disabled_origin")),codec);
        using var auth=new LocalPasswordAuth(new Uri(Text(input,"auth_base")),Text(input,"auth_public_key"));
        var login=await auth.Login(Text(input,"email"),Text(input,"password"));
        Check(login.Uid==Text(input,"uid"),"uid");
        var handshake=new LocalSessionHandshake(codec,http,login,"csharp-battle-fixture");
        var initial=(await handshake.Bootstrap()).Checkpoint??throw new InvalidOperationException("No checkpoint");
        var before=TutorialReadView.From(initial);
        Check(initial.Epoch==1&&initial.Config==1&&initial.Revision==0&&before.ServerReady,"initial ready");
        long epoch=initial.Epoch;
        string dragon=Text(input,"fixture_dragon_id");
        object Payload(string stage,string priority="nearest")=>new{stage_id=stage,
            lineup=new[]{new{dragon_id=dragon,position=0}},
            tactics=new[]{new{dragon_id=dragon,target_priority=priority,skill_order=Array.Empty<string>()}}};
        byte[] Request(string id,object payload,long ep,long revision=0)=>Bytes(new{request_id=id,session_epoch=ep,
            config_version=initial.Config,expected_revision=revision,payload});
        async Task<JsonElement> Send(string id,object payload,long ep,string token,long rev=0)
        {
            var result=await http.SendBattleFixture(Request(id,payload,ep,rev),token);
            Check(Text(result,"request_id")==id,"identity");return result;
        }
        await Denied(()=>disabled.SendBattleFixture(Request(Guid.NewGuid().ToString("D"),Payload("PVE_001"),epoch),login.AccessToken),HttpStatusCode.NotFound);
        // The default codec still blocks battle even on this explicit stack.
        try
        {
            codec.Request("battle.resolve",Request(Guid.NewGuid().ToString("D"),Payload("PVE_001"),epoch));
            throw new InvalidOperationException("Default codec unexpectedly enabled battle");
        }
        catch(FormatException){}
        foreach(string stage in new[]{"PVE_001","PVE_002","PVE_003","PVE_004"})
        {
            var payload=Payload(stage);var id=Guid.NewGuid().ToString("D");
            var pending=await Send(id,payload,epoch,login.AccessToken);
            Check(Text(pending,"status")=="pending"&&pending.EnumerateObject().Count()==4,"pending fields");
            var battle=Text(pending,"battle_id");
            var delay=pending.GetProperty("retry_after_ms").GetInt32();
            Check(delay==1000,"fixture poll delay");
            await Task.Delay(delay);
            var duplicate=await Send(id,payload,epoch,login.AccessToken);
            Check(Text(duplicate,"battle_id")==battle&&Text(duplicate,"status")=="pending","pending replay");
            await Denied(()=>Send(id,Payload(stage,"strongest"),epoch,login.AccessToken),HttpStatusCode.Conflict);
            await Denied(()=>Send(id,payload,epoch,login.AccessToken,1),HttpStatusCode.Conflict);
            var busy=await Send(Guid.NewGuid().ToString("D"),payload,epoch,login.AccessToken);
            Check(Text(busy,"status")=="rejected"&&Text(busy,"error_code")=="BATTLE_BUSY"&&
                busy.GetProperty("revision").GetInt64()==initial.Revision,"busy transient");
            // Parent starts the private claim/fence/abort only after this marker.
            Console.WriteLine("BATTLE_FIXTURE_WORKER "+stage);
            if(stage=="PVE_001")
            {
                var old=login;
                login=await auth.Login(Text(input,"email"),Text(input,"password"));
                Check(login.Uid==old.Uid,"takeover uid");
                handshake=new LocalSessionHandshake(codec,http,login,"csharp-battle-fixture");
                var challenge=await handshake.Bootstrap();
                Check(challenge.ExpectedPreviousEpoch==epoch&&challenge.Checkpoint==null,"challenge");
                var changed=await handshake.Execute(handshake.Confirm(challenge));
                var fresh=await handshake.ReadAfterTakeover(changed);
                Check(fresh.Epoch==epoch+1&&fresh.Revision==initial.Revision,"explicit takeover");
                await Denied(()=>Send(id,payload,epoch,old.AccessToken),HttpStatusCode.Conflict);
                epoch=fresh.Epoch;
            }
            JsonElement terminal=default;
            for(int poll=0;poll<25;poll++)
            {
                await Task.Delay(delay);
                var result=await Send(id,payload,epoch,login.AccessToken);
                if(Text(result,"status")=="rejected"){terminal=result;break;}
                Check(Text(result,"status")=="pending"&&Text(result,"battle_id")==battle,"poll identity");
            }
            Check(terminal.ValueKind==JsonValueKind.Object&&Text(terminal,"error_code")=="BATTLE_ABORTED"&&
                terminal.GetProperty("revision").GetInt64()==initial.Revision&&!terminal.TryGetProperty("result",out _),"abort not loss");
            var replay=await Send(id,payload,epoch,login.AccessToken);
            Check(replay.GetRawText()==terminal.GetRawText(),"terminal exact replay");
            var cp=(await handshake.Bootstrap()).Checkpoint??throw new InvalidOperationException("No ready read");
            var after=TutorialReadView.From(cp);
            Check(cp.Revision==initial.Revision&&after.ServerReady&&after.CompletedSteps.SequenceEqual(before.CompletedSteps)&&
                after.Wallet.All(w=>before.ResourceById(w.Id).Amount==w.Amount&&before.ResourceById(w.Id).Reserved==w.Reserved),
                "no wallet/revision effects");
            var delta=await http.Send("session.delta",Bytes(new{session_epoch=epoch,config_version=initial.Config,since_revision=initial.Revision}),login.AccessToken);
            Check(delta.GetProperty("revision").GetInt64()==initial.Revision&&Text(delta,"status")=="delta"&&
                delta.GetProperty("changes").GetArrayLength()==0,"no delta effects");
            Console.WriteLine("BATTLE_FIXTURE_PASS "+stage);
        }
    }
}
