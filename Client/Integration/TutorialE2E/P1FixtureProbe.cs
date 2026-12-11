using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dravio.Integration.SliceWire;

// Test-only P1 shapes over real local Auth/HTTP. Inventory remains outside the
// default tutorial pending-command codec and the production/Unity allowlists.
internal static class P1FixtureProbe
{
    static string stage="initialization";
    static void Check(bool value,string label)
    {
        if(value)return;
        // All labels are authored below; never print input, payload, auth or
        // response values while diagnosing a failed integration stage.
        Console.Error.WriteLine("P1 fixture assertion: "+label);
        throw new InvalidOperationException("P1 fixture assertion failed");
    }
    static byte[] Bytes(object value)=>JsonSerializer.SerializeToUtf8Bytes(value);
    static string Text(JsonElement value,string key)=>value.GetProperty(key).GetString()!;
    static long Number(JsonElement value,string key)=>value.GetProperty(key).GetInt64();
    static async Task Denied(Func<Task<JsonElement>> send,HttpStatusCode expected)
    {
        try{await send();}catch(HttpRequestException e)when(e.StatusCode==expected){return;}
        throw new InvalidOperationException("Expected fixture transport denial");
    }
    internal static async Task Run(JsonElement input,bool gearOnly)
    {
        try{await RunCore(input,gearOnly);}
        catch{Console.Error.WriteLine("P1 fixture failed during "+stage);throw;}
    }
    static async Task RunCore(JsonElement input,bool gearOnly)
    {
        stage="candidate schema and login";
        Check(Text(input,"scope")=="disposable_inventory_only","fixture scope");
        var codec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")),
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"p1-fixture-schema.json")));
        using var http=new LocalSliceHttp(new Uri(Text(input,"origin")),codec);
        using var auth=new LocalPasswordAuth(new Uri(Text(input,"auth_base")),Text(input,"auth_public_key"));
        var login=await auth.Login(Text(input,"email"),Text(input,"password"));
        Check(login.Uid==Text(input,"uid"),"verified UID");
        var handshake=new LocalSessionHandshake(codec,http,login,"csharp-p1-fixture");
        var challenge=await handshake.Bootstrap();
        Check(challenge.Checkpoint==null&&challenge.ExpectedPreviousEpoch==Number(input,"previous_epoch"),"explicit fixture takeover");
        var changed=await handshake.Execute(handshake.Confirm(challenge));
        var checkpoint=await handshake.ReadAfterTakeover(changed);
        Check(checkpoint.Ready&&TutorialReadView.From(checkpoint).TutorialDone,"completed tutorial projection");
        var dragon=TutorialReadView.From(checkpoint).ActiveDragons.Single();
        var dragonId=dragon.Id;
        var saved=new List<(string Endpoint,byte[] Request,JsonElement Receipt)>();
        int exactRetries=0,commits=0,rejections=0;
        long Gold()=>TutorialReadView.From(checkpoint).ResourceById("gold").Amount;
        async Task Refresh()
        {
            stage="authoritative delta";
            var response=await http.Send("session.delta",Bytes(new{session_epoch=checkpoint.Epoch,
                config_version=checkpoint.Config,since_revision=checkpoint.Revision}),login.AccessToken);
            checkpoint=ReadCheckpoint.Accept(codec,login.Uid,"session.delta",Bytes(response),checkpoint.Epoch,checkpoint.Config,checkpoint);
            Check(checkpoint.Ready,"coherent authoritative delta");
        }
        byte[] Request(object payload)=>Bytes(new{request_id=Guid.NewGuid().ToString("D"),session_epoch=checkpoint.Epoch,
            config_version=checkpoint.Config,expected_revision=checkpoint.Revision,payload});
        async Task<(JsonElement Receipt,byte[] Request)> Mutate(string endpoint,object payload,string? error=null)
        {
            stage="mutation "+endpoint;
            long before=checkpoint.Revision;
            var request=Request(payload);
            var result=await http.SendInventoryFixture(endpoint,request,login.AccessToken);
            Check(Text(result,"request_id")==Text(SliceCodec.Raw(request),"request_id"),"receipt identity "+endpoint);
            Check(Text(result,"status")== (error==null?"committed":"rejected"),"terminal "+endpoint);
            if(error==null){Check(Number(result,"revision")==before+1,"one mutation revision "+endpoint);commits++;}
            else{Check(Text(result,"error_code")==error&&Number(result,"revision")==before,"rejected no mutation "+endpoint);rejections++;}
            var duplicate=await http.SendInventoryFixture(endpoint,request,login.AccessToken);
            Check(duplicate.GetRawText()==result.GetRawText(),"same request receipt "+endpoint);exactRetries++;
            saved.Add((endpoint,request,result));
            await Refresh();
            Check(checkpoint.Revision>=Number(result,"revision"),"read includes receipt "+endpoint);
            return (result,request);
        }
        async Task<JsonElement> Preview(string endpoint,object payload)
        {
            stage="preview "+endpoint;
            var response=await http.SendInventoryFixture(endpoint,Bytes(new{session_epoch=checkpoint.Epoch,
                config_version=checkpoint.Config,payload}),login.AccessToken);
            Check(Text(response,"status")=="ok"&&Number(response,"revision")==checkpoint.Revision,"preview revision");
            var result=response.GetProperty("result");
            Check(result.GetProperty("eligible").GetBoolean()&&result.GetProperty("requirements").GetArrayLength()==0,"eligible preview");
            Check(SliceCodec.Time(result.GetProperty("expires_at"))>SliceCodec.Time(response.GetProperty("server_time")),"future preview expiry");
            return result;
        }
        long GoldCost(JsonElement preview)=>preview.GetProperty("cost").GetProperty("resources").EnumerateArray()
            .Where(r=>Text(r,"resource_id")=="gold").Sum(r=>Number(r,"amount"));

        if(gearOnly)
        {
            Check(dragon.Level==Number(input,"equip_level"),"explicit synthetic equip-level fixture");
            string gear=Text(input,"gear_id"),slot=Text(input,"gear_slot");
            long before=Gold();
            var equipped=(await Mutate("gear.equip",new{dragon_id=dragonId,gear_id=gear,slot})).Receipt.GetProperty("result");
            Check(equipped.GetProperty("gear_ids").GetArrayLength()==3&&equipped.GetProperty("gear_ids")[0].GetString()==gear&&
                equipped.GetProperty("gear_ids")[1].ValueKind==JsonValueKind.Null&&equipped.GetProperty("gear_ids")[2].ValueKind==JsonValueKind.Null,"ordered equipped gear tuple");
            await Mutate("gear.equip",new{dragon_id=dragonId,gear_id=gear,slot},"GEAR_ALREADY_EQUIPPED");
            var unequipped=(await Mutate("gear.unequip",new{dragon_id=dragonId,slot})).Receipt.GetProperty("result");
            Check(unequipped.GetProperty("gear_ids").EnumerateArray().All(x=>x.ValueKind==JsonValueKind.Null),"all slots cleared");
            await Mutate("gear.unequip",new{dragon_id=dragonId,slot},"GEAR_NOT_EQUIPPED");
            Check(Gold()==before,"equip is not a resource charge");
        }
        else
        {
            Check(dragon.Level==2,"normal fixture remains tutorial level two");
            string skill=Text(input,"skill_id"),scroll=Text(input,"scroll_id"),recipe=Text(input,"recipe_id");
            var learned=(await Mutate("skill.learn",new{dragon_id=dragonId,skill_id=skill,scroll_id=scroll})).Receipt.GetProperty("result");
            Check(Number(learned,"level")==1&&Number(learned,"scroll_consumed")==1,"learn consumes exactly one scroll");
            var upgraded=(await Mutate("skill.upgrade",new{dragon_id=dragonId,skill_id=skill,target_level=2})).Receipt.GetProperty("result");
            Check(Number(upgraded,"level")==2&&Number(upgraded,"books_consumed")==Number(input,"book_cost"),"pinned upgrade books");
            var stale=await Preview("craft.preview",new{recipe_id=recipe,quantity=1});
            await Mutate("skill.equip",new{dragon_id=dragonId,skill_ids=new[]{skill}});
            Check(TutorialReadView.From(checkpoint).ActiveDragons.Single().EquippedSkillIds.SequenceEqual(new[]{skill}),"skill in authoritative delta");
            await Mutate("craft.commit",new{recipe_id=recipe,quantity=1,preview_id=Text(stale,"preview_id")},"PREVIEW_EXPIRED");

            var previousEpoch=checkpoint.Epoch;
            var previousToken=login.AccessToken;
            var epochQuote=await Preview("craft.preview",new{recipe_id=recipe,quantity=1});
            var previousCheckpoint=checkpoint;
            stage="preview binding takeover";
            login=await auth.Login(Text(input,"email"),Text(input,"password"));
            Check(login.Uid==previousCheckpoint.Uid,"takeover account");
            handshake=new LocalSessionHandshake(codec,http,login,"csharp-p1-fixture");
            challenge=await handshake.Bootstrap();
            Check(challenge.ExpectedPreviousEpoch==previousEpoch&&challenge.Checkpoint==null,"second explicit takeover");
            changed=await handshake.Execute(handshake.Confirm(challenge));
            checkpoint=await handshake.ReadAfterTakeover(changed);
            Check(checkpoint.Epoch==previousEpoch+1&&checkpoint.Revision>=previousCheckpoint.Revision,"new bound snapshot");
            await Denied(()=>http.Send("session.delta",Bytes(new{session_epoch=previousEpoch,config_version=checkpoint.Config,
                since_revision=previousCheckpoint.Revision}),previousToken),HttpStatusCode.Conflict);
            await Mutate("craft.commit",new{recipe_id=recipe,quantity=1,preview_id=Text(epochQuote,"preview_id")},"PREVIEW_EXPIRED");

            var quote=await Preview("craft.preview",new{recipe_id=recipe,quantity=1});
            Check(Text(quote,"output_definition_id")==Text(input,"gear_definition_id")&&Number(quote,"output_quantity")==1,"pinned recipe output");
            long before=Gold();
            var craft=await Mutate("craft.commit",new{recipe_id=recipe,quantity=1,preview_id=Text(quote,"preview_id")});
            Check(Gold()==before-GoldCost(quote),"one authoritative craft debit");
            var grants=craft.Receipt.GetProperty("result").GetProperty("grants");
            Check(grants.GetProperty("gear_instance_ids").GetArrayLength()==1,"one crafted gear identity");
            string gear=grants.GetProperty("gear_instance_ids")[0].GetString()!;
            var conflict=JsonNode.Parse(craft.Request)!;conflict["payload"]!["quantity"]=2;
            await Denied(()=>http.SendInventoryFixture("craft.commit",Bytes(conflict),login.AccessToken),HttpStatusCode.Conflict);
            await Mutate("craft.commit",new{recipe_id=recipe,quantity=1,preview_id=Text(quote,"preview_id")},"PREVIEW_EXPIRED");

            var enhance=await Preview("gear.enhance_preview",new{gear_id=gear,target_level=1});
            Check(Number(enhance,"success_probability_bp")==10000,"deterministic first enhance");
            before=Gold();
            var enhanced=(await Mutate("gear.enhance",new{gear_id=gear,target_level=1,preview_id=Text(enhance,"preview_id")})).Receipt.GetProperty("result");
            Check(Text(enhanced,"outcome")=="success"&&Number(enhanced,"level")==1&&Number(enhanced,"pity_failures")==0,"enhance result");
            Check(Gold()==before-GoldCost(enhance),"one authoritative enhance debit");
            await Mutate("gear.equip",new{dragon_id=dragonId,gear_id=gear,slot=Text(input,"gear_slot")},"LEVEL_INVALID");

            before=Gold();
            string mail=Text(input,"mail_entitlement_id");
            var claimed=(await Mutate("mail.claim",new{entitlement_id=mail})).Receipt.GetProperty("result");
            Check(claimed.GetProperty("grants").GetProperty("resources").EnumerateArray().Single(r=>Text(r,"resource_id")=="gold")
                .GetProperty("amount").GetInt64()==Number(input,"mail_gold"),"earned daily mail reward");
            Check(Gold()==before+Number(input,"mail_gold"),"one authoritative mail grant");
            await Mutate("mail.claim",new{entitlement_id=mail},"ALREADY_CLAIMED");
        }
        // Replays after later state changes and a new binding preserve the old
        // payload/config/revision/request ID. Only transport epoch is rebound.
        long finalGold=Gold();
        foreach(var savedRequest in saved)
        {
            stage="late receipt replay "+savedRequest.Endpoint;
            var rebound=JsonNode.Parse(savedRequest.Request)!;rebound["session_epoch"]=checkpoint.Epoch;
            var replay=await http.SendInventoryFixture(savedRequest.Endpoint,Bytes(rebound),login.AccessToken);
            Check(replay.GetRawText()==savedRequest.Receipt.GetRawText(),"late immutable receipt "+savedRequest.Endpoint);exactRetries++;
        }
        await Refresh();Check(Gold()==finalGold,"replays do not debit or grant");
        Console.WriteLine(JsonSerializer.Serialize(new{status="PASS",scope="disposable_inventory_only",phase=gearOnly?"seeded_gear_equip":"tutorial_inventory",
            commits,rejections,exact_retries=exactRetries,epoch=checkpoint.Epoch,revision=checkpoint.Revision,
            authoritative_wallet_and_skills=true,full_bag_projection=false,seeded_level=gearOnly,unity_or_production=false}));
    }
}
