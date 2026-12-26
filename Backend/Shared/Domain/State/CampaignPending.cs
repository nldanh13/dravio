using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    // Separate from the Android/Slice vault: this is the existing desktop
    // IslandRequest wire, not a second gameplay transport or an offline queue.
    public interface ICampaignPendingProtector
    {
        byte[] Protect(byte[] bytes, byte[] binding);
        byte[] Open(byte[] bytes, byte[] binding);
    }

    public interface ICampaignPendingRecord
    {
        byte[] Read(string uid);
        bool TryCreate(string uid, byte[] ciphertext);
        bool TryDelete(string uid, byte[] ciphertext);
    }

    public sealed class CampaignPending
    {
        const int MaxFile = 64 * 1024;
        readonly string _root, _scope;
        readonly ICampaignPendingProtector _protector;
        readonly ICampaignPendingRecord _record;
        public IslandRequest Superseded { get; private set; }
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        public CampaignPending(string directory, string scope, ICampaignPendingProtector protector)
        {
            _root = Path.GetFullPath(directory);
            _scope = !string.IsNullOrWhiteSpace(scope) ? scope : throw new ArgumentException(nameof(scope));
            _protector = protector ?? throw new ArgumentNullException(nameof(protector));
        }

        public CampaignPending(string scope, ICampaignPendingProtector protector, ICampaignPendingRecord record)
        {
            _scope = !string.IsNullOrWhiteSpace(scope) ? scope : throw new ArgumentException(nameof(scope));
            _protector = protector ?? throw new ArgumentNullException(nameof(protector));
            _record = record ?? throw new ArgumentNullException(nameof(record));
        }

        static byte[] Hash(string s)
        {
            using var hash = SHA256.Create();
            return hash.ComputeHash(Utf8.GetBytes(s));
        }

        string Slot(string uid)
        {
            if (string.IsNullOrEmpty(uid) || uid.Length > 128) throw new InvalidDataException();
            return Path.Combine(_root, BitConverter.ToString(Hash(uid)).Replace("-", "") + ".pending");
        }

        byte[] Binding(string uid) => Hash("wings:desktop-pending:v1|" + _scope + "|" + uid);

        // Only existing island gameplay routes. Never persist account proofs,
        // support text, provider operations, chat, tokens or takeover commands.
        public static bool Allowed(string endpoint) => endpoint switch
        {
            "intro.complete_or_skip" or "leader.create" or "tutorial.find_egg" or "tutorial.place_egg" or
            "tutorial.hatch_complete" or "tutorial.dragon_seen" or "tutorial.build_farm" or "tutorial.feed" or
            "tutorial.complete" or BuildingPresenter.CollectEndpoint or BuildingPresenter.UpgradeEndpoint or
            BuildingPresenter.CancelEndpoint or CatalogPresenter.BuildEndpoint or "UI_island_harvest_all" or
            JourneyPresenter.Road or JourneyPresenter.Tree or DragonPresenter.VisitEndpoint or
            "UI_island_feed_all" or "UI_dragon_profile_feed" or DragonPresenter.RosterMoveEndpoint or
            BagPresenter.UseEndpoint or MailPresenter.ClaimEndpoint or MailPresenter.ClaimAllEndpoint or
            QuestCatalog.ClaimEndpoint or PvePresenter.ResolveEndpoint or SkillsPresenter.LearnEndpoint or
            SkillsPresenter.EquipEndpoint or SkillsPresenter.UpgradeEndpoint or GearPresenter.EquipEndpoint or
            GearPresenter.UnequipEndpoint or GearPresenter.PresetEndpoint or GearPresenter.EnhanceEndpoint or
            CraftPresenter.ConfirmEndpoint or BreedPresenter.ConfirmEndpoint or HatchPresenter.StartEndpoint or
            HatchPresenter.ClaimEndpoint or "mission.preview" or "mission.start" or "mission.recall" or
            "core.tend" or "core.shelter" or "core.defend" => true,
            _ => false
        };

        static byte[] Encode(IslandRequest q, string uid)
        {
            if (q == null || q.Uid != uid || !Guid.TryParseExact(q.Id, "N", out var id) ||
                id == Guid.Empty || q.Sequence <= 0 || !Allowed(q.Endpoint))
                throw new InvalidDataException();
            using var output = new MemoryStream();
            q.Write(output); // exact original wire bytes, including nulls and limits
            return output.ToArray();
        }

        FileStream Lock(string slot)
        {
            Directory.CreateDirectory(_root);
            return new FileStream(slot + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        byte[] Read(string slot)
        {
            try
            {
                using var f = new FileStream(slot, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (f.Length <= 0 || f.Length > MaxFile) throw new InvalidDataException();
                var data = new byte[(int)f.Length];
                int pos = 0;
                while (pos < data.Length)
                {
                    int count = f.Read(data, pos, data.Length - pos);
                    if (count == 0) throw new EndOfStreamException();
                    pos += count;
                }
                if (f.ReadByte() != -1) throw new InvalidDataException();
                return data;
            }
            catch (FileNotFoundException) { return null; }
        }

        IslandRequest Decode(string uid, byte[] sealedBytes)
        {
            byte[] plain = _protector.Open(sealedBytes, Binding(uid));
            try
            {
                using var input = new MemoryStream(plain, false);
                var q = IslandRequest.Read(input);
                byte[] validated = Encode(q, uid);
                try
                {
                    if (input.Position != input.Length || !plain.AsSpan().SequenceEqual(validated))
                        throw new InvalidDataException();
                    return q;
                }
                finally { Array.Clear(validated, 0, validated.Length); }
            }
            finally { Array.Clear(plain, 0, plain.Length); }
        }

        public IslandRequest Load(string uid)
        {
            if (_record != null)
            {
                var value = _record.Read(uid);
                return value == null ? null : Decode(uid, value);
            }
            var slot = Slot(uid);
            using var held = Lock(slot);
            var bytes = Read(slot);
            return bytes == null ? null : Decode(uid, bytes);
        }

        public void Save(IslandRequest q)
        {
            if (_record != null)
            {
                byte[] data = Encode(q, q?.Uid);
                byte[] ciphertext;
                try { ciphertext = _protector.Protect(data, Binding(q.Uid)); }
                finally { Array.Clear(data, 0, data.Length); }
                if (ciphertext == null || ciphertext.Length == 0 || ciphertext.Length > MaxFile ||
                    !_record.TryCreate(q.Uid, ciphertext)) throw new InvalidOperationException("Pending slot occupied");
                return;
            }
            var slot = Slot(q?.Uid);
            using var held = Lock(slot);
            if (Read(slot) != null) throw new InvalidOperationException("Pending slot already occupied");
            byte[] plain = Encode(q, q.Uid);
            byte[] blob;
            try { blob = _protector.Protect(plain, Binding(q.Uid)); }
            finally { Array.Clear(plain, 0, plain.Length); }
            if (blob == null || blob.Length == 0 || blob.Length > MaxFile) throw new InvalidDataException();
            // Only ciphertext reaches disk. A process killed before rename has
            // not yet been permitted to dispatch. Never overwrite an old slot.
            string temp = slot + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    f.Write(blob, 0, blob.Length);
                    f.Flush(true);
                }
                File.Move(temp, slot);
            }
            finally { File.Delete(temp); }
        }

        public void Clear(IslandRequest q)
        {
            if (_record != null)
            {
                var value = _record.Read(q?.Uid);
                if (value == null) throw new InvalidOperationException("Pending slot absent");
                VerifySame(q, Decode(q.Uid, value));
                if (!_record.TryDelete(q.Uid, value)) throw new InvalidOperationException("Pending identity mismatch");
                return;
            }
            string slot = Slot(q?.Uid);
            using var held = Lock(slot);
            var bytes = Read(slot);
            if (bytes == null) throw new InvalidOperationException("Pending slot absent");
            var old = Decode(q.Uid, bytes);
            VerifySame(q, old);
            File.Delete(slot);
        }

        static void VerifySame(IslandRequest q, IslandRequest old)
        {
            if (old.Id != q.Id || old.Sequence != q.Sequence || old.Endpoint != q.Endpoint ||
                old.Target != q.Target || old.Payload != q.Payload)
                throw new InvalidOperationException("Pending identity mismatch");
        }

        public static bool CanReplay(IslandRequest q, IslandReply read) =>
            q != null && q.Sequence > 0 && read?.Error == null && read?.Receipt == null &&
            read?.State?.Account?.Uid == q.Uid &&
            (read.Sequence == q.Sequence || read.Sequence == q.Sequence - 1);

        public static bool Terminal(IslandRequest q, IslandReply reply) =>
            q != null && reply?.Error == null && reply?.State?.Account?.Uid == q.Uid &&
            reply.Sequence == q.Sequence && reply.Receipt?.RequestId == q.Id &&
            !reply.Receipt.Pending && reply.Receipt.ErrorCode != "REQUEST_CONFLICT";

        static IslandReply Fail(string code) => new IslandReply { Error = code };

        static IslandReply Recovered(IslandReply first, IslandReply reply)
        {
            // A non-battle command reply may omit the battle history already
            // delivered in the opening read; retain it just as the live bus does.
            IslandSnapshotCodec.CopyInto(first.State, reply.State);
            reply.State = first.State;
            reply.Receipt = null;
            return reply;
        }

        // A fresh verified read always precedes replay. If another client has
        // advanced the server, a deliberate acknowledgement can use the newer
        // snapshot without recreating the old command or claiming its outcome.
        public async Task<IslandReply> Recover(IslandReply first, Func<IslandRequest, Task<IslandReply>> exchange,
            IslandRequest acknowledgement = null)
        {
            if (first?.State?.Account == null || first.Error != null || first.Receipt != null)
                return first ?? Fail("SYNC_BLOCKED");
            try
            {
                var pending = Load(first.State.Account.Uid);
                Superseded = null;
                if (pending == null) return first;
                bool acknowledged = acknowledgement != null && acknowledgement.Uid == pending.Uid &&
                    acknowledgement.Id == pending.Id && acknowledgement.Sequence == pending.Sequence &&
                    acknowledgement.Endpoint == pending.Endpoint && acknowledgement.Target == pending.Target &&
                    acknowledgement.Payload == pending.Payload;
                if (first.Sequence > pending.Sequence)
                {
                    if (!acknowledged) { Superseded = pending; return Fail("PENDING_SUPERSEDED"); }
                    Clear(pending);
                    return first;
                }
                if (acknowledged && first.Sequence < pending.Sequence) return Fail("SYNC_BLOCKED");
                if (!CanReplay(pending, first)) return Fail("SYNC_BLOCKED");
                var reply = await exchange(pending);
                if (reply?.Error != null) return reply;
                if (reply?.State?.Account?.Uid == pending.Uid && reply.Sequence == pending.Sequence &&
                    reply.Receipt?.RequestId == pending.Id && reply.Receipt.ErrorCode == "REQUEST_CONFLICT")
                {
                    if (!acknowledged) { Superseded = pending; return Fail("PENDING_SUPERSEDED"); }
                    Clear(pending);
                    return Recovered(first, reply);
                }
                if (!Terminal(pending, reply)) return Fail("SYNC_BLOCKED");
                Clear(pending);
                return Recovered(first, reply);
            }
            catch (Exception) { return Fail("PENDING_STORAGE"); }
        }
    }
}
