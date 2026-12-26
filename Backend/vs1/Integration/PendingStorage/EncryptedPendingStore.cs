using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using WingsToLight.Core.Network;
using WingsToLight.Integration.SliceWire;

namespace WingsToLight.Integration.PendingStorage;

// Local .NET candidate. The platform implementation MUST own an account-bound
// key, return a fresh disposable copy, and never persist it beside ciphertext.
// Absence/corruption/key loss must throw, never silently generate a new key.
public interface IAccountPendingKey
{
    byte[] CopyExistingKey(string uid);
}

// Storage is scoped by verified UID and slot, not an arbitrary file path.
// Read returns null ONLY for genuine absence. Implementations must return
// independent byte copies, atomically create-if-absent and compare-delete,
// and report success only after durable completion. No plain file fallback.
public interface IAtomicPendingBlobStore
{
    byte[]? Read(string uid,string slot);
    bool TryCreate(string uid,string slot,byte[] ciphertext);
    bool TryDelete(string uid,string slot,byte[] expectedCiphertext);
}

// One command per UID. Authenticated encryption protects identity and payload
// at rest; no JWT or session epoch is persisted. This class provides neither a
// platform key vault nor a filesystem/durability implementation.
public sealed class EncryptedPendingStore : IPendingCommandStore
{
    const string Slot="pending-command-v1";
    const int Header=58, Nonce=12, Tag=16, Prefix=4, MaxPayload=1000000;
    const int MaxBlob=Prefix+Nonce+Tag+Header+128+MaxPayload;
    static readonly byte[] Magic={0x44,0x50,0x43,0x31}; // DPC1
    static readonly UTF8Encoding Utf8=new(false,true);
    readonly IAccountPendingKey keys;
    readonly IAtomicPendingBlobStore blobs;
    readonly SliceCodec codec;

