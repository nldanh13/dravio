using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// State v2 appends history to v1, v3 appends expeditions, v4 appends the island core, v5 appends research, v6 appends the build queue, v7 appends specializations. Receipts remain v1.
    /// Changing the field order needs a new version and a reader for existing islands.
    /// No type names, CLR metadata, event handlers or pending UI operations are stored.
    /// The checksum detects file damage. It is not an authentication credential.
    /// </summary>
    public sealed class IslandSnapshotCodec
    {
        const int Magic = 0x49565244; // DRVI, little endian
        const byte BranchesVersion = 44, FormGiftsVersion = 43, HeritageVersion = 42, TurnsVersion = 41, MemoriesVersion = 40, SkillSetsVersion = 39, HistoryVersion = 38, SecondFormsVersion = 37, StatusesVersion = 36, MasteryVersion = 35, StatsVersion = 34, FavoritesVersion = 33, FormsVersion = 32, LayoutsVersion = 31, RuinsVersion = 30, OutfitVersion = 29, HolidayVersion = 28, FestivalVersion = 27, GrowthVersion = 26, WeeklyVersion = 25, ScrollsVersion = 24, ForgeVersion = 23, EventsVersion = 22, AchievementsVersion = 21, EvolutionQueueVersion = 20, EvolutionVersion = 19, StoryVersion = 18, GenomeVersion = 17, DecorVersion = 16, PausesVersion = 15, LandVersion = 14, CrewsVersion = 13, RoadsVersion = 12, WildVersion = 11, FeedingVersion = 10, ProjectsVersion = 9, WorkVersion = 8, SpecsVersion = 7, BuildsVersion = 6, ResearchVersion = 5, CoreVersion = 4, WorldVersion = 3, StateVersion = 2, Original = 1, TrialVersion = 2;
        const byte State = 1, Receipt = 2, Projection = 4;
        const int Digest = 32, MaxBytes = 16 * 1024 * 1024, MaxString = 65536;
        const int MaxBattleBytes = 64 * 1024;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        readonly BinaryReader _in;
        readonly BinaryWriter _out;
        readonly bool _view;
        readonly byte _version;
        int _remaining = 1000000; // total entries, including nested collections
        internal bool Reading => _in != null;
        internal bool HasGenome => _version >= GenomeVersion;
        internal bool HasHeritage => _version >= HeritageVersion;

        IslandSnapshotCodec(BinaryReader reader, BinaryWriter writer, bool view, byte version)
        {
            _in = reader;
            _out = writer;
            _view = view;
            _version = version;
        }

        public static byte[] Encode(IslandState state) => Pack(state, State, false, (c, s) => c.Island(s));
        public static byte[] EncodeView(IslandState state) => EncodeView(state, true);
        public static byte[] EncodeView(IslandState state, bool includeHistory) =>
            Pack(state, State, true, (c, s) => c.Island(s, includeHistory));
        public static byte[] EncodeReceipt(FakeReceipt receipt) => Pack(receipt, Receipt, false, (c, r) => c.Command(r));
        public static byte[] EncodeViewReceipt(FakeReceipt receipt) => Pack(receipt, Receipt, true, (c, r) => c.Command(r));
        public static IslandState Decode(byte[] data) => Unpack<IslandState>(data, State, false, (c, s) => c.Island(s));
        public static IslandState DecodeView(byte[] data) => Unpack<IslandState>(data, State, true, (c, s) => c.Island(s));
        public static FakeReceipt DecodeReceipt(byte[] data) => Unpack<FakeReceipt>(data, Receipt, false, (c, r) => c.Command(r));
        public static FakeReceipt DecodeViewReceipt(byte[] data) => Unpack<FakeReceipt>(data, Receipt, true, (c, r) => c.Command(r));

        static byte[] Pack<T>(T item, byte kind, bool view, Action<IslandSnapshotCodec, T> fields) where T : class
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            using var buffer = new MemoryStream();
            using var writer = new BinaryWriter(buffer, Utf8, true);
            writer.Write(Magic);
            byte version = kind == State ? StateVersion : Original;
            if (item is IslandState island)
            {
                if (Evolution.TriesOf(island).Count != 0 || view && island.Evolution.BranchEnabled) version = BranchesVersion;
                else if (view && island.Evolution.RewardsEnabled) version = FormGiftsVersion;
                else if (DemoInheritance.HasProofs(island) || view && island.Evolution.ThirdEnabled) version = HeritageVersion;
                else if (island.Decor.Turns.Count != 0 || island.Layouts.HasTurns) version = TurnsVersion;
                else if (!island.Memories.IsEmpty || view && island.Memories.Enabled) version = MemoriesVersion;
                else if (island.SkillSets.Items.Count != 0 || view && island.SkillSets.Enabled) version = SkillSetsVersion;
                else if (island.History.Items.Count != 0 || view && island.History.Enabled) version = HistoryVersion;
                else if (view && island.Evolution.SecondEnabled) version = SecondFormsVersion;
                else if (view && island.StatusesEnabled) version = StatusesVersion;
                else if (island.Mastery.Exp.Count != 0 || view && island.Mastery.Enabled) version = MasteryVersion;
                else if (view && island.Dragons.Exists(d => d.Stats?.HpBody > 0)) version = StatsVersion;
                else if (island.Favorites.Count != 0) version = FavoritesVersion;
                else if (island.Evolution.HasMemories(island)) version = FormsVersion;
                else if (!island.Layouts.IsDefault || view && island.Layouts.Enabled) version = LayoutsVersion;
                else if (island.World.HasGifts || view && island.World.Enabled) version = RuinsVersion;
                else if (!island.Festival.IsDefault || view && island.Festival.Enabled) version = OutfitVersion;
                else if (DemoGrowth.HasClocks(island, view)) version = GrowthVersion;
                else if (view && island.MoreWeekly) version = WeeklyVersion;
                else if (view && island.ScrollsEnabled) version = ScrollsVersion;
                else if (!island.Forge.IsDefault || view && island.Forge.Enabled) version = ForgeVersion;
                else if (view && island.EventsEnabled) version = EventsVersion;
                else if (view && island.AchievementsEnabled) version = AchievementsVersion;
                else if (island.Evolution.HasQueue) version = EvolutionQueueVersion;
                else if (!island.Evolution.IsDefault(island) || view && island.Evolution.Enabled) version = EvolutionVersion;
                else if (view && island.StoryEnabled) version = StoryVersion;
                else if (!island.Genome.IsDefault(island) || view && island.Genome.Enabled) version = GenomeVersion;
                else if (!island.Decor.IsDefault || view && island.Decor.Enabled) version = DecorVersion;
                else if (island.Work.Pauses.Count != 0) version = PausesVersion;
                else if (!island.Land.IsDefault) version = LandVersion;
                else if (island.Work.Crews.Count != 0) version = CrewsVersion;
                else if (!island.Roads.IsDefault) version = RoadsVersion;
                else if (island.Wild.NextSpawnAt != 0) version = WildVersion;
                else if (!island.Feeding.IsDefault) version = FeedingVersion;
                else if (island.Work.Projects.Count != 0) version = ProjectsVersion;
                else if (island.Work.Posts.Count != 0) version = WorkVersion;
                else if (island.Specs.Items.Count != 0) version = SpecsVersion;
                else if (island.Builds.Orders.Count != 0) version = BuildsVersion;
                else if (island.Research.HasData || view && island.Research.Enabled) version = ResearchVersion;
                else if (island.Core.HasData || view && island.Core.Enabled) version = CoreVersion;
                else if (island.World.HasData || view && island.World.Enabled) version = WorldVersion;
            }
            else if (item is FakeReceipt receipt && receipt.TrialRuns != 0) version = TrialVersion;
            writer.Write(version);
            writer.Write((byte)(view ? kind | Projection : kind));
            fields(new IslandSnapshotCodec(null, writer, view, version), item);
            writer.Flush();
            Check(buffer.Length + Digest <= MaxBytes);
            using var sha = SHA256.Create();
            writer.Write(sha.ComputeHash(buffer.GetBuffer(), 0, (int)buffer.Length));
            return buffer.ToArray();
        }

        static T Unpack<T>(byte[] data, byte kind, bool view, Action<IslandSnapshotCodec, T> fields) where T : new()
        {
            Check(data != null && data.Length >= 6 + Digest && data.Length <= MaxBytes);
            int length = data.Length - Digest;
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(data, 0, length);
            for (int i = 0; i < Digest; i++) Check(hash[i] == data[length + i]);
            using var buffer = new MemoryStream(data, 0, length, false);
            using var reader = new BinaryReader(buffer, Utf8);
            Check(reader.ReadInt32() == Magic);
            byte version = reader.ReadByte();
            Check(version == Original || kind == Receipt && version == TrialVersion || kind == State && version >= StateVersion && version <= BranchesVersion && (view || version is not (FormGiftsVersion or SecondFormsVersion or StatusesVersion or StatsVersion or StoryVersion or AchievementsVersion or EventsVersion or ScrollsVersion or WeeklyVersion)));
            Check(reader.ReadByte() == (view ? kind | Projection : kind));
            try
            {
                var item = new T();
                fields(new IslandSnapshotCodec(reader, null, view, version), item);
                Check(buffer.Position == length);
                return item;
            }
            catch (Exception e) when (e is EndOfStreamException || e is DecoderFallbackException)
            {
                throw new InvalidDataException("Invalid island data", e);
            }
        }

        internal static void Check(bool valid)
        {
            if (!valid) throw new InvalidDataException("Invalid island data");
        }

        internal int Int(int value)
        {
            if (Reading) return _in.ReadInt32();
            _out.Write(value);
            return value;
        }

        internal bool Flag(bool value)
        {
            if (!Reading) { _out.Write(value); return value; }
            byte b = _in.ReadByte();
            Check(b <= 1);
            return b != 0;
        }

        internal string Text(string value)
        {
            if (!Reading)
            {
                if (value == null) { _out.Write(-1); return null; }
                Check(Utf8.GetByteCount(value) <= MaxString && _out.BaseStream.Position <= MaxBytes);
                byte[] encoded = Utf8.GetBytes(value);
                _out.Write(encoded.Length);
                _out.Write(encoded);
                return value;
            }
            int size = _in.ReadInt32();
            if (size == -1) return null;
            Check(size >= 0 && size <= MaxString && size <= _in.BaseStream.Length - _in.BaseStream.Position);
            return Utf8.GetString(_in.ReadBytes(size));
        }

        internal void Field(ref int v) => v = Int(v);
        internal void Field(ref bool v) => v = Flag(v);
        internal void Field(ref string v) => v = Text(v);
        internal void Field(ref long v) { if (Reading) v = _in.ReadInt64(); else _out.Write(v); }

        void Field(ref double v)
        {
            if (Reading) v = _in.ReadDouble(); else _out.Write(v);
            Check(!double.IsNaN(v) && !double.IsInfinity(v));
        }

        void Field(ref long? v)
        {
            if (!Flag(v.HasValue)) { v = null; return; }
            long n = v.GetValueOrDefault();
            Field(ref n);
            if (Reading) v = n;
        }

        internal void Field(ref Text2 v)
        {
            string vi = Text(v.Vi), en = Text(v.En);
            if (Reading) v = new Text2(vi, en);
        }

        internal AgeStage Age(AgeStage age)
        {
            int n = Int((int)age);
            Check(n >= 0 && n <= (int)AgeStage.Adult);
            return (AgeStage)n;
        }

        void Optional<T>(ref T v, Action<T> fields) where T : class, new()
        {
            if (!Flag(v != null)) { v = null; return; }
            if (Reading) v = new T();
            fields(v);
        }

        internal int Count(int count, int limit = 65536)
        {
            int n = Int(count);
            Check(n >= 0 && n <= limit && n <= _remaining);
            _remaining -= n;
            return n;
        }

        internal delegate void Slot<T>(ref T value);

        void Vector<T>(ref T[] values, Slot<T> slot, int limit = 65536)
        {
            if (!Flag(values != null)) { values = null; return; }
            int n = Count(values?.Length ?? 0, limit);
            if (Reading) values = new T[n];
            for (int i = 0; i < n; i++) slot(ref values[i]);
        }

        internal void Strings(ref string[] values) => Vector(ref values, Field);

        void Items<T>(List<T> values, Action<T> fields) where T : class, new()
        {
            int n = Count(values.Count);
            for (int i = 0; i < n; i++)
            {
                T item = Reading ? new T() : values[i];
                Check(item != null);
                fields(item);
                if (Reading) values.Add(item);
            }
        }

        void Strings(List<string> values)
        {
            int n = Count(values.Count);
            for (int i = 0; i < n; i++)
            {
                string s = Text(Reading ? null : values[i]);
                if (Reading) values.Add(s);
            }
        }

        void Set(HashSet<string> values)
        {
            int n = Count(values.Count, 500000);
            if (Reading)
            {
                for (int i = 0; i < n; i++)
                {
                    string key = Text(null);
                    Check(key != null && values.Add(key));
                }
                return;
            }
            var keys = new List<string>(values);
            keys.Sort(StringComparer.Ordinal);
            foreach (string key in keys) { Check(key != null); Text(key); }
        }

        internal void Map<T>(Dictionary<string, T> values, Slot<T> slot)
        {
            int n = Count(values.Count);
            if (Reading)
            {
                for (int i = 0; i < n; i++)
                {
                    string key = Text(null);
                    Check(key != null && !values.ContainsKey(key));
                    T v = default;
                    slot(ref v);
                    values.Add(key, v);
                }
                return;
            }
            var keys = new List<string>(values.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string key in keys)
            {
                Text(key);
                T v = values[key];
                slot(ref v);
            }
        }

        void Island(IslandState s, bool includeHistory = true)
        {
            long revision = s.Revision;
            Field(ref revision);
            Check(revision >= 0);
            if (Reading) s.Revision = revision;
            Field(ref s.SessionEpoch);
            Field(ref s.ActiveCap);
            Field(ref s.HatchSlots);
            Field(ref s.CodexClaimable);
            Field(ref s.NextEventAt);
            Field(ref s.RecommendedUpdate);
            if (Flag(s.TutorialBush.HasValue))
            {
                var point = s.TutorialBush.GetValueOrDefault();
                Field(ref point.X); Field(ref point.Y);
                if (Reading) s.TutorialBush = point;
            }
            if (!_view) Set(s.AppliedDemoRequests);
            Account(s.Account);
            Map(s.Balances, Field); Map(s.Inventory, Field); Map(s.Lineage, Ancestor);
            Items(s.Jobs, Job); Items(s.Buildings, Building); Items(s.Eggs, Egg);
            Items(s.Dragons, Dragon); Items(s.Preserved, Dragon);
            Items(s.Mail, Mail); Items(s.Gear, Gear);
            Set(s.CodexSpecies); Set(s.CodexSeen); Set(s.SeenItems);
            var q = s.Quests;
            Map(q.Lifetime, Field); Map(q.Daily, Field); Map(q.Weekly, Field); Map(q.Claimed, Field);
            Field(ref q.DayId); Field(ref q.WeekId);
            var p = s.Pve;
            Set(p.FirstWins); Field(ref p.RepeatUsed); Field(ref p.RepeatDay);
            Field(ref p.LastStage); Strings(ref p.LastLineup); Field(ref p.Tactics);
            Check(p.LastLineup?.Length == PveCatalog.TeamMax);
            if (_version == Original) return;
            if (_view && !Flag(includeHistory))
            {
                if (Reading) p.HistoryOmitted = true;
            }
            else
            {
                Check(!p.HistoryOmitted);
                History(p.History);
            }
            if (_version >= WorldVersion) World(s, includeHistory && !p.HistoryOmitted);
            if (_version >= CoreVersion) Core(s, includeHistory && !p.HistoryOmitted);
            if (_version >= ResearchVersion) s.Research.Transfer(this, s, _view);
            if (_version >= BuildsVersion) Builds(s);
            if (_version >= SpecsVersion) Specs(s);
            if (_version >= WorkVersion) Work(s);
            if (_version >= FeedingVersion)
            {
                Field(ref s.Feeding.Enabled); Field(ref s.Feeding.Below); Field(ref s.Feeding.To);
                Check(s.Feeding.IsValid);
            }
            if (_version >= WildVersion) Wild(s);
            if (_version >= RoadsVersion)
            {
                Map(s.Roads.Tiles, (ref int era) => Field(ref era));
                for (int i = 0; i < s.Roads.Stored.Length; i++) Field(ref s.Roads.Stored[i]);
                s.Roads.Check();
            }
            if (_version >= CrewsVersion)
            {
                Map(s.Work.Crews, (ref int builders) => Field(ref builders));
                s.Work.Check(s);
            }
            if (_version >= LandVersion)
            {
                Field(ref s.Land.Step); Field(ref s.Land.EndAt);
                s.Land.Check();
            }
            if (_version >= PausesVersion)
            {
                Map(s.Work.Pauses, (ref WorkPause pause) => { Field(ref pause.At); Field(ref pause.Left); });
                s.Work.Check(s);
            }
            if (_version >= DecorVersion)
            {
                if (_view) s.Decor.Enabled = Flag(s.Decor.Enabled);
                Field(ref s.Decor.Count);
                Map(s.Decor.Items, (ref Decoration item) =>
                {
                    if (Reading) item = new Decoration();
                    Field(ref item.TypeId); Field(ref item.X); Field(ref item.Y);
                });
                Map(s.Decor.Stored, (ref int kept) => Field(ref kept));
                s.Decor.Check();
            }
            if (_version >= GenomeVersion)
            {
                if (_view) s.Genome.Enabled = Flag(s.Genome.Enabled);
                Map(s.Genome.Studies, (ref GeneStudy study) =>
                {
                    if (Reading) study = new GeneStudy();
                    Field(ref study.Gene); Field(ref study.EndAt);
                });
                s.Genome.Check(s);
            }
            // Only a projection says that the story is open. Claimed quests are saved with the others.
            if (_view && _version >= StoryVersion) s.StoryEnabled = Flag(s.StoryEnabled);
            if (_version >= EvolutionVersion)
            {
                var e = s.Evolution;
                if (_view) e.Enabled = Flag(e.Enabled);
                Field(ref e.DragonId); Field(ref e.NodeId); Field(ref e.EndAt);
                var forms = Evolution.Forms(s);
                Map(forms, (ref string form) => Field(ref form));
                e.Restore(s, forms);
            }
            if (_version >= EvolutionQueueVersion)
            {
                Items(s.Evolution.Orders, o => { Field(ref o.DragonId); Field(ref o.NodeId); });
                Map(s.Evolution.Ready, (ref string node) => Field(ref node));
                s.Evolution.CheckQueue(s);
            }
            // Like the story: claimed titles are part of the account, only the flag is new.
            if (_view && _version >= AchievementsVersion) s.AchievementsEnabled = Flag(s.AchievementsEnabled);
            if (_view && _version >= EventsVersion) s.EventsEnabled = Flag(s.EventsEnabled);
            if (_version >= ForgeVersion)
            {
                if (_view) s.Forge.Enabled = Flag(s.Forge.Enabled);
                Map(s.Forge.Makes, (ref GearMake make) =>
                {
                    if (Reading) make = new GearMake();
                    Map(make.Substats, (ref int percent) => Field(ref percent));
                    Strings(ref make.Gems);
                });
                s.Forge.Check(s);
            }
            if (_view && _version >= ScrollsVersion) s.ScrollsEnabled = Flag(s.ScrollsEnabled);
            if (_view && _version >= WeeklyVersion) s.MoreWeekly = Flag(s.MoreWeekly);
            if (_version >= GrowthVersion) DemoGrowth.TransferClocks(this, s, _view);
            if (_version >= FestivalVersion) Festival(s.Festival);
            if (_version >= LayoutsVersion)
            {
                if (_view) s.Layouts.Enabled = Flag(s.Layouts.Enabled);
                Field(ref s.Layouts.Active); Field(ref s.Layouts.SwitchedAt);
                Map(s.Layouts.Plans, (ref LayoutPlan plan) =>
                {
                    if (Reading) plan = new LayoutPlan();
                    Map(plan.Buildings, (ref int cell) => Field(ref cell));
                    Field(ref plan.Roads);
                    Map(plan.Decor, (ref string type) => Field(ref type));
                });
                s.Layouts.Check();
            }
            if (_version >= FormsVersion)
            {
                if (Reading) s.Evolution.Reached.Clear(); // the living ones were added above and are in this list too
                Set(s.Evolution.Reached);
                foreach (string id in s.Evolution.Reached) Check(Evolution.Of(id) != null);
            }
            if (_version >= FavoritesVersion)
            {
                Set(s.Favorites);
                foreach (string id in s.Favorites) Check(s.AnyDragon(id) != null);
            }
            if (_version >= MasteryVersion)
            {
                if (_view) s.Mastery.Enabled = Flag(s.Mastery.Enabled);
                Map(s.Mastery.Exp, (ref int exp) => Field(ref exp));
                s.Mastery.Check(s);
            }
            if (_view && _version >= StatusesVersion) s.StatusesEnabled = Flag(s.StatusesEnabled);
            // Like the statuses: a second form is saved with the others, only the flag is new.
            if (_view && _version >= SecondFormsVersion) s.Evolution.SecondEnabled = Flag(s.Evolution.SecondEnabled);
            if (_version >= HistoryVersion)
            {
                if (_view) s.History.Enabled = Flag(s.History.Enabled);
                Items(s.History.Items, item =>
                {
                    Field(ref item.At); Field(ref item.Kind); Field(ref item.Subject); Field(ref item.Level);
                    Map(item.Amounts, (ref long amount) => Field(ref amount));
                });
                s.History.Check();
            }
            if (_version >= SkillSetsVersion)
            {
                if (_view) s.SkillSets.Enabled = Flag(s.SkillSets.Enabled);
                Map(s.SkillSets.Items, Strings);
                s.SkillSets.Check(s);
            }
            if (_version >= MemoriesVersion)
            {
                if (_view) s.Memories.Enabled = Flag(s.Memories.Enabled);
                Items(s.Memories.Items, m =>
                {
                    Field(ref m.At); Field(ref m.DragonId); Field(ref m.Kind); Field(ref m.Subject); Field(ref m.Count);
                });
                Map(s.Memories.Won, (ref int won) => Field(ref won));
                s.Memories.Check(s);
            }
            if (_version >= TurnsVersion)
            {
                Map(s.Decor.Turns, (ref int angle) => Field(ref angle));
                s.Decor.Check();
                foreach (var (_, plan) in s.Layouts.Plans.OrderBy(slot => slot.Key, StringComparer.Ordinal))
                    Map(plan.Turns, (ref int angle) => Field(ref angle));
                s.Layouts.Check();
            }
            // The proof itself is saved with each egg and dragon. The player only hears which dragons qualify.
            if (_view && _version >= HeritageVersion)
            {
                s.Evolution.ThirdEnabled = Flag(s.Evolution.ThirdEnabled);
                var heirs = Reading ? s.Evolution.Heirs : Evolution.HeirsOf(s);
                Set(heirs);
                foreach (string id in heirs) Check(s.AnyDragon(id) != null);
            }
            // Which gifts were given follows from the forms reached, so only the switch is new.
            if (_view && _version >= FormGiftsVersion) s.Evolution.RewardsEnabled = Flag(s.Evolution.RewardsEnabled);
            if (_version >= BranchesVersion)
            {
                if (_view) s.Evolution.BranchEnabled = Flag(s.Evolution.BranchEnabled);
                var tries = Evolution.TriesOf(s);
                Map(tries, (ref EvolutionTries t) => { t ??= new EvolutionTries(); Field(ref t.Extra); Field(ref t.Switches); Field(ref t.NextSwitchAt); });
                Evolution.Restore(s, tries);
            }
            s.Evolution.CheckSwitches(s);
        }

        void Festival(FestivalBook book)
        {
            if (_view) book.Enabled = Flag(book.Enabled);
            Field(ref book.Week); Field(ref book.Days); Field(ref book.Claimed);
            Set(book.Owned);
            for (int i = 0; i < (_version >= OutfitVersion ? book.Worn.Length : 3); i++) Field(ref book.Worn[i]);
            if (_version >= HolidayVersion)
            {
                Field(ref book.Holiday); Field(ref book.HolidayDays); Field(ref book.HolidayClaimed);
                Field(ref book.LastDay); Field(ref book.ReturnDay); Field(ref book.ReturnMarks); Field(ref book.ReturnClaimed);
                Strings(ref book.ReturnRewards);
            }
            book.Check();
            if (!_view) return;
            // The cosmetics of this week. The player reads the calendar without knowing what later weeks give.
            string[] rewards = Reading || book.Week == 0 ? Array.Empty<string>() : Festivals.Rewards(book.Week);
            Strings(ref rewards);
            if (_version < HolidayVersion) return;
            string[] feast = Reading || book.Holiday == null ? Array.Empty<string>() : Festivals.HolidayRewards(book.Holiday);
            Strings(ref feast);
        }

        void Builds(IslandState s)
        {
            Items(s.Builds.Orders, o =>
            {
                Field(ref o.BuildingId); Field(ref o.Level); Field(ref o.Step); Vector(ref o.Cost, Price);
            });
            s.Builds.Check(s);
        }

        void Specs(IslandState s)
        {
            Map(s.Specs.Items, (ref BuildingSpec item) =>
            {
                if (Reading) item = new BuildingSpec();
                Field(ref item.Id); Field(ref item.NextId);
                Field(ref item.StartAt); Field(ref item.EndAt); Vector(ref item.Cost, Price);
            });
            s.Specs.Check(s);
        }

        void Work(IslandState s)
        {
            Slot<WorkPost> slot = (ref WorkPost post) =>
            {
                if (Reading) post = new WorkPost();
                Field(ref post.DragonId); Field(ref post.Bonus);
            };
            Map(s.Work.Posts, slot);
            if (_version >= ProjectsVersion) Map(s.Work.Projects, slot);
            s.Work.Check(s);
        }

        void Wild(IslandState s)
        {
            var w = s.Wild;
            Field(ref w.NextSpawnAt); Field(ref w.Dice); Field(ref w.Count);
            Map(w.Items, (ref Obstacle item) =>
            {
                if (Reading) item = new Obstacle();
                Field(ref item.TypeId); Field(ref item.X); Field(ref item.Y); Field(ref item.ClearAt); Field(ref item.Reward);
            });
            w.Check();
        }

        void Core(IslandState s, bool includeHistory)
        {
            var c = s.Core;
            if (_view) c.Enabled = Flag(c.Enabled);
            Field(ref c.Tended); Field(ref c.Defended); Field(ref c.Sheltered); Field(ref c.Missed);
            Field(ref c.TendEndsAt); Field(ref c.StormAt); Field(ref c.EndsAt); Field(ref c.NextAt);
            Field(ref c.TenderId); Field(ref c.StageId); Field(ref c.StormLive);
            Field(ref c.LastId); Field(ref c.LastAt); Field(ref c.LastResult);
            if (includeHistory)
            {
                Optional(ref c.LastBattle, b => BoundedBattle(b,
                    (Reading ? _in.BaseStream : _out.BaseStream).Position));
                Check((c.LastBattle == null) == (c.LastId == null));
                if (c.LastBattle != null)
                    Check(PveCatalog.P1.Get(c.LastBattle.StageId) != null &&
                        (c.LastResult != "won" || c.LastBattle.Win) && (c.LastResult != "lost" || !c.LastBattle.Win));
            }
            Check(c.Defended >= 0 && c.Sheltered >= 0 && c.Missed >= 0 &&
                (long)c.Defended + c.Sheltered + c.Missed <= c.Tended);
            Check(c.LastId == null ? c.LastAt == 0 && c.Defended == 0 :
                Guid.TryParseExact(c.LastId, "N", out _) && c.LastAt > 0);
            Check(c.LastResult == null || c.LastResult == "missed" && c.Missed > 0 ||
                c.LastResult == "sheltered" && c.Sheltered > 0 || c.LastResult == "won" && c.Defended > 0 ||
                c.LastResult == "lost" && c.LastId != null);
            Check(c.TendEndsAt >= 0 && c.NextAt >= 0 && c.StormAt >= 0 && c.EndsAt >= 0);
            if (c.StormAt == 0)
                Check(c.StageId == null && !c.StormLive && c.TendEndsAt == 0 && c.EndsAt == 0);
            else
                Check(c.NextAt == 0 && PveCatalog.P1.Get(c.StageId) != null &&
                    c.EndsAt - c.StormAt == IslandCoreState.StormSeconds &&
                    (c.TendEndsAt > 0 ? !c.StormLive && c.StormAt - c.TendEndsAt == IslandCoreState.WarningSeconds
                        : c.Tended > 0));
            if (c.TenderId != null)
            {
                var task = s.Dragon(c.TenderId)?.Task;
                Check(c.TendEndsAt > 0 && task?.Kind == "core" && task.EndAt == c.TendEndsAt &&
                    s.Building(task.BuildingId)?.TypeId == BuildingCatalog.Hq);
            }
            Check(!s.Dragons.Exists(d => d.Task?.Kind == "core" && d.Id != c.TenderId));
        }

        void World(IslandState s, bool includeHistory)
        {
            var w = s.World;
            // Server configuration is sent to the player but never trusted on restore.
            if (_view) w.Enabled = Flag(w.Enabled);
            if (Reading) w.Discovered.Clear();
            Set(w.Discovered);
            Check(w.Discovered.Contains(WorldMapPresenter.HomeId));
            Map(w.Remaining, Field);
            Map(w.RespawnAt, Field);
            var map = WorldCatalog.P2Preview;
            foreach (string id in w.Discovered) Check(map.Get(id) != null);
            foreach (var item in w.Remaining)
            {
                var poi = map.Get(item.Key);
                Check(Expeditions.CanGather(poi) && w.Discovered.Contains(item.Key) &&
                    item.Value >= 0 && item.Value <= poi.Stock);
            }
            foreach (var item in w.RespawnAt)
                Check(item.Value > 0 && w.Remaining.TryGetValue(item.Key, out long left) && left == 0);
            if (_version >= RuinsVersion)
            {
                if (Reading) w.Cleared.Clear();
                Set(w.Cleared);
                foreach (string id in w.Cleared) Check(Array.Exists(Expeditions.Ruins, r => r.StageId == id));
            }
            Optional(ref w.Preview, Flight);
            Optional(ref w.LastReturn, m => Flight(m, includeHistory));
            Items(w.Missions, Flight);
            Check(w.Missions.Count <= 7);
            var busy = new HashSet<string>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var mission in w.Missions)
            {
                Check(ids.Add(mission.Id));
                foreach (string id in mission.DragonIds)
                {
                    var task = s.Dragon(id)?.Task;
                    Check(busy.Add(id) && task?.Kind == "expedition" &&
                        task.BuildingId == mission.Id && task.EndAt == mission.HomeAt);
                }
            }
        }

        void Flight(Expedition m) => Flight(m, false);

        void Flight(Expedition m, bool includeBattle)
        {
            Field(ref m.Id); Field(ref m.PoiId); Field(ref m.Resource); Field(ref m.StageId);
            Vector(ref m.DragonIds, Field, PveCatalog.TeamMax);
            Vector(ref m.Path, Field, 128);
            Field(ref m.StartAt); Field(ref m.ArriveAt); Field(ref m.ReturnAt); Field(ref m.HomeAt);
            Field(ref m.EnergyCost); Field(ref m.RateTenths); Field(ref m.Cargo);
            Field(ref m.Arrived); Field(ref m.Loaded);
            // Practice outcomes stay private until the return. Routine pushes
            // keep using the last transferred replay, as for campaign history.
            if (!_view || includeBattle)
            {
                Optional(ref m.Battle, b => BoundedBattle(b,
                    (Reading ? _in.BaseStream : _out.BaseStream).Position));
                Check(m.Battle == null || m.StageId == m.Battle.StageId);
            }
            if (_version >= RuinsVersion)
            {
                Field(ref m.GiftId); Field(ref m.Gift);
                Check(m.Gift >= 0 && (m.Gift > 0) == (m.GiftId is "gold" or "diamond") && (m.Gift == 0 || m.Arrived));
            }
            bool won = m.Won && (!_view || m.Arrived);
            Field(ref won);
            if (Reading) m.Won = won;
            Check(Guid.TryParseExact(m.Id, "N", out _) && m.PoiId != null &&
                m.DragonIds?.Length > 0 && m.Path?.Length >= 2 &&
                m.Path[0] == WorldMapPresenter.HomeId && m.Path[m.Path.Length - 1] == m.PoiId &&
                m.StartAt > 0 && m.ArriveAt > m.StartAt && m.ReturnAt >= m.StartAt && m.HomeAt >= m.ReturnAt &&
                m.EnergyCost >= 0 && m.EnergyCost <= 100 && m.RateTenths >= 0 && m.Cargo >= 0);
            var map = WorldCatalog.P2Preview;
            var poi = map.Get(m.PoiId);
            Check(poi != null && (m.StageId == null || Expeditions.Holds(m.PoiId, m.StageId)) &&
                (m.Resource == null ? m.Cargo == 0 : Expeditions.CanGather(poi) &&
                    m.Resource == poi.Resource && m.Cargo <= poi.Stock));
            for (int i = 1; i < m.Path.Length; i++)
            {
                string a = m.Path[i - 1], b = m.Path[i];
                Check(map.Routes.Exists(r => r.From == a && r.To == b || r.From == b && r.To == a));
            }
        }

        void History(List<BattleRecord> history)
        {
            int count = Count(history.Count, BattleRecord.Limit);
            var stream = Reading ? _in.BaseStream : _out.BaseStream;
            for (int i = 0; i < count; i++)
            {
                long start = stream.Position;
                var r = Reading ? new BattleRecord { Outcome = new BattleOutcome() } : history[i];
                Check(r?.Outcome != null);
                Field(ref r.Sequence); Field(ref r.PlayedAt); Field(ref r.Tactics);
                Check(r.Sequence > 0 && r.PlayedAt > 0 && r.PlayedAt <= DateTimeOffset.MaxValue.ToUnixTimeSeconds() &&
                    Array.IndexOf(PvePresenter.Tactics, r.Tactics) >= 0);
                if (i != 0) Check(r.Sequence < history[i - 1].Sequence && r.PlayedAt <= history[i - 1].PlayedAt);

                BoundedBattle(r.Outcome, start);
                if (Reading) history.Add(r);
            }
        }

        void BoundedBattle(BattleOutcome b, long start)
        {
            var stream = Reading ? _in.BaseStream : _out.BaseStream;
            long offset = stream.Position;
            int remaining = _remaining;
            Battle(b);
            if (!Reading && stream.Position - start > MaxBattleBytes)
            {
                // Keep a summary if the full record exceeds the D23 budget.
                // The live outcome and its idempotent receipt keep their original events.
                stream.SetLength(offset);
                _remaining = remaining;
                Battle(b, summary: true);
            }
            Check(stream.Position - start <= MaxBattleBytes);
            Check(!string.IsNullOrEmpty(b.StageId) && b.Seconds > 0 && b.Seconds <= PveCatalog.TimeoutSeconds &&
                b.Team.Count > 0 && b.Team.Count <= PveCatalog.TeamMax);
            int slots = 0;
            foreach (string id in b.Team)
            {
                var portrait = b.Portraits?.Get(id);
                Check(portrait != null && (slots & (1 << portrait.Slot)) == 0);
                slots |= 1 << portrait.Slot;
            }
        }

        void Account(AccountState a)
        {
            Field(ref a.Uid); Field(ref a.CreatedAt); Field(ref a.Region);
            Field(ref a.LeaderName); Field(ref a.LeaderModel); Field(ref a.LeaderLevel);
            Field(ref a.LeaderExp); Field(ref a.LeaderNextXp);
            Field(ref a.HqLevel); Field(ref a.BuildersOwned);
            Field(ref a.TutorialDone); Set(a.TutorialFlags);
            Set(a.TitlesOwned); Field(ref a.EquippedTitle); Field(ref a.RepresentativeDragonId);
            Field(ref a.LinkedProvider); Field(ref a.LinkedEmail);
        }

        void Job(JobState j)
        {
            Field(ref j.Id);
            int kind = Int((int)j.Kind);
            Check(kind >= 0 && kind <= (int)JobKind.Breed);
            if (Reading) j.Kind = (JobKind)kind;
            Field(ref j.TargetId); Field(ref j.BuildingName); Field(ref j.TargetLevel);
            Field(ref j.EggId);
            EggIdentity(ref j.SpeciesId, ref j.Rarity, j.Inheritance);
            Strings(ref j.ParentIds); Field(ref j.StartAt); Field(ref j.EndAt);
            Vector(ref j.Cost, Price);
            if (!_view) DemoInheritance.Transfer(this, ref j.Inheritance);
        }

        void Price(ref (string res, long amount) p)
        {
            Field(ref p.res); Field(ref p.amount);
        }

        void Building(BuildingState b)
        {
            Field(ref b.Id); Field(ref b.TypeId); Field(ref b.Level); Field(ref b.Step);
            Field(ref b.X); Field(ref b.Y); Field(ref b.Rotation);
            Field(ref b.RatePerHourMilli); Field(ref b.BufferCap);
            Field(ref b.LastSettledAt); Field(ref b.CarryMilli);
        }

        // The save and retry receipt retain the actual outcome. The client
        // sees it only on the claimed dragon. Keep the same wire field order.
        void EggIdentity(ref string species, ref string rarity, DemoInheritance birth)
        {
            if (_view && !Reading && birth != null)
            {
                Text(null);
                Text(null);
                return;
            }
            Field(ref species);
            Field(ref rarity);
        }

        void Egg(EggState e)
        {
            Field(ref e.Id);
            EggIdentity(ref e.SpeciesId, ref e.Rarity, e.Inheritance);
            Field(ref e.Source); Field(ref e.ReceivedAt); Strings(ref e.ParentIds);
            if (!_view) DemoInheritance.Transfer(this, ref e.Inheritance);
            else
            {
                // Keep the correct duration without revealing the species before claiming.
                int seconds = Int(Reading ? 0 : HatchPresenter.HatchSeconds(e, P1Rules.Default));
                Check(seconds > 0 && seconds <= SpeciesCatalog.HatchMaxSeconds);
                if (Reading) e.ProjectedHatchSeconds = seconds;
            }
        }

        void Dragon(DragonState d)
        {
            Field(ref d.Id); Field(ref d.SpeciesId); Field(ref d.SpeciesName);
            Field(ref d.Nickname); Field(ref d.Rarity);
            Field(ref d.Level); Field(ref d.Exp); Field(ref d.NextXp);
            d.Age = Age(d.Age);
            Field(ref d.ElementPrimary); Strings(ref d.ElementSecondary);
            Field(ref d.Satiety); Field(ref d.Energy); Field(ref d.Health);
            Optional(ref d.Task, Task); Field(ref d.Evolving); Optional(ref d.Stats, Stats);
            Field(ref d.BornAt); Strings(ref d.ParentIds); Field(ref d.BreedReadyAt);
            DemoGrowth.Transfer(this, d);
            if (!_view) DemoInheritance.Transfer(this, ref d.Inheritance);
            Items(d.Skills, Skill); Map(d.KnownGenes, Field); Items(d.ElementStats, Element);
            for (int i = 0; i < d.GearPresets.Length; i++)
            {
                Strings(ref d.GearPresets[i]);
                Check(d.GearPresets[i]?.Length == 3);
            }
            Field(ref d.ActivePreset); Field(ref d.LastRosterMoveAt);
            Check(d.ActivePreset >= 0 && d.ActivePreset < d.GearPresets.Length);
        }

        void Ancestor(ref LineageNode a)
        {
            if (Reading) a = new LineageNode();
            Field(ref a.Id); Field(ref a.SpeciesId); Field(ref a.Element);
            Field(ref a.Name); Field(ref a.Released); Strings(ref a.ParentIds);
        }

        void Task(DragonTask t)
        {
            Field(ref t.Kind); Field(ref t.BuildingId); Field(ref t.BuildingName); Field(ref t.EndAt);
        }

        void Stats(CombatStats s)
        {
            Field(ref s.Hp); Field(ref s.Atk); Field(ref s.Def); Field(ref s.Spd);
            Field(ref s.Crit); Field(ref s.Res);
            if (_version < StatsVersion) return;
            Field(ref s.HpBody); Field(ref s.AtkBody); Field(ref s.DefBody);
            Field(ref s.HpGear); Field(ref s.AtkGear); Field(ref s.DefGear);
        }

        void Skill(DragonSkill s)
        {
            Field(ref s.Id); Field(ref s.Level); Field(ref s.Slot); Field(ref s.Innate);
        }

        void Element(ElementStat s)
        {
            Field(ref s.Element); Field(ref s.Affinity); Field(ref s.Mastery);
        }

        void Gear(GearState g)
        {
            Field(ref g.Id); Field(ref g.DefId); Field(ref g.Enhance); Field(ref g.Fails); Field(ref g.DragonId);
        }

        void Mail(MailState m)
        {
            Field(ref m.Id); Field(ref m.Kind); Field(ref m.Title); Field(ref m.Body);
            Field(ref m.CreatedAt); Field(ref m.ExpiresAt); Field(ref m.ReadAt); Field(ref m.ClaimedAt);
            Field(ref m.WaitingReason); Field(ref m.NeedsChoice);
            Vector(ref m.Rewards, Reward);
            Check(m.Rewards != null);
        }

        void Reward(ref QuestReward reward)
        {
            if (Reading) reward = new QuestReward();
            int kind = Int((int)reward.Type);
            Check(kind >= 0 && kind <= (int)QuestReward.Kind.Egg);
            if (Reading) reward.Type = (QuestReward.Kind)kind;
            Field(ref reward.Id); Field(ref reward.Qty);
        }

        void Command(FakeReceipt r)
        {
            Field(ref r.RequestId);
            if (!_view && Flag(r.DemoCommand.HasValue))
            {
                var request = r.DemoCommand.GetValueOrDefault();
                Field(ref request.endpoint); Field(ref request.target); Field(ref request.payload);
                if (Reading) r.DemoCommand = request;
            }
            Field(ref r.Accepted); Field(ref r.ErrorCode); Field(ref r.SettledAt);
            Field(ref r.Pending); Field(ref r.RetryAfterMs); Field(ref r.BattleId); Field(ref r.SessionEpoch);
            Map(r.BalanceDelta, Field); Map(r.SatietyAfter, Field);
            Field(ref r.BuildingsCollected); Map(r.CollectedMilli, Field);
            Field(ref r.CollectedResource); Field(ref r.CollectedAmount);
            Optional(ref r.StartedJob, Job); Optional(ref r.NewBuilding, Building); Field(ref r.RemovedBuilding);
            Field(ref r.QuestClaimKey); Vector(ref r.QuestRewards, Reward);
            Map(r.ItemDelta, Field); Field(ref r.LeaderXp); Items(r.NewEggs, Egg);
            Field(ref r.EggConsumed); Field(ref r.ClaimedJobId); Optional(ref r.NewDragon, Dragon);
            Field(ref r.HatchPreserved); Field(ref r.CodexFirst);
            Field(ref r.RosterDragon); Field(ref r.RosterDestination); Field(ref r.RosterSwapDragon);
            Strings(ref r.BreedParents); Map(r.BreedReadyAt, Field);
            Field(ref r.SkillDragonId); Field(ref r.SkillLearned); Field(ref r.SkillUpgraded);
            Strings(ref r.SkillSlots); Field(ref r.SkillLevel);
            Map(r.JobEndAt, Field); Field(ref r.TicketId); Strings(r.MailClaimed); Field(ref r.MailSkipped);
            Map(r.ProgressDelta, Field); Optional(ref r.Battle, Battle); Field(ref r.Tactics);
            Map(r.DragonXp, Field); Map(r.GearOwner, Field); Field(ref r.GearPresetDragon);
            Field(ref r.GearPresetIndex); Strings(ref r.GearPresetIds); Field(ref r.GearEnhanced);
            Field(ref r.GearEnhanceOk); Field(ref r.GearLevel); Field(ref r.GearFails);
            Field(ref r.CraftRecipe); Field(ref r.CraftQty); Items(r.NewGear, Gear);
            Field(ref r.LinkedProvider); Field(ref r.LinkedEmail);
            Field(ref r.LeaderCreatedName); Field(ref r.LeaderCreatedModel);
            Field(ref r.TutorialEvent); Field(ref r.TutorialCompleted); Field(ref r.TutorialBushCleared);
            Field(ref r.LevelUpDragon); Strings(r.JourneyEvents);
            Field(ref r.BuildersOwnedSet); Field(ref r.LevelUpTo);
            if (_version < TrialVersion) return;
            Field(ref r.TrialRuns); Field(ref r.TrialWins);
            Check(r.TrialRuns > 0 && r.TrialWins >= 0 && r.TrialWins <= r.TrialRuns);
        }

        void Battle(BattleOutcome b) => Battle(b, false);

        void Battle(BattleOutcome b, bool summary)
        {
            Field(ref b.StageId); Field(ref b.Win); Field(ref b.FirstWin); Field(ref b.Seconds);
            Vector(ref b.Rewards, Reward); Field(ref b.Xp); Strings(b.Team);
            Optional(ref b.Portraits, replay => replay.Transfer(this));
            int n = Count(b.EnemyMaxima.Count);
            for (int i = 0; i < n; i++)
            {
                int hp = Int(Reading ? 0 : b.EnemyMaxima[i]);
                if (Reading) b.EnemyMaxima.Add(hp);
            }
            Map(b.Progress, Progress);
            if (summary) Count(0);
            else Items(b.Log, Event);
            Field(ref b.EnemyId); Field(ref b.EnemyHpMax); Map(b.HpMax, Field); Field(ref b.Timeout);
        }

        void Progress(ref (int before, int after, int xp) record)
        {
            Field(ref record.before); Field(ref record.after); Field(ref record.xp);
        }

        void Event(BattleEvent e)
        {
            Field(ref e.Tick); Field(ref e.EnemyIndex); Field(ref e.EnemyActorIndex); Field(ref e.SkillId);
            Field(ref e.Actor); Field(ref e.Target); Field(ref e.Amount);
            Field(ref e.Crit); Field(ref e.Counter); Field(ref e.Heal); Field(ref e.Defeat); Field(ref e.Cast);
        }

        // A newer heartbeat can supersede an unread battle push. Retain only
        // the exact report for this profile and trip or defense.
        public static void RetainFlightReplay(IslandState next, IslandState previous)
        {
            if (next?.Pve.HistoryOmitted != true || previous == null || previous.Account.Uid != next.Account.Uid)
                return;
            var trip = next.World.LastReturn;
            if (trip != null && trip.Battle == null && previous.World.LastReturn?.Id == trip.Id)
                trip.Battle = previous.World.LastReturn.Battle;
            if (next.Core.LastBattle == null && next.Core.LastId != null && previous.Core.LastId == next.Core.LastId)
                next.Core.LastBattle = previous.Core.LastBattle;
        }

        /// <summary>
        /// Adopt a freshly decoded snapshot without disconnecting UI observers. The caller
        /// owns pending keys, connectivity and the single presentation notification.
        /// </summary>
        public static void CopyInto(IslandState destination, IslandState source)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (ReferenceEquals(destination, source)) return;
            var d = destination;
            var s = source;
            // These two badges are local presentation state. Keep them across
            // refreshes of this UID, without carrying them into another profile.
            bool sameProfile = d.Account?.Uid == s.Account.Uid;
            if (sameProfile)
            {
                foreach (var letter in d.Mail)
                {
                    if (!letter.ReadAt.HasValue) continue;
                    var next = s.MailById(letter.Id);
                    if (next != null && !next.ReadAt.HasValue) next.ReadAt = letter.ReadAt;
                }
            }
            else d.SeenItems.Clear();
            RetainFlightReplay(s, d);
            d.Account = s.Account;
            d.World = s.World;
            d.Core = s.Core;
            d.Research = s.Research;
            d.Builds = s.Builds;
            d.Specs = s.Specs;
            d.Work = s.Work;
            d.Feeding = s.Feeding;
            d.Wild = s.Wild;
            d.Roads = s.Roads;
            d.Decor = s.Decor;
            d.Layouts = s.Layouts;
            d.Mastery = s.Mastery;
            d.StatusesEnabled = s.StatusesEnabled;
            d.SkillSets = s.SkillSets;
            d.Memories = s.Memories;
            d.Genome = s.Genome;
            d.Evolution = s.Evolution;
            d.Forge = s.Forge;
            d.StoryEnabled = s.StoryEnabled;
            d.ScrollsEnabled = s.ScrollsEnabled;
            d.MoreWeekly = s.MoreWeekly;
            d.Festival = s.Festival;
            d.Land = s.Land;
            d.ActiveCap = s.ActiveCap;
            d.HatchSlots = s.HatchSlots;
            d.TutorialBush = s.TutorialBush;
            d.CodexClaimable = s.CodexClaimable;
            d.RecommendedUpdate = s.RecommendedUpdate;
            d.SessionEpoch = s.SessionEpoch;
            d.NextEventAt = s.NextEventAt;
            d.Revision = s.Revision;
            Replace(d.AppliedDemoRequests, s.AppliedDemoRequests);
            Replace(d.Balances, s.Balances); Replace(d.Inventory, s.Inventory); Replace(d.Lineage, s.Lineage);
            Replace(d.Jobs, s.Jobs); Replace(d.Buildings, s.Buildings); Replace(d.Eggs, s.Eggs);
            Replace(d.Dragons, s.Dragons); Replace(d.Preserved, s.Preserved);
            Replace(d.Mail, s.Mail); Replace(d.Gear, s.Gear);
            Replace(d.Favorites, s.Favorites); Replace(d.CodexSpecies, s.CodexSpecies); Replace(d.CodexSeen, s.CodexSeen);
            d.SeenItems.UnionWith(s.SeenItems);
            Replace(d.Quests.Lifetime, s.Quests.Lifetime); Replace(d.Quests.Claimed, s.Quests.Claimed);
            Replace(d.Quests.Daily, s.Quests.Daily); Replace(d.Quests.Weekly, s.Quests.Weekly);
            d.Quests.DayId = s.Quests.DayId;
            d.Quests.WeekId = s.Quests.WeekId;
            Replace(d.Pve.FirstWins, s.Pve.FirstWins);
            d.Pve.RepeatUsed = s.Pve.RepeatUsed;
            d.Pve.RepeatDay = s.Pve.RepeatDay;
            d.Pve.LastStage = s.Pve.LastStage;
            d.Pve.LastLineup = s.Pve.LastLineup;
            d.Pve.Tactics = s.Pve.Tactics;
            if (!s.Pve.HistoryOmitted || !sameProfile)
            {
                Replace(d.Pve.History, s.Pve.History);
                d.Pve.HistoryOmitted = s.Pve.HistoryOmitted;
            }
        }

        static void Replace<T>(ICollection<T> destination, ICollection<T> source)
        {
            destination.Clear();
            foreach (T value in source) destination.Add(value);
        }
    }

    public sealed partial class DemoGrowth
    {
        internal static void Transfer(IslandSnapshotCodec archive, DragonState dragon)
        {
            var g = dragon.Growth;
            if (!archive.Flag(g != null)) return;
            var size = DemoGrowthCatalog.Size(SpeciesCatalog.P1.Get(dragon.SpeciesId)?.Size);
            IslandSnapshotCodec.Check(size.baby > 0);
            if (archive.Reading) g = dragon.Growth = new DemoGrowth(dragon, 0, false, size);
            archive.Field(ref g._last); archive.Field(ref g._elapsed);
            archive.Field(ref g._preserved); archive.Field(ref g._fed);
            archive.Field(ref g._loss); archive.Field(ref g._energy); archive.Field(ref g._health);
            IslandSnapshotCodec.Check(g._last >= 0 && g._elapsed >= 0 &&
                g._elapsed < (dragon.Age == AgeStage.Baby ? size.baby : size.juvenile) &&
                g._loss >= 0 && g._loss < Hour && g._energy >= 0 && g._energy < Hour &&
                g._health >= 0 && g._health < Hour);
        }

        struct Clock
        {
            public int Used, Cut;
            public long At;
        }

        // A save keeps only what the catalyst took off. The player also sees when a young dragon grows up
        // and what the next catalyst would do.
        static bool HasClock(DragonState d, bool view) => d.Growth != null && (d.Growth._catalyst > 0 || view && NextAt(d) != 0);

        internal static bool HasClocks(IslandState s, bool view)
        {
            foreach (var d in s.Dragons) if (HasClock(d, view)) return true;
            foreach (var d in s.Preserved) if (HasClock(d, view)) return true;
            return false;
        }

        internal static void TransferClocks(IslandSnapshotCodec archive, IslandState s, bool view)
        {
            var clocks = new Dictionary<string, Clock>();
            if (!archive.Reading)
                foreach (var herd in new[] { s.Dragons, s.Preserved })
                    foreach (var d in herd)
                        if (HasClock(d, view)) clocks[d.Id] = new Clock { Used = d.Growth._catalyst, At = NextAt(d), Cut = CatalystCut(d) };
            archive.Map(clocks, (ref Clock clock) =>
            {
                archive.Field(ref clock.Used);
                if (!view) return;
                archive.Field(ref clock.At); archive.Field(ref clock.Cut);
            });
            if (!archive.Reading) return;
            foreach (var pair in clocks)
            {
                var d = s.AnyDragon(pair.Key);
                int used = pair.Value.Used;
                IslandSnapshotCodec.Check(d?.Growth != null && d.Age != AgeStage.Adult && (view || used > 0) && used >= 0 && used <= d.Growth.MostCatalyst(d));
                d.Growth._catalyst = used;
            }
        }
    }

    internal sealed partial class DemoInheritance
    {
        DemoInheritance(string species, string rarity, string element, string[] extras, string[] ancestors, int a, int b, int[] potential = null, int proof = 0, bool ancient = false)
        {
            SpeciesId = species;
            Rarity = rarity;
            primary = element;
            secondary = extras;
            grandparents = ancestors;
            fromA = a;
            fromB = b;
            Potential = potential;
            Proof = proof;
            Ancient = ancient;
        }

        internal static bool HasProofs(IslandState s)
        {
            static bool Has(DemoInheritance birth) => birth != null && (birth.Proof != 0 || birth.Ancient);
            return s.Dragons.Exists(d => Has(d.Inheritance)) || s.Preserved.Exists(d => Has(d.Inheritance)) || s.Eggs.Exists(e => Has(e.Inheritance)) || s.Jobs.Exists(j => Has(j.Inheritance));
        }

        internal static void Transfer(IslandSnapshotCodec archive, ref DemoInheritance birth)
        {
            if (!archive.Flag(birth != null)) return;
            string species = archive.Text(birth?.SpeciesId), rarity = archive.Text(birth?.Rarity);
            string element = archive.Text(birth?.primary);
            string[] extras = birth?.secondary, ancestors = birth?.grandparents;
            archive.Strings(ref extras); archive.Strings(ref ancestors);
            int a = archive.Int(birth?.fromA ?? 0), b = archive.Int(birth?.fromB ?? 0);
            IslandSnapshotCodec.Check(!string.IsNullOrEmpty(species) && !string.IsNullOrEmpty(rarity)
                && extras != null && ancestors != null);
            int[] potential = birth?.Potential;
            if (archive.HasGenome && archive.Flag(potential != null))
            {
                potential ??= new int[DemoInheritanceCatalog.Potentials.Length];
                for (int i = 0; i < potential.Length; i++)
                {
                    potential[i] = archive.Int(potential[i]);
                    IslandSnapshotCodec.Check(potential[i] >= 0 && potential[i] <= 10);
                }
            }
            int proof = birth?.Proof ?? 0;
            bool ancient = birth?.Ancient ?? false;
            if (archive.HasHeritage)
            {
                proof = archive.Int(proof);
                ancient = archive.Flag(ancient);
                IslandSnapshotCodec.Check(proof >= 0 && proof <= 2);
            }
            if (archive.Reading) birth = new DemoInheritance(species, rarity, element, extras, ancestors, a, b, potential, proof, ancient);
        }
    }
}

