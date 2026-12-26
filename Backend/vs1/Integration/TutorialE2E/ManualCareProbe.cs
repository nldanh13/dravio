using System.Diagnostics;
using System.Net;
using System.Text.Json;
using WingsToLight.Core.Network;
using WingsToLight.Integration.PendingStorage;
using WingsToLight.Integration.SliceWire;

// Actual disposable HTTP/DB progression on an ordinarily provisioned account.
// The parent owns an ephemeral key and ciphertext fixture, not a device vault.
static class ManualCareProbe
{
    internal sealed class Failure(string stage) : Exception
    {
        public string Stage { get; } = stage;
    }
    static void Check(bool ok,string stage) { if(!ok) throw new Failure(stage); }
    static byte[] Bytes(object value)=>JsonSerializer.SerializeToUtf8Bytes(value);
    static string Text(JsonElement value,string field)=>value.GetProperty(field).GetString()!;
    static long Number(JsonElement value,string field)=>value.GetProperty(field).GetInt64();
    static long Food(ReadCheckpoint checkpoint)=>TutorialReadView.From(checkpoint).ResourceById("food").Amount;
    static long Level(ReadCheckpoint checkpoint,string dragon)=>TutorialReadView.From(checkpoint).ActiveDragons.Single(d=>d.Id==dragon).Level;

