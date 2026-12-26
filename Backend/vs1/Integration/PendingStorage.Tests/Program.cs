using System.Security.Cryptography;
using System.Text;
using WingsToLight.Core.Network;
using WingsToLight.Integration.SliceWire;
using WingsToLight.Integration.PendingStorage;

if(args.Length!=0){await ProcessRecoveryProbe.Child(args);return;}

static void Check(bool ok,string stage){if(!ok)throw new Exception(stage);}
static void Deny(Action action)
{
    try{action();}
    catch(Exception e) when(e is CryptographicException or InvalidOperationException or FormatException or ArgumentException or IOException){return;}
    throw new Exception("Expected fail-closed storage");
}
const string a="10000000-0000-4000-8000-000000000001",b="10000000-0000-4000-8000-000000000002";
const string slot="pending-command-v1";
var codec=new SliceCodec(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"schema.json")));
var vault=new TestKeys();
var storage=new TestBlobs();
vault.Add(a);vault.Add(b);
var store=new EncryptedPendingStore(vault,storage,codec);
Check(store.Load(a)==null,"genuinely absent");
var payload=Encoding.UTF8.GetBytes("{ \"dragon_id\" : \"DRG_private_test\" }");
var cmd=new PendingCommand(a,Guid.NewGuid().ToString("D"),"tutorial.feed",1,9,payload);
store.Save(cmd);
var original=storage.Read(a,slot)!;
Check(!Encoding.UTF8.GetString(original).Contains("DRG_private_test"),"no clear payload");
Check(!Encoding.UTF8.GetString(original).Contains(cmd.RequestId),"no clear request id");
var reloaded=new EncryptedPendingStore(vault,storage,codec);
var restored=reloaded.Load(a);
Check(restored.RequestId==cmd.RequestId&&restored.Uid==a&&restored.Endpoint==cmd.Endpoint&&
    restored.ConfigVersion==1&&restored.ExpectedRevision==9&&restored.CopyPayload().SequenceEqual(payload),"exact reconstruction");
Check(store.Load(b)==null,"account isolation");
Deny(()=>store.Save(cmd));
Check(storage.Read(a,slot)!.SequenceEqual(original),"duplicate cannot overwrite");
Deny(()=>store.Delete(a,Guid.NewGuid().ToString("D")));
Check(storage.Read(a,slot)!.SequenceEqual(original),"wrong receipt cannot delete");
var altered=(byte[])original.Clone();altered[^1]^=1;storage.Inject(a,slot,altered);
Deny(()=>store.Load(a));Deny(()=>store.Delete(a,cmd.RequestId));
storage.Inject(a,slot,original[..^1]);Deny(()=>store.Load(a));
storage.Inject(a,slot,original);
storage.Inject(b,slot,original);
// Even with same test key, UID is authenticated associated data.
vault.CopyForTest(a,b);Deny(()=>store.Load(b));
storage.Remove(b,slot);
var savedKey=vault.CopyExistingKey(a);vault.Remove(a);
Deny(()=>store.Load(a));
var blocked=new SessionBarrier(store);var stamp=blocked.InstallVerifiedBinding(a,1);
Check(blocked.AcceptRead(stamp,1,9,true)&&blocked.StorageBlocked&&!blocked.CanStart,"missing key blocks new command");
vault.Set(a,savedKey);CryptographicOperations.ZeroMemory(savedKey);
storage.FailDelete=true;
Deny(()=>store.Delete(a,cmd.RequestId));
storage.FailDelete=false;
var gate=new SessionBarrier(reloaded);stamp=gate.InstallVerifiedBinding(a,2);
Check(gate.HasPending&&gate.AcceptRead(stamp,1,10,true),"restart + takeover");
Check(gate.TryDispatch(out var ticket)&&ticket.Command.RequestId==cmd.RequestId&&ticket.Binding.Epoch==2,"exact pending after takeover");
Check(gate.AcceptTerminal(ticket,cmd.RequestId,10),"terminal");
Check(gate.HasPending&&!gate.CanStart,"wait for checkpoint");
Check(gate.AcceptRead(gate.Stamp,1,10,true)&&gate.CanStart&&store.Load(a)==null,"delete after coherent read");
store.Save(cmd);var second=storage.Read(a,slot)!;
Check(!second.SequenceEqual(original),"fresh AEAD nonce");
store.Delete(a,cmd.RequestId);
var invalid=new PendingCommand(a,Guid.NewGuid().ToString("D"),"tutorial.feed",1,9,Encoding.UTF8.GetBytes("{\"dragon_id\":\"x\",\"extra\":1}"));
Deny(()=>store.Save(invalid));
Check(store.Load(a)==null,"invalid payload not stored");
storage.FailCreate=true;
var failed=new SessionBarrier(store);stamp=failed.InstallVerifiedBinding(a,2);
Check(failed.AcceptRead(stamp,1,10,true)&&!failed.TryStart("tutorial.complete",Encoding.UTF8.GetBytes("{}"))&&failed.StorageBlocked,"uncertain write fails closed");
await ProcessRecoveryProbe.Run();
Console.WriteLine("PASS encrypted pending envelope: exact recovery, AEAD tamper and UID binding, missing key, atomic create/delete contract, terminal read");
// Test doubles only. No durability or Android/iOS key-vault claim.
sealed class TestKeys:IAccountPendingKey
{
    readonly Dictionary<string,byte[]> data=new();
    public void Add(string uid)=>data.Add(uid,RandomNumberGenerator.GetBytes(32));
    public byte[] CopyExistingKey(string uid)=>data.TryGetValue(uid,out var key)?(byte[])key.Clone():throw new CryptographicException("Key absent");
    public void CopyForTest(string from,string to)=>Set(to,data[from]);
    public void Set(string uid,byte[] key)=>data[uid]=(byte[])key.Clone();
    public void Remove(string uid)=>data.Remove(uid);
}
sealed class TestBlobs:IAtomicPendingBlobStore
{
    readonly Dictionary<(string,string),byte[]> data=new();
    public bool FailCreate,FailDelete;
    public byte[]? Read(string uid,string slot)=>data.TryGetValue((uid,slot),out var b)?(byte[])b.Clone():null;
    public bool TryCreate(string uid,string slot,byte[] blob)=>!FailCreate&&data.TryAdd((uid,slot),(byte[])blob.Clone());
    public bool TryDelete(string uid,string slot,byte[] expected)=>!FailDelete&&data.TryGetValue((uid,slot),out var b)&&b.SequenceEqual(expected)&&data.Remove((uid,slot));
    public void Inject(string uid,string slot,byte[] blob)=>data[(uid,slot)]=(byte[])blob.Clone();
    public void Remove(string uid,string slot)=>data.Remove((uid,slot));
}
