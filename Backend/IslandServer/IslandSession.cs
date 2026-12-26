using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using WingsToLight.Core;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer
{
    // One OS-locked island, one writer. A transaction is confirmed only after
    // both the complete snapshot and the last receipt have reached storage.
    internal sealed class IslandSession : IDisposable
    {
        const int Format = 1;
        readonly Func<long> _clock;
        readonly IslandStore _store;
        readonly FeaturePause _pause;
        readonly long _previousVisit;
        IslandState _island;
        long _sequence, _saved, _now;
        int _finished, _grown;
        byte[] _fingerprint;
        FakeReceipt _last;
        bool _first = true, _failed;
        readonly bool _capture = BattleCapture.Enabled;
        readonly string _directory;

        internal IslandSession(string directory, Func<long> clock, bool? expeditions = null, bool? survival = null,
            bool? research = null, bool? decorations = null, bool? genetics = null, bool? story = null, bool? evolution = null, bool? achievements = null,
            bool? events = null, bool? forge = null, bool? scrolls = null, bool? weekly = null, bool? festivals = null,
            bool? layouts = null, bool? mastery = null, bool? statuses = null, bool? secondForms = null, bool? history = null,
            bool? skillSets = null, bool? memories = null, bool? thirdForms = null, bool? formRewards = null, bool? branches = null, bool p1Only = false)
        {
            // P1 isolation takes precedence over inherited options in both worker entry points.
            bool Enabled(bool? option, string name) =>
                !p1Only && (option ?? (Environment.GetEnvironmentVariable(name) == "1"));

            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _store = new IslandStore(directory);
            _directory = directory;
            _pause = new FeaturePause(directory);
            try
            {
                _now = _clock();
                if (_now <= 0) throw new InvalidDataException();
                byte[] record = _store.Load();
                if (record == null)
                {
                    _island = FakeIsland.CreateCampaign(_now, Guid.NewGuid().ToString("N"));
                    Persist();
                }
                else
                {
                    Restore(record);
                    _previousVisit = _saved;
                    _now = Math.Max(_now, _saved);
                }
                _island.World.Enabled = Enabled(expeditions, "WINGS_EXPEDITIONS");
                _island.Core.Enabled = Enabled(survival, "WINGS_SURVIVAL");
                _island.Research.Enabled = Enabled(research, "WINGS_RESEARCH");
                _island.Decor.Enabled = Enabled(decorations, "WINGS_DECORATIONS");
                _island.Layouts.Enabled = Enabled(layouts, "WINGS_LAYOUTS");
                _island.Mastery.Enabled = Enabled(mastery, "WINGS_MASTERY");
                _island.StatusesEnabled = Enabled(statuses, "WINGS_STATUSES");
                _island.History.Enabled = Enabled(history, "WINGS_HISTORY");
                _island.SkillSets.Enabled = Enabled(skillSets, "WINGS_SKILL_SETS");
                _island.Memories.Enabled = Enabled(memories, "WINGS_MEMORIES");
                _island.Genome.Enabled = Enabled(genetics, "WINGS_GENETICS");
                _island.StoryEnabled = Enabled(story, "WINGS_STORY");
                _island.Evolution.Enabled = Enabled(evolution, "WINGS_EVOLUTION");
                _island.Evolution.SecondEnabled = _island.Evolution.Enabled && Enabled(secondForms, "WINGS_EVOLUTION_E2");
                _island.Evolution.ThirdEnabled = _island.Evolution.SecondEnabled && Enabled(thirdForms, "WINGS_EVOLUTION_E3");
                _island.Evolution.RewardsEnabled = _island.Evolution.Enabled && Enabled(formRewards, "WINGS_EVOLUTION_REWARDS");
                _island.Evolution.BranchEnabled = _island.Evolution.Enabled && Enabled(branches, "WINGS_EVOLUTION_BRANCH");
                _island.AchievementsEnabled = Enabled(achievements, "WINGS_ACHIEVEMENTS");
                _island.EventsEnabled = Enabled(events, "WINGS_EVENTS");
                _island.ScrollsEnabled = Enabled(scrolls, "WINGS_SCROLLS");
                _island.MoreWeekly = Enabled(weekly, "WINGS_WEEKLY");
                _island.Festival.Enabled = Enabled(festivals, "WINGS_FESTIVALS");
                _island.Forge.Enabled = Enabled(forge, "WINGS_FORGE");
            }
            catch { _store.Dispose(); throw; }
        }

        internal IslandReply Handle(IslandRequest request)
        {
            if (_failed) throw new InvalidOperationException("Reopen the last committed island.");
            try { return Run(request ?? throw new InvalidDataException()); }
            catch
            {
                // No follow-up may observe or commit a partially applied command.
                _failed = true;
                throw;
            }
        }

        IslandReply Run(IslandRequest q)
        {
            _now = Math.Max(_now, _clock());
            using var engine = new FakeServer(_island, P1Rules.Default, () => _now,
                breedDraw: RandomNumberGenerator.GetInt32);
            long day = _island.Quests.DayId;
            bool opening = _first;
            bool returning = opening && _previousVisit > 0;
            var ages = returning ? _island.Dragons.ConvertAll(d => d.Age) : null;
            // Counted first: settling clears these.
            int back = !returning ? 0 :
                (_island.Core.TendEndsAt > _previousVisit && _island.Core.TendEndsAt <= _now ? 1 : 0) +
                (_island.Evolution.EndAt > _previousVisit && _island.Evolution.EndAt <= _now ? 1 : 0) +
                _island.World.Missions.FindAll(m => m.HomeAt > _previousVisit && m.HomeAt <= _now).Count;
            // Buildings that finish before a research level must do so at the old speed and
            // rate, and those after it at the new one, however long the player was away.
            var settled = new List<FakeCompletion>();
            int learned = 0;
            bool researched = false;
            for (long at = NextStart(); at > 0 && at <= _now; at = NextStart())
            {
                Settle(engine, at, settled);
                learned += Math.Max(0, _island.Research.Advance(_island, at));
                _island.Specs.Advance(_island, at);
                _island.Research.Refresh(_island);
                _island.Land.Advance(_island, at);
                _island.Wild.Advance(_island, at);
                Expeditions.Advance(_island, at);
                _island.Core.Advance(_island, at);
                _island.Feeding.Advance(_island); // before the helpers, so nobody works hungry with food in store
                _island.Work.Advance(_island, at);
                _island.Builds.Advance(_island, at); // after research, so a speed bonus finished now counts
                _island.Evolution.Advance(_island, at);
                researched = true;
            }
            Settle(engine, _now, settled);
            researched |= _island.Research.Advance(_island, _now) != 0;
            _island.Research.Refresh(_island);
            if (returning)
            {
                // Building and breeding jobs leave Jobs when settled. Incubation
                // remains claimable, so count its deadline only on the first visit.
                _finished = learned + settled.FindAll(c => !c.Biology && !c.JourneyChanged).Count +
                    back +
                    _island.Jobs.FindAll(j => j.Kind == JobKind.Incubate &&
                        j.EndAt > _previousVisit && j.EndAt <= _now).Count;
                for (int i = 0; i < ages.Count; i++)
                    if (_island.Dragons[i].Age > ages[i]) _grown++;
            }
            var lastFlight = _island.World.LastReturn;
            // Every outstanding timer settles even with new actions disabled.
            bool changed = researched || settled.Count != 0 || day != _island.Quests.DayId;
            changed |= Expeditions.Advance(_island, _now);
            changed |= _island.Core.Advance(_island, _now);
            changed |= _island.Land.Advance(_island, _now);
            changed |= _island.Wild.Advance(_island, _now);
            changed |= _island.History.Advance(_now);
            changed |= _island.Genome.Advance(_island, _now);
            changed |= _island.Work.Advance(_island, _now); // after dragons are home
            changed |= _island.Builds.Advance(_island, _now);
            changed |= _island.Evolution.Advance(_island, _now);
            if (changed) _island.NotifyChanged();
            bool write = _first || changed || _now - _saved >= 60;
            _first = false;
            FakeReceipt receipt = null;
            if (!q.IsRead)
            {
                using var bytes = new MemoryStream();
                q.Write(bytes);
                byte[] fingerprint = SHA256.HashData(bytes.ToArray());
                if (_last != null && q.Sequence == _sequence &&
                    CryptographicOperations.FixedTimeEquals(_fingerprint, fingerprint))
                {
                    receipt = _last;
                }
                else if (q.Uid != _island.Account.Uid || q.Sequence != _sequence + 1 ||
                    !Guid.TryParseExact(q.Id, "N", out _) || string.IsNullOrWhiteSpace(q.Endpoint) ||
                    q.Id == _last?.RequestId || _island.AppliedDemoRequests.Contains(q.Id))
                {
                    receipt = Reject(q, "REQUEST_CONFLICT");
                }
                else
                {
                    if (!Allowed(q) || _pause.Blocks(q.Endpoint)) receipt = Reject(q, "FEATURE_LOCKED");
                    else if (Forge.Handles(q.Endpoint, q.Payload) || Scrolls.Handles(q.Endpoint))
                    {
                        receipt = new FakeReceipt { RequestId = q.Id, Accepted = true, SettledAt = _now };
                        string error = Scrolls.Handles(q.Endpoint) ? Scrolls.Execute(_island, q.Endpoint, q.Target, receipt, _now)
                            : _island.Forge.Execute(_island, q.Endpoint, q.Target, q.Payload, _now, receipt, RandomNumberGenerator.GetInt32);
                        if (error != null) receipt = Reject(q, error);
                    }
                    else if (q.Endpoint.StartsWith("mission.", StringComparison.Ordinal) ||
                        q.Endpoint.StartsWith("core.", StringComparison.Ordinal) ||
                        q.Endpoint.StartsWith(BuildQueue.Prefix, StringComparison.Ordinal) ||
                        q.Endpoint is IslandLayout.MoveEndpoint or DragonNames.Endpoint or FreeFinish.BuildEndpoint or Specializations.Endpoint or Specializations.CancelEndpoint or Letters.TidyEndpoint ||
                        Workforce.Handles(q.Endpoint) || DragonHerd.Handles(q.Endpoint) || SkillTemplates.Handles(q.Endpoint) || q.Endpoint == AutoFeed.Endpoint || q.Endpoint == JourneyPresenter.Tree && q.Target != null ||
                        q.Endpoint == Roads.PlaceEndpoint && q.Payload != null || q.Endpoint == Roads.RemoveEndpoint || q.Endpoint == Land.Endpoint || Decorations.Handles(q.Endpoint) || Layouts.Handles(q.Endpoint) || q.Endpoint == Genome.StudyEndpoint || Evolution.Handles(q.Endpoint) || Achievements.Handles(q.Endpoint) || Festivals.Handles(q.Endpoint) || q.Endpoint.StartsWith(ResearchState.Prefix, StringComparison.Ordinal))
                    {
                        var gains = new Dictionary<string, long>();
                        var prizes = new List<QuestReward>();
                        var lessons = new Dictionary<string, long>(); // experience by dragon
                        string error = q.Endpoint.StartsWith(ResearchState.Prefix, StringComparison.Ordinal)
                            ? _island.Research.Execute(_island, q.Endpoint, q.Payload, _now)
                            : q.Endpoint == IslandLayout.MoveEndpoint
                            ? IslandLayout.Move(_island, q.Target, q.Payload)
                            : q.Endpoint == DragonNames.Endpoint
                            ? DragonNames.Rename(_island, q.Target, q.Payload)
                            : q.Endpoint == Letters.TidyEndpoint
                            ? Letters.Tidy(_island)
                            : q.Endpoint == FreeFinish.BuildEndpoint
                            ? FreeFinish.Execute(_island, q.Target, _now)
                            : q.Endpoint == JourneyPresenter.Tree
                            ? _island.Wild.Clear(_island, q.Target, _now)
                            : q.Endpoint == Land.Endpoint
                            ? _island.Land.Expand(_island, _now)
                            : q.Endpoint == Genome.StudyEndpoint
                            ? _island.Genome.Study(_island, q.Target, q.Payload, _now)
                            : Evolution.Handles(q.Endpoint)
                            ? _island.Evolution.Execute(_island, q.Endpoint, q.Target, q.Payload, _now, prizes, lessons)
                            : Achievements.Handles(q.Endpoint)
                            ? Achievements.Execute(_island, q.Endpoint, q.Target, prizes)
                            : Festivals.Handles(q.Endpoint)
                            ? Festivals.Execute(_island, q.Endpoint, q.Target, q.Payload, _now)
                            : Layouts.Handles(q.Endpoint)
                            ? _island.Layouts.Execute(_island, q.Endpoint, q.Target, q.Payload, _now)
                            : Decorations.Handles(q.Endpoint)
                            ? _island.Decor.Execute(_island, q.Endpoint, q.Target, q.Payload)
                            : q.Endpoint is Roads.PlaceEndpoint or Roads.RemoveEndpoint
                            ? _island.Roads.Execute(_island, q.Endpoint, q.Payload)
                            : q.Endpoint == AutoFeed.Endpoint
                            ? _island.Feeding.Execute(_island, q.Payload)
                            : DragonHerd.Handles(q.Endpoint)
                            ? DragonHerd.Execute(_island, q.Endpoint, q.Target, q.Payload, _now, gains)
                            : SkillTemplates.Handles(q.Endpoint)
                            ? _island.SkillSets.Execute(_island, q.Endpoint, q.Target, q.Payload, _now)
                            : Workforce.Handles(q.Endpoint)
                            ? _island.Work.Execute(_island, q.Endpoint, q.Target, q.Payload, _now)
                            : q.Endpoint is Specializations.Endpoint or Specializations.CancelEndpoint
                            ? _island.Specs.Execute(_island, q.Endpoint, q.Target, q.Payload, _now)
                            : q.Endpoint.StartsWith(BuildQueue.Prefix, StringComparison.Ordinal)
                            ? _island.Builds.Execute(_island, q.Endpoint, q.Target, q.Payload, _now)
                            : q.Endpoint.StartsWith("core.", StringComparison.Ordinal)
                            ? _island.Core.Execute(_island, q, _now)
                            : Expeditions.Execute(_island, q, _now);
                        receipt = error == null
                            ? new FakeReceipt { RequestId = q.Id, Accepted = true, SettledAt = _now }
                            : Reject(q, error);
                        foreach (var (res, amount) in gains) receipt.BalanceDelta[res] = amount;
                        foreach (var (id, xp) in lessons) receipt.DragonXp[id] = xp;
                        foreach (var prize in prizes)
                            if (prize.Type == QuestReward.Kind.Item) receipt.ItemDelta[prize.Id] = receipt.ItemDelta.GetValueOrDefault(prize.Id) + prize.Qty;
                            else receipt.LeaderXp += prize.Qty; // an achievement pays nothing else
                        if (error == null && q.Endpoint == FreeFinish.BuildEndpoint)
                        {
                            Settle(engine, _now, settled);
                            _island.Research.Refresh(_island);
                            _island.Work.Advance(_island, _now); // helpers of the finished step leave before the next one starts
                            _island.Builds.Advance(_island, _now);
                        }
                    }
                    else if (_capture && BattleCapture.Captures(q.Endpoint))
                    {
                        // The island as the engine sees it: settled to _now, before the battle.
                        byte[] before = IslandSnapshotCodec.Encode(_island);
                        receipt = engine.Resolve(q.Id, q.Endpoint, q.Target, q.Payload);
                        // Diagnostics only: a full disk must not fail the player's battle.
                        try
                        {
                            BattleCapture.Write(_directory, BattleCapture.Encode(_now, before, bytes.ToArray(),
                                BattleCapture.Hash(receipt), engine.LastBattleSeed));
                        }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                    else receipt = engine.Resolve(q.Id, q.Endpoint, q.Target, q.Payload);
                    if (receipt.Pending) throw new InvalidDataException();
                    if (receipt.Accepted)
                    {
                        FakeServer.Apply(_island, receipt);
                        Festivals.Mark(_island, receipt, _now);
                        _island.Work.Advance(_island, _now); // a meal, a harvest or a new level changes what helpers do
                        // The builder is free again, and steps queued for a building that is gone give their price back.
                        if (q.Endpoint == BuildingPresenter.CancelEndpoint) _island.Builds.Advance(_island, _now);
                        _island.AppliedDemoRequests.Add(q.Id);
                        _island.NotifyChanged();
                    }
                    // Even a rejected valid attempt consumes its sequence. A delayed
                    // retry cannot turn a rejection into a purchase after a new deposit.
                    _sequence = q.Sequence;
                    // The live island may still own the job or dragon in the
                    // original receipt. Later timer ticks must not rewrite it.
                    _last = IslandSnapshotCodec.DecodeReceipt(IslandSnapshotCodec.EncodeReceipt(receipt));
                    if (_last.Accepted && _last.Battle != null)
                    {
                        // New command only. Retries return the original receipt above.
                        // The copy preserves the actual combat snapshot, including gaps
                        // between slots, independently of future changes to the dragons.
                        var history = _island.Pve.History;
                        history.Insert(0, new BattleRecord
                        {
                            Sequence = _sequence, PlayedAt = _last.SettledAt,
                            Tactics = _last.Tactics, Outcome = _last.Battle
                        });
                        if (history.Count > BattleRecord.Limit) history.RemoveAt(BattleRecord.Limit);
                    }
                    _fingerprint = fingerprint;
                    write = true;
                }
            }
            if (write) Persist();
            DemoBattle.Describe(_island, P1Rules.Default); // for the reply only: rebuilt every time
            return new IslandReply
            {
                State = _island, Receipt = receipt, Now = _now, Sequence = _sequence,
                OmitBattleHistory = !opening && receipt?.Battle == null &&
                    !(q.Endpoint == "core.defend" && receipt?.Accepted == true) &&
                    (lastFlight == _island.World.LastReturn || _island.World.LastReturn?.Battle == null),
                SavedAt = _saved, LastVisitAt = _previousVisit,
                FinishedWhileAway = _finished, GrownWhileAway = _grown,
            };
        }

        /// <summary>Finishes timers. A main hall that reaches a new era changes rates, so buffers close at the old ones first.</summary>
        void Settle(FakeServer engine, long at, List<FakeCompletion> settled)
        {
            int era = ResearchState.Era(_island.Account.HqLevel);
            settled.AddRange(engine.AdvanceTo(at));
            if (_island.Specs.Items.Count != 0 && ResearchState.Era(_island.Account.HqLevel) != era)
                foreach (var b in _island.Buildings) ResearchState.Settle(b, at);
        }

        /// <summary>The next moment that starts new work by itself or changes a rate, or 0.</summary>
        long NextStart()
        {
            long next = 0;
            foreach (long at in new[] { _island.Research.NextEnd(), _island.Builds.NextEnd(_island), _island.Specs.NextEnd(_island), _island.Work.NextEnd(_island), _island.Feeding.NextEnd(_island), _island.Wild.NextEnd(), _island.Land.EndAt, _island.Evolution.NextEnd(), NextHome() })
                if (at != 0 && (next == 0 || at < next)) next = at;
            // Work settles at the second it ends: it counts for the tasks of that day, a new level gets its bonuses
            // back at once and the builder moves on. A paused job has no end.
            foreach (var j in _island.Jobs)
                if (j.Kind is JobKind.Build or JobKind.Upgrade or JobKind.Breed && (next == 0 || j.EndAt < next)) next = j.EndAt;
            return next;
        }

        /// <summary>When the next dragon comes home from a trip, the core or the nest while a building or the evolution line waits for one, or 0.</summary>
        long NextHome()
        {
            long next = 0;
            if (!_island.Work.Vacant && !_island.Evolution.Idle) return next;
            foreach (var d in _island.Dragons)
                if (d.Growth != null && d.Task is { Kind: "expedition" or "core" or "breed" } task && task.EndAt > DemoGrowth.SettledAt(d) &&
                    (next == 0 || task.EndAt < next)) next = task.EndAt;
            return next;
        }

        bool Allowed(IslandRequest q)
        {
            if (q.Endpoint == AccountPresenter.LinkEndpoint || q.Endpoint == SettingsPresenter.ReportEndpoint ||
                q.Endpoint == "session.takeover" || q.Endpoint == StoryCatalog.ClaimEndpoint && !_island.StoryEnabled) return false;
            if (!_island.Account.TutorialDone)
                return TutorialPresenter.CurrentDef(_island)?.Endpoint == q.Endpoint &&
                    (q.Endpoint != TutorialPresenter.CollectEndpoint || q.Target == TutorialPresenter.FarmId);
            return TutorialPresenter.Def(q.Endpoint) == null || q.Endpoint == TutorialPresenter.CollectEndpoint;
        }

        static FakeReceipt Reject(IslandRequest q, string error) =>
            new FakeReceipt { RequestId = q.Id, ErrorCode = error };

        void Persist()
        {
            using var buffer = new MemoryStream();
            using var w = IslandPipe.Writer(buffer);
            w.Write(Format);
            w.Write(_now);
            w.Write(_sequence);
            IslandPipe.PutBytes(w, _fingerprint);
            IslandPipe.PutBytes(w, _last == null ? null : IslandSnapshotCodec.EncodeReceipt(_last));
            IslandPipe.PutBytes(w, IslandSnapshotCodec.Encode(_island));
            w.Flush();
            _store.Commit(buffer.ToArray());
            _saved = _now;
        }

        void Restore(byte[] record)
        {
            using var data = new MemoryStream(record, false);
            using var r = IslandPipe.Reader(data);
            if (r.ReadInt32() != Format) throw new InvalidDataException();
            _saved = r.ReadInt64();
            _sequence = r.ReadInt64();
            _fingerprint = IslandPipe.Bytes(r, 32);
            byte[] receipt = IslandPipe.Bytes(r);
            _last = receipt == null ? null : IslandSnapshotCodec.DecodeReceipt(receipt);
            _island = IslandSnapshotCodec.Decode(IslandPipe.Bytes(r) ?? throw new InvalidDataException());
            if (_saved <= 0 || _sequence < 0 || _sequence == long.MaxValue ||
                (_sequence == 0 ? _last != null || _fingerprint != null :
                    _last == null || _fingerprint?.Length != 32 || _last.Pending) ||
                _island?.Account == null || string.IsNullOrEmpty(_island.Account.Uid) ||
                _island.Pve.History.Exists(b => b.Sequence > _sequence || b.PlayedAt > _saved) ||
                _island.Core.LastAt > _saved ||
                _island.Account.CreatedAt > _saved || data.Position != data.Length)
                throw new InvalidDataException();
        }

        public void Dispose() => _store.Dispose();
    }
}