    public static async Task<(ReadCheckpoint Checkpoint,long Epoch,object Summary)> Run(
        LocalSliceHttp http,string origin,SliceCodec codec,LocalPasswordAuth.VerifiedLogin verifiedLogin,
        Func<Task<LocalPasswordAuth.VerifiedLogin>> signIn,ReadCheckpoint initial,
        IAccountPendingKey key,CiphertextFixture blobs,string dragon,
        PendingCommand tutorialFeed,JsonElement tutorialReceipt)
    {
        var expectations=SliceCodec.Raw(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"manual-care-expectations.json")));
        Check(Number(expectations,"format_version")==1,"expectation_version");
        long quantity=Number(expectations,"food_qty");
        long initialLevel=Number(expectations,"initial_level"),targetLevel=Number(expectations,"target_level");
        var login=verifiedLogin;
        string uid=login.Uid,token=login.AccessToken;
        long epoch=initial.Epoch;
        var state=initial;
        var store=new EncryptedPendingStore(key,blobs,codec);
        var gate=new TutorialClientSession(codec,store,state);
        gate.InstallVerifiedBinding(uid,epoch,state.Config);
        var driver=new LocalTutorialTransport(gate,http,login,epoch,"csharp-manual-care");
        async Task Refresh()
        {
            Check((await driver.Refresh()).Status==LocalTutorialTransport.Outcome.Ready,"coherent_read");
            state=gate.Checkpoint!;
        }
        DispatchTicket Start(object payload)
        {
            var bytes=Bytes(payload);
            codec.ValidatePayload("dragon.feed",bytes);
            Check(gate.TryStart("dragon.feed",bytes)&&blobs.Count==1,"saved_before_dispatch");
            Check(gate.TryDispatch(out var ticket),"dispatch");
            return ticket;
        }
        await Refresh();
        long beforeFood=Food(state);
        Check(TutorialReadView.From(state).TutorialDone&&Level(state,dragon)==initialLevel,"normal_tutorial_founder");
        Check(quantity>0&&beforeFood>=quantity,"earned_food_available");

        var original=Start(new{dragon_id=dragon,food_qty=quantity});
        var committed=await FeedProcessProbe.Send(origin,uid,token,epoch,state.Config,key,blobs,codec,
            terminateAfterCommit:true,endpoint:"dragon.feed",verifiedParent:state);
        var result=committed.GetProperty("result");
        Check(Text(result,"dragon_id")==dragon&&Number(result,"consumed_food")==quantity&&
            Number(result,"xp_granted")==quantity,"manual_receipt_matches_intent");
        Check(Number(result,"satiety_after_milli")>=Number(result,"satiety_before_milli"),"satiety_not_decreased_by_feed");
        Check(gate.TransportUnknown(original)&&store.Load(uid)!=null,"unknown_commit_retains_pending");

        // A verified new login needs explicit takeover. The encrypted command
        // retains the old gameplay identity/config/revision/payload throughout.
        string oldToken=token;
        long oldEpoch=epoch,oldRevision=state.Revision;
        login=await signIn();
        Check(login.Uid==uid&&login.AccessToken!=token,"verified_new_login");
        token=login.AccessToken;
        var handshake=new LocalSessionHandshake(codec,http,login,"csharp-manual-care");
        var challenge=await handshake.Bootstrap();
        Check(challenge.Checkpoint==null&&challenge.ExpectedPreviousEpoch==epoch,"explicit_takeover_required");
        var replacement=await handshake.Execute(handshake.Confirm(challenge));
        epoch=replacement.Epoch;
        Check(epoch==oldEpoch+1,"takeover_epoch_advanced");
        var resumed=await handshake.ReadAfterTakeover(replacement);
        Check(resumed.Ready&&Food(resumed)==beforeFood-quantity&&Level(resumed,dragon)==targetLevel,"server_progress_before_retry");
        bool denied=false;
        try { await http.Send("session.delta",Bytes(new{session_epoch=oldEpoch,config_version=state.Config,since_revision=oldRevision}),oldToken); }
        catch(HttpRequestException error) when(error.StatusCode==HttpStatusCode.Conflict) { denied=true; }
        Check(denied,"old_session_denied");

        store=new EncryptedPendingStore(key,blobs,codec);
        gate=new TutorialClientSession(codec,store,state);
        gate.InstallVerifiedBinding(uid,epoch,state.Config);
        driver=new LocalTutorialTransport(gate,http,login,epoch,"csharp-manual-care");
        Check(gate.HasPending&&!gate.CanStart,"reconstructed_pending");
        await Refresh();
        Check(gate.TryDispatch(out var retry),"retry_after_verified_read");
        Check(retry.Command.RequestId==original.Command.RequestId&&
            retry.Command.ConfigVersion==original.Command.ConfigVersion&&
            retry.Command.ExpectedRevision==original.Command.ExpectedRevision&&
            retry.Command.CopyPayload().SequenceEqual(original.Command.CopyPayload()),"sealed_identity_unchanged");
        var replay=await FeedProcessProbe.Send(origin,uid,token,epoch,state.Config,key,blobs,codec,
            terminateAfterCommit:false,endpoint:"dragon.feed",verifiedParent:state);
        Check(replay.GetRawText()==committed.GetRawText(),"exact_committed_receipt");
        Check(gate.AcceptTerminal(retry,Bytes(replay)),"recovered_terminal_accepted");
        Check(gate.HasPending&&blobs.Count==1,"receipt_requires_read");
        await Refresh();
        Check(gate.CanStart&&!gate.HasPending&&blobs.Count==0&&Food(state)==beforeFood-quantity&&
            Level(state,dragon)==targetLevel,"reconciled_without_second_debit");
        Check((await http.SendMutation(retry,token)).GetRawText()==committed.GetRawText(),"late_receipt_immutable");

        bool conflict=false;
        try
        {
            await http.Send("dragon.feed",Bytes(new{request_id=original.Command.RequestId,session_epoch=epoch,
                config_version=original.Command.ConfigVersion,expected_revision=original.Command.ExpectedRevision,
                payload=new{dragon_id=dragon,food_qty=quantity+1}}),token);
        }
        catch(HttpRequestException error) when(error.StatusCode==HttpStatusCode.Conflict) { conflict=true; }
        Check(conflict,"changed_payload_conflicts");

        async Task Rejected(object payload,string expectedError)
        {
            long before=Food(state);
            var outcome=await driver.Submit("dragon.feed",Bytes(payload));
            Check(outcome.Status==LocalTutorialTransport.Outcome.Terminal&&outcome.Receipt.HasValue,"rejection_is_terminal");
            Check(Text(outcome.Receipt!.Value,"status")=="rejected"&&
                Text(outcome.Receipt.Value,"error_code")==expectedError,"expected_rejection");
            await Refresh();
            Check(gate.CanStart&&!gate.HasPending&&Food(state)==before&&Level(state,dragon)==targetLevel,"rejection_preserves_assets");
        }
        await Refresh();
        await Rejected(new{dragon_id=dragon,food_qty=Food(state)+1},"INSUFFICIENT_FOOD");
        await Rejected(new{dragon_id=Guid.NewGuid().ToString("D"),food_qty=1L},"NOT_OWNED");

        // A different failure boundary: persist and lose transport BEFORE the
        // server sees the request, then let a real read advance its checkpoint.
        var notSent=Start(new{dragon_id=dragon,food_qty=1L});
        Check(gate.TransportUnknown(notSent),"unadmitted_pending_retained");
        var clock=Stopwatch.StartNew();
        do
        {
            Check(clock.Elapsed<TimeSpan.FromSeconds(20),"read_advances_checkpoint");
            await Task.Delay(250);
            await Refresh();
        } while(state.Revision<=notSent.Command.ExpectedRevision);
        Check(gate.TryDispatch(out var stale),"stale_pending_retry");
        Check(stale.Command.RequestId==notSent.Command.RequestId&&
            stale.Command.ExpectedRevision==notSent.Command.ExpectedRevision&&
            stale.Command.CopyPayload().SequenceEqual(notSent.Command.CopyPayload()),"stale_identity_unchanged");
        var rejected=await http.SendMutation(stale,token);
        Check(Text(rejected,"status")=="rejected"&&Text(rejected,"error_code")=="VERSION_MISMATCH","stale_unadmitted_is_terminal");
        Check(gate.AcceptTerminal(stale,Bytes(rejected)),"stale_terminal_accepted");
        await Refresh();
        Check(gate.CanStart&&!gate.HasPending&&blobs.Count==0,"stale_pending_reconciled");
        Check((await http.SendMutation(stale,token)).GetRawText()==rejected.GetRawText(),"stale_rejection_replays");

        var oldTutorial=await http.Send("tutorial.feed",Bytes(new{request_id=tutorialFeed.RequestId,session_epoch=epoch,
            config_version=tutorialFeed.ConfigVersion,expected_revision=tutorialFeed.ExpectedRevision,
            payload=SliceCodec.Raw(tutorialFeed.CopyPayload())}),token);
        Check(oldTutorial.GetRawText()==tutorialReceipt.GetRawText(),"original_tutorial_receipt_preserved");
        await Refresh();
        Check(Food(state)==beforeFood-quantity&&Level(state,dragon)==targetLevel,"final_assets");
        return(state,epoch,new{
            food_qty=quantity,food_before=beforeFood,food_after=Food(state),initial_level=initialLevel,target_level=targetLevel,
            earned_progression=true,committed_process_recovered=true,explicit_takeover=true,old_session_denied=true,
            original_identity_preserved=true,exact_receipt_replay=true,payload_conflict=true,
            insufficient_food=true,unowned_dragon=true,unadmitted_stale_reconciled=true,tutorial_receipt_preserved=true,
            rejected=3,
            limits="Disposable .NET/HTTP/DB; parent retains ephemeral key/ciphertext. No DPAPI or device acceptance."
        });
    }
}
