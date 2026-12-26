using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using WingsToLight.Core.Network;
using WingsToLight.Integration.PendingStorage;
using WingsToLight.Integration.SliceWire;

// Disposable .NET subprocess test, not a production filesystem/key vault.
// The parent keeps an ephemeral key and passes it only through redirected stdin.
static class ProcessRecoveryProbe
{
    const string Uid="10000000-0000-4000-8000-000000000003";
    const string Slot="pending-command-v1";
    static readonly byte[] Payload=Encoding.UTF8.GetBytes("{ \"dragon_id\" : \"DRG_restart_probe\" }");
    static void Check(bool ok,string stage){if(!ok)throw new InvalidOperationException(stage);}
    static Process Start(string root,string mode)
    {
        var info=new ProcessStartInfo("dotnet"){
            UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,
            RedirectStandardError=true,CreateNoWindow=true
        };
        info.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        info.ArgumentList.Add("--process-recovery");
        info.ArgumentList.Add(mode);
        info.ArgumentList.Add(root);
        return Process.Start(info)??throw new InvalidOperationException("Cannot launch fixture child");
    }
    static async Task<string> Line(Process child)=>
        await child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(30))
        ??throw new InvalidOperationException("Child exited before checkpoint");
    static async Task Stop(Process child)
    {
        if(!child.HasExited)child.Kill(entireProcessTree:true);
        await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
    }
    public static async Task Run()
    {
        var root=Directory.CreateTempSubdirectory("wings-pending-process-");
        var key=RandomNumberGenerator.GetBytes(32);
        try
        {
            string id;
            using(var first=Start(root.FullName,"save"))
            {
                try
                {
                    await first.StandardInput.WriteLineAsync(Convert.ToBase64String(key));
                    await first.StandardInput.FlushAsync();
                    id=await Line(first);
                    Check(Guid.TryParseExact(id,"D",out _),"child request identity");
                    Check(!first.HasExited,"save child must be alive before termination");
                }
                finally{await Stop(first);}
            }
            // Original process is gone. Only ciphertext is in the temporary directory.
            var files=Directory.GetFiles(root.FullName);
            Check(files.Length==1,"one ciphertext file after kill");
            var ciphertext=File.ReadAllBytes(files[0]);
            Check(!Encoding.UTF8.GetString(ciphertext).Contains("DRG_restart_probe")&&
                !Encoding.UTF8.GetString(ciphertext).Contains(id),"no clear request in fixture");
            using(var second=Start(root.FullName,"recover"))
            {
                try
                {
                    await second.StandardInput.WriteLineAsync(Convert.ToBase64String(key));
                    await second.StandardInput.WriteLineAsync(id);
                    second.StandardInput.Close();
                    Check(await Line(second)=="RECOVERED","new process reconciled exact request");
                    await second.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
                    Check(second.ExitCode==0,"recovery child exit");
                }
                finally{await Stop(second);}
            }
            Check(Directory.GetFiles(root.FullName).Length==0,"no pending after coherent read");
            Console.WriteLine("PASS encrypted pending survives killed .NET process; exact retry and coherent deletion (synthetic read/receipt)");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            root.Delete(recursive:true);
        }
    }
    public static async Task Child(string[] args)
    {
        Check(args.Length==3&&args[0]=="--process-recovery"&&
            (args[1]=="save"||args[1]=="recover"),"fixture mode");
        var root=Path.GetFullPath(args[2]);
        Check(Path.GetFileName(root).StartsWith("wings-pending-process-",StringComparison.Ordinal)&&Directory.Exists(root),"fixture directory");
        var raw=Convert.FromBase64String(await Console.In.ReadLineAsync()??throw new InvalidOperationException("Missing fixture key"));
        try
        {
            Check(raw.Length==32,"fixture key length");
            var codec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")));
            var store=new EncryptedPendingStore(new FixtureKey(raw),new FixtureDisk(root),codec);
            var gate=new SessionBarrier(store);
            if(args[1]=="save")
            {
                var binding=gate.InstallVerifiedBinding(Uid,1);
                Check(gate.AcceptRead(binding,1,9,true)&&gate.CanStart,"initial binding");
                Check(gate.TryStart("tutorial.feed",Payload),"save before dispatch");
                Check(gate.TryDispatch(out var ticket),"first dispatch");
                // The parent kills us after this line; no graceful cleanup of the pending slot.
                Console.WriteLine(ticket.Command.RequestId);
                Console.Out.Flush();
                await Console.In.ReadLineAsync();
                throw new InvalidOperationException("Expected abrupt termination");
            }
            var expected=await Console.In.ReadLineAsync();
            var rebound=gate.InstallVerifiedBinding(Uid,2);
            Check(gate.HasPending&&gate.Revision==9&&!gate.CanStart,"reloaded floor");
            Check(!gate.AcceptRead(rebound,1,8,true)&&!gate.TryDispatch(out _),"stale read");
            Check(gate.AcceptRead(rebound,1,10,true),"fresh read");
            Check(gate.TryDispatch(out var retry),"recovered dispatch");
            Check(retry.Command.RequestId==expected&&retry.Command.Endpoint=="tutorial.feed"&&
                retry.Command.ExpectedRevision==9&&retry.Command.ConfigVersion==1&&retry.Binding.Epoch==2&&
                retry.Command.CopyPayload().SequenceEqual(Payload),"exact original identity");
            // Synthetic receipt/read only; backend settlement is covered separately by TutorialE2E.
            Check(gate.AcceptTerminal(retry,retry.Command.RequestId,10),"terminal receipt");
            Check(gate.AcceptRead(gate.Stamp,1,10,false)&&gate.HasPending&&!gate.CanStart,"syncing retains pending");
            Check(gate.AcceptRead(gate.Stamp,1,10,true)&&gate.CanStart&&store.Load(Uid)==null,"coherent deletion");
            Console.WriteLine("RECOVERED");
        }
        finally{CryptographicOperations.ZeroMemory(raw);}
    }
    sealed class FixtureKey(byte[] key):IAccountPendingKey
    {
        public byte[] CopyExistingKey(string uid)=>uid==Uid?(byte[])key.Clone():throw new CryptographicException();
    }
    // Sequential parent/child fixture only. No concurrent writer, atomic rename,
    // directory fsync, power-loss recovery, symlink or platform security claim.
    sealed class FixtureDisk(string root):IAtomicPendingBlobStore
    {
        string PathFor(string uid,string slot)
        {
            Check(uid==Uid&&slot==Slot,"fixture scope");
            return Path.Combine(root,"pending.bin");
        }
        public byte[]? Read(string uid,string slot)
        {
            try{return File.ReadAllBytes(PathFor(uid,slot));}
            catch(FileNotFoundException){return null;}
        }
        public bool TryCreate(string uid,string slot,byte[] ciphertext)
        {
            using var file=new FileStream(PathFor(uid,slot),FileMode.CreateNew,FileAccess.Write,FileShare.None);
            file.Write(ciphertext);
            file.Flush(flushToDisk:true);
            return true;
        }
        public bool TryDelete(string uid,string slot,byte[] expectedCiphertext)
        {
            var current=Read(uid,slot);
            if(current==null||!current.SequenceEqual(expectedCiphertext))return false;
            File.Delete(PathFor(uid,slot));
            return true;
        }
    }
}