    public EncryptedPendingStore(IAccountPendingKey keys,IAtomicPendingBlobStore blobs,SliceCodec codec)
    {
        this.keys=keys??throw new ArgumentNullException(nameof(keys));
        this.blobs=blobs??throw new ArgumentNullException(nameof(blobs));
        this.codec=codec??throw new ArgumentNullException(nameof(codec));
    }
    static void CheckUid(string uid)
    {
        if(!Guid.TryParseExact(uid,"D",out var id)||id==Guid.Empty||id.ToString("D")!=uid)
            throw new ArgumentException("Verified canonical UID required");
    }
    static byte[] Aad(string uid)=>Utf8.GetBytes("wings:local-pending:DPC1:"+uid);
    byte[] Key(string uid)
    {
        var key=keys.CopyExistingKey(uid);
        if(key==null||key.Length!=32)
        {
            if(key!=null)CryptographicOperations.ZeroMemory(key);
            throw new CryptographicException("Pending key unavailable");
        }
        return key;
    }
    byte[] Seal(PendingCommand command)
    {
        CheckUid(command.Uid);
        var payload=command.CopyPayload();
        byte[]? plain=null,key=null;
        try
        {
            codec.ValidatePayload(command.Endpoint,payload);
            var endpoint=Utf8.GetBytes(command.Endpoint);
            if(endpoint.Length==0||endpoint.Length>128||payload.Length>MaxPayload)throw new FormatException("Pending bounds");
            // v1 binary layout: request UUID ASCII (36), config int64 (8),
            // revision int64 (8), endpoint length uint16 (2), payload length
            // uint32 (4), endpoint UTF-8, exact raw payload.
            plain=new byte[checked(Header+endpoint.Length+payload.Length)];
            Utf8.GetBytes(command.RequestId).CopyTo(plain,0);
            BinaryPrimitives.WriteInt64LittleEndian(plain.AsSpan(36,8),command.ConfigVersion);
            BinaryPrimitives.WriteInt64LittleEndian(plain.AsSpan(44,8),command.ExpectedRevision);
            BinaryPrimitives.WriteUInt16LittleEndian(plain.AsSpan(52,2),(ushort)endpoint.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(plain.AsSpan(54,4),(uint)payload.Length);
            endpoint.CopyTo(plain,Header);
            payload.CopyTo(plain,Header+endpoint.Length);
            key=Key(command.Uid);
            var blob=new byte[Prefix+Nonce+Tag+plain.Length];
            Magic.CopyTo(blob,0);
            RandomNumberGenerator.Fill(blob.AsSpan(Prefix,Nonce));
            using var aes=new AesGcm(key,Tag);
            aes.Encrypt(blob.AsSpan(Prefix,Nonce),plain,blob.AsSpan(Prefix+Nonce+Tag),
                blob.AsSpan(Prefix+Nonce,Tag),Aad(command.Uid));
            return blob;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(payload);
            if(plain!=null)CryptographicOperations.ZeroMemory(plain);
            if(key!=null)CryptographicOperations.ZeroMemory(key);
        }
    }
    PendingCommand Open(string uid,byte[] blob)
    {
        CheckUid(uid);
        if(blob.Length<Prefix+Nonce+Tag+Header+2||blob.Length>MaxBlob||
            !blob.AsSpan(0,Prefix).SequenceEqual(Magic))throw new CryptographicException("Invalid pending blob");
        byte[]? key=null,payload=null;
        var plain=new byte[blob.Length-Prefix-Nonce-Tag];
        try
        {
            key=Key(uid);
            using var aes=new AesGcm(key,Tag);
            aes.Decrypt(blob.AsSpan(Prefix,Nonce),blob.AsSpan(Prefix+Nonce+Tag),
                blob.AsSpan(Prefix+Nonce,Tag),plain,Aad(uid));
            var endpointLength=BinaryPrimitives.ReadUInt16LittleEndian(plain.AsSpan(52,2));
            var payloadLength=BinaryPrimitives.ReadUInt32LittleEndian(plain.AsSpan(54,4));
            if(endpointLength==0||endpointLength>128||payloadLength==0||payloadLength>MaxPayload||
                (long)Header+endpointLength+payloadLength!=plain.Length)throw new FormatException("Invalid pending framing");
            var id=Utf8.GetString(plain,0,36);
            long config=BinaryPrimitives.ReadInt64LittleEndian(plain.AsSpan(36,8));
            long revision=BinaryPrimitives.ReadInt64LittleEndian(plain.AsSpan(44,8));
            var endpoint=Utf8.GetString(plain,Header,endpointLength);
            payload=plain.AsSpan(Header+endpointLength,(int)payloadLength).ToArray();
            codec.ValidatePayload(endpoint,payload);
            // PendingCommand validates identity/bounds and takes its own copy.
            return new PendingCommand(uid,id,endpoint,config,revision,payload);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
            if(key!=null)CryptographicOperations.ZeroMemory(key);
            if(payload!=null)CryptographicOperations.ZeroMemory(payload);
        }
    }
    public PendingCommand Load(string uid)
    {
        CheckUid(uid);
        var blob=blobs.Read(uid,Slot);
        return blob==null?null!:Open(uid,blob);
    }
    public void Save(PendingCommand command)
    {
        if(command==null)throw new ArgumentNullException(nameof(command));
        var blob=Seal(command);
        if(!blobs.TryCreate(command.Uid,Slot,blob))
            throw new InvalidOperationException("Pending command already exists or write not confirmed");
    }
    public void Delete(string uid,string requestId)
    {
        CheckUid(uid);
        var blob=blobs.Read(uid,Slot)??throw new InvalidOperationException("Pending command absent");
        var command=Open(uid,blob);
        if(command.RequestId!=requestId)throw new InvalidOperationException("Pending identity mismatch");
        if(!blobs.TryDelete(uid,Slot,blob))throw new InvalidOperationException("Pending deletion not confirmed");
    }
}