namespace WingsToLight.Domain.Presenters
{
    using WingsToLight.Domain.State;

    public sealed partial class DemoReplay
    {
        internal void Transfer(IslandSnapshotCodec archive)
        {
            archive.Map(_portraits, (ref Portrait p) =>
            {
                string species = archive.Text(p?.SpeciesId), element = archive.Text(p?.Element);
                var name = p?.Name ?? default;
                archive.Field(ref name);
                var age = archive.Age(p?.Age ?? default);
                int slot = archive.Int(p?.Slot ?? 0);
                IslandSnapshotCodec.Check(slot >= 0 && slot < PveCatalog.TeamMax);
                var visible = new Dictionary<string, string>(StringComparer.Ordinal);
                if (!archive.Reading)
                    foreach (var pair in p.Traits) visible.Add(pair.Key, pair.Value);
                archive.Map(visible, archive.Field);
                if (archive.Reading) p = new Portrait(species, element, name, age, slot, visible);
            });
        }

        public sealed partial class Portrait
        {
            internal Portrait(string species, string element, Text2 name, AgeStage age, int slot, Dictionary<string, string> traits)
            {
                SpeciesId = species;
                Element = element;
                Name = name;
                Age = age;
                Slot = slot;
                Traits = new ReadOnlyDictionary<string, string>(traits);
            }
        }
    }
}
