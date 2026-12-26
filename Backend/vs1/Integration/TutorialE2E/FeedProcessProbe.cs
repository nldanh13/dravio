using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using WingsToLight.Core.Network;
using WingsToLight.Integration.PendingStorage;
using WingsToLight.Integration.SliceWire;

// CI only: authenticated parent holds the ephemeral key and encrypted command.
// Separate transport children reconstruct and dispatch it against real local HTTP.
// No credentials, keys, JWTs or receipts in arguments, files or CI stdout.
static class FeedProcessProbe
{
    const string Slot="pending-command-v1";
    static void Check(bool ok,string stage){if(!ok)throw new InvalidOperationException(stage);}
    static byte[] Bytes(object value)=>JsonSerializer.SerializeToUtf8Bytes(value);
    static string Text(JsonElement value,string field)=>value.GetProperty(field).GetString()!;
    static long Number(JsonElement value,string field)=>value.GetProperty(field).GetInt64();
    public static async Task<JsonElement> Send(string origin,string uid,string token,long epoch,long config,
        IAccountPendingKey keys,IAtomicPendingBlobStore blobs,SliceCodec codec,bool terminateAfterCommit,
        string endpoint="tutorial.feed",ReadCheckpoint? verifiedParent=null)
    {
        Check(endpoint is "tutorial.feed" or "dragon.feed","allowed feed endpoint");
        bool manual=endpoint=="dragon.feed";
        Check(!manual||(verifiedParent!=null&&verifiedParent.Ready&&verifiedParent.Uid==uid&&
            verifiedParent.Epoch==epoch&&verifiedParent.Config==config),"verified parent checkpoint");
        // The manual-care child is transport-only. Reuse the authenticated
        // parent's validated read; an extra bootstrap here could advance the
        // server revision after the parent has already sealed the command.
        object? parentRead=manual?new{
            status="ready",
            server_time=DateTimeOffset.FromUnixTimeMilliseconds(verifiedParent!.ServerTimeMilliseconds)
                .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'",System.Globalization.CultureInfo.InvariantCulture),
            session_epoch=verifiedParent.Epoch,config_version=verifiedParent.Config,
            revision=verifiedParent.Revision,snapshot=verifiedParent.Snapshot
        }:null;
        var encrypted=blobs.Read(uid,Slot)??throw new InvalidOperationException("Missing encrypted command");
        var key=keys.CopyExistingKey(uid);
        byte[]? input=null;
        try
        {
            input=Bytes(new{origin,uid,token,epoch,config,key,encrypted,endpoint,parent_read=parentRead,terminate=terminateAfterCommit});
            var info=new ProcessStartInfo("dotnet"){
                UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,
                RedirectStandardError=true,CreateNoWindow=true
            };
            info.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
            info.ArgumentList.Add("--feed-process-probe");
            using var child=Process.Start(info)??throw new InvalidOperationException("Cannot start feed process");
            try
            {
                using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(45));
                await child.StandardInput.BaseStream.WriteAsync(input.AsMemory(),deadline.Token);
                child.StandardInput.Close();
                var line=await child.StandardOutput.ReadLineAsync(deadline.Token)
                    ??throw new InvalidOperationException("Feed process returned no receipt");
                var receipt=codec.Response(endpoint,System.Text.Encoding.UTF8.GetBytes(line));
                Check(Text(receipt,"status")=="committed","feed committed");
                if(terminateAfterCommit)
                {
                    Check(!child.HasExited,"commit child must be alive");
                    child.Kill(entireProcessTree:true);
                    await child.WaitForExitAsync(deadline.Token);
                    Check(child.ExitCode!=0,"abrupt process termination");
                }
                else
                {
                    await child.WaitForExitAsync(deadline.Token);
                    Check(child.ExitCode==0,"recovery child succeeded");
                }
                return receipt;
            }
            finally
            {
                if(!child.HasExited)
                {
                    child.Kill(entireProcessTree:true);
                    await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
                }
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            if(input!=null)CryptographicOperations.ZeroMemory(input);
        }
    }
    public static async Task Child(JsonElement input)
    {
        var uid=Text(input,"uid");var token=Text(input,"token");
        var endpoint=Text(input,"endpoint");
        Check(endpoint is "tutorial.feed" or "dragon.feed","allowed feed endpoint");
        bool manual=endpoint=="dragon.feed";
        var epoch=Number(input,"epoch");var config=Number(input,"config");
        var key=input.GetProperty("key").GetBytesFromBase64();
        try
        {
            Check(key.Length==32,"fixture key size");
            var encrypted=input.GetProperty("encrypted").GetBytesFromBase64();
            var codec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")),allowLocalP1:manual);
            using var http=new LocalSliceHttp(new Uri(Text(input,"origin")),codec);
            var blobs=new CiphertextFixture();
            Check(blobs.TryCreate(uid,Slot,encrypted),"restore ciphertext");
            var store=new EncryptedPendingStore(new ChildKey(uid,key),blobs,codec);
            var gate=new SessionBarrier(store,allowLocalP1:manual);
            var binding=gate.InstallVerifiedBinding(uid,epoch);
            Check(gate.HasPending&&!gate.StorageBlocked&&!gate.CanStart,"reconstructed pending");
            var ready=manual?input.GetProperty("parent_read"):
                await http.Send("session.bootstrap",Bytes(new{protocol_version=1,app_version="csharp-local-test"}),token);
            var checkpoint=ReadCheckpoint.Accept(codec,uid,"session.bootstrap",Bytes(ready),epoch,config);
            Check(checkpoint.Ready&&gate.AcceptRead(binding,checkpoint.Config,checkpoint.Revision,true),"verified parent binding");
            Check(gate.TryDispatch(out var ticket),"dispatch restored command");
            Check(ticket.Command.Endpoint==endpoint,"expected feed only");
            var receipt=await http.SendMutation(ticket,token);
            Check(Text(receipt,"status")=="committed","real server receipt");
            Console.WriteLine(receipt.GetRawText());
            Console.Out.Flush();
            // Parent discards the acknowledgement as a gameplay event and kills
            // the child here, before it can reconcile or delete the command.
            if(input.GetProperty("terminate").GetBoolean())await Task.Delay(Timeout.InfiniteTimeSpan);
        }
        finally{CryptographicOperations.ZeroMemory(key);}
    }
    sealed class ChildKey(string uid,byte[] key):IAccountPendingKey
    {
        public byte[] CopyExistingKey(string account)=>account==uid?(byte[])key.Clone():throw new CryptographicException("Wrong fixture UID");
    }
}
