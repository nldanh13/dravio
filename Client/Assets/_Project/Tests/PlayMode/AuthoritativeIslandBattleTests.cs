#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        // A short synthetic DRV1 stream encoded with Backend/vs2/lib/battle-replay.mjs.
        // Slot 0 is the very same server-dragon selected on the island.
        const string FightId = "11111111-2222-4333-8444-555555555551";
        const string FightReplay =
            "RFJWMQlFTkdJTkVfVjEBMSQxMTExMTExMS0yMjIyLTQzMzMtODQ0NC01NTU1NTU1NTU1NTEHUF" +
            "ZFXzAwMdcBAQIAAA1zZXJ2ZXItZHJhZ29u0A/QD/DUHQEAB0VOTV8wMDGoRtAPoOAUBwEBAPAu" +
            "0A8CCQAAAQMEAAFaAAACwgEAAAEDBgAB+gECAAcAAQgBAQ==";

        // As in LocalEditorTransport, the projected battle changes only when
        // the matching read completes. Other Canvas tests do not serve PvE.
        sealed partial class CanvasTransport : ILocalBattleCommandTransport
        {
            LocalBattleFrame _battle = new LocalBattleFrame { Phase = "Idle", CanStart = true };
            TaskCompletionSource<LocalTransportFrame> _battleReply;
            public readonly List<BattleSelection> Fights = new List<BattleSelection>();
            public int ReplayReads, BattleRetries;
            public bool BattleServed { get; set; }
            public LocalBattleFrame LastBattle => BattleServed ? _battle.Copy() : null;
            public BattlePhase Phase => Enum.Parse<BattlePhase>(_battle.Phase);
            public string BattleId => _battle.BattleId;
            public string Outcome => _battle.Outcome;
            public string ErrorCode => _battle.ErrorCode;
            public bool BattlePending => _battle.Pending;
            public bool CanStartBattle => BattleServed && _battle.CanStart && !BattlePending;
            public long RetryRemainingMs => 0;
            public void Suspend() { }

            Task<LocalTransportFrame> AwaitBattle()
            {
                if (_battleReply != null) throw new InvalidOperationException("Overlapping battle operations");
                _battleReply = new TaskCompletionSource<LocalTransportFrame>();
                return _battleReply.Task;
            }

            public Task<LocalTransportFrame> SubmitBattle(BattleSelection selection)
            {
                Fights.Add(selection);
                return AwaitBattle();
            }
            public Task<LocalTransportFrame> RetryBattle()
            {
                BattleRetries++;
                return AwaitBattle();
            }
            public Task<LocalTransportFrame> LoadReplay()
            {
                ReplayReads++;
                return AwaitBattle();
            }

            public void ReplyBattle(LocalTransportFrame frame, LocalBattleFrame battle)
            {
                Assert.IsNotNull(_battleReply, "No battle operation is waiting for this response");
                _battle = battle.Copy();
                Current = frame.Snapshot;
                frame.HasBattle = true;
                frame.Battle = battle.Copy();
                var reply = _battleReply;
                _battleReply = null;
                reply.SetResult(frame);
            }
        }

        IEnumerator OpenBattle()
        {
            _transport.BattleServed = true;
            _transport.Current.ActiveDragons.Single().Age = "juvenile";
            yield return StartReady();
            yield return Tap("island.main.pve");
            Assert.IsFalse(_view.SceneInputEnabled, "Battle preparation must fence the island camera");
            Assert.IsNull(Find("island.main.todo"));
            Assert.IsFalse(Node("auth.pve.fight").GetComponent<UiButton>().Interactable);
            yield return Tap("auth.pve.dragon:" + Dragon);
            Assert.IsEmpty(_transport.Fights, "Picking a team is not a command");
        }

        LocalTransportFrame WinBattle(string battleId = FightId, SliceSnapshot.EggRow egg = null, long settledFood = 1100)
        {
            var next = NewRead();
            if (egg != null) next.Eggs = next.Eggs.Append(egg).ToArray();
            next.Wallet.Single(w => w.Id == "food").Amount = settledFood;
            var frame = Ready(next);
            frame.SupportsHatch = _transport.SupportsHatch;
            frame.ActionReceipt = Receipt("battle.resolve", next);
            frame.Rewards = Reward(next, "battle.resolve", "food", 100);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            _transport.ReplyBattle(frame, new LocalBattleFrame {
                Phase = "Committed", StageId = "PVE_001", BattleId = battleId, CanStart = true,
                Outcome = "win", Ticks = 215, ReplayBytes = Convert.FromBase64String(FightReplay).Length
            });
            return frame;
        }

        IEnumerator RespondWithReplay()
        {
            for (int i = 0; i < 120 && _transport.ReplayReads == 0; i++) yield return null;
            Assert.AreEqual(1, _transport.ReplayReads, "Only one replay read is needed");
            var battle = _transport.LastBattle;
            battle.ReplayBase64 = FightReplay;
            var read = Ready(_transport.Current);
            read.SupportsHatch = _transport.SupportsHatch;
            _transport.ReplyBattle(read, battle);
            yield return Idle();
        }

        [UnityTest]
        public IEnumerator Canvas_editor_long_text_reaches_hud_jobs_and_battle_result()
        {
            bool previous = EditorPseudoLocale.Enabled;
            try
            {
                EditorPseudoLocale.Enabled = false;
                string normalHud = Loc.Get("ui.auth_island.jobs");
                string normalJobs = Loc.Format("ui.jobs.harvest", ("n", "1"));
                string normalResult = Loc.Get("ui.result.win");
                EditorPseudoLocale.Enabled = true;

                _transport.BattleServed = true;
                _transport.Current.ActiveDragons.Single().Age = "juvenile";
                yield return StartReady();
                var hud = Node("island.main.todo").GetComponent<UiButton>().Caption.text;
                Assert.AreEqual(Loc.Get("ui.auth_island.jobs"), hud);
                Assert.Greater(hud.Length, normalHud.Length);
                yield return Tap("island.main.todo");
                var jobs = Node("auth.jobs.ready").GetComponent<Text>().text;
                Assert.AreEqual(Loc.Format("ui.jobs.harvest", ("n", "1")), jobs);
                Assert.Greater(jobs.Length, normalJobs.Length);
                yield return Tap("auth.panel.close");
                Assert.IsEmpty(_transport.Commands);

                yield return Tap("island.main.pve");
                yield return Tap("auth.pve.dragon:" + Dragon);
                yield return Tap("auth.pve.fight");
                WinBattle();
                yield return Idle();
                var result = Node("auth.pve.result").GetComponent<Text>().text;
                Assert.AreEqual(Loc.Get("ui.result.win"), result);
                Assert.Greater(result.Length, normalResult.Length);
                Assert.AreEqual(1, _transport.Fights.Count);
                Assert.IsEmpty(_transport.Commands);
            }
            finally { EditorPseudoLocale.Enabled = previous; }
        }

        [UnityTest]
        public IEnumerator Canvas_pve_dispatches_once_replays_the_commit_and_returns_to_the_verified_wallet()
        {
            yield return OpenBattle();
            DisplaySettings.ReducedMotion = false;
            yield return Tap("auth.pve.fight", twice: true);
            var selection = _transport.Fights.Single();
            Assert.AreEqual("PVE_001", selection.StageId);
            var member = selection.Team.Single();
            Assert.AreEqual(Dragon, member.DragonId);
            Assert.AreEqual(0, member.Position);
            Assert.AreEqual("nearest", member.TargetPriority);
            Assert.IsEmpty(member.SkillOrder);
            Assert.AreEqual(1000, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.IsNull(Find("auth.pve.result"));

            // This total differs from the old balance plus the payout. The
            // reveal must use the accepted snapshot, not animate or add the receipt.
            const long settledFood = 1137;
            var receipt = WinBattle(settledFood: settledFood);
            yield return RespondWithReplay();
            Assert.IsNull(Find("local.system.reward.dismiss"), "The reward popup must not cover the fight");
            Assert.IsNull(Find("auth.pve.result"));
            var arena = _host.GetComponentsInChildren<RawImage>(false).Single(image => image.name == "BattleArena");
            var target = arena.texture as RenderTexture;
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.IsTrue(target != null && target.IsCreated(), "The battle needs a rendered arena");
            yield return Tap("auth.pve.pause");
            var speed = Node("auth.pve.speed").GetComponent<UiButton>().Label.text;
            yield return Tap("auth.pve.speed");
            Assert.AreNotEqual(speed, Node("auth.pve.speed").GetComponent<UiButton>().Label.text);
            yield return Tap("auth.pve.skip");
            Assert.IsNotNull(Find("auth.pve.result"));
            Assert.IsNotNull(Find("auth.pve.grants"));
            yield return Tap("auth.pve.watch");
            Assert.IsNotNull(Find("auth.pve.pause"));
            _view.HandleBack();
            yield return Settle();
            Assert.IsNotNull(Find("auth.pve.result"));
            yield return Tap("auth.pve.next");
            Assert.IsTrue(Node("auth.pve.fight").GetComponent<UiButton>().Interactable,
                "Advancing should keep the eligible lineup and wait for an explicit launch");
            Assert.AreEqual(1, _transport.Fights.Count);
            yield return Tap("auth.pve.exit");
            Assert.IsTrue(_view.SceneInputEnabled);
            Assert.AreEqual(settledFood, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.IsTrue(target == null || !target.IsCreated(), "Returning to the island should release the arena target");
            AssertWalletDisplay("food", settledFood);
            Assert.IsTrue(_ctx.GameState.Apply(receipt));
            yield return Settle();
            Assert.IsNull(Find("local.system.reward.dismiss"), "Re-reading a commit must not reissue the grant");
            AssertWalletDisplay("food", settledFood);
            Assert.AreEqual(1, _transport.Fights.Count);
            Assert.AreEqual(1, _transport.ReplayReads);
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_pve_reduced_motion_waits_for_watch_and_refuses_another_battles_replay()
        {
            yield return OpenBattle();
            yield return Tap("auth.pve.fight");
            WinBattle("11111111-2222-4333-8444-555555555552");
            yield return Idle();
            Assert.AreEqual(0, _transport.ReplayReads);
            Assert.IsNotNull(Find("auth.pve.result"));
            yield return Tap("auth.pve.watch", twice: true);
            yield return RespondWithReplay();
            Assert.IsNull(Find("auth.pve.pause"), "A replay with the wrong battle ID cannot be played");
            Assert.IsNull(Find("auth.pve.watch"));
            Assert.IsNotNull(Find("auth.pve.result"));
            yield return Tap("auth.pve.exit");
            Assert.IsTrue(_ctx.GameState.CanWrite, "Replay mismatch must not block the verified island");
            AssertWalletDisplay("food", 1100);
            Assert.AreEqual(1, _transport.Fights.Count);
        }

        [UnityTest]
        public IEnumerator Canvas_pve_pending_retry_never_resubmits_and_rejection_returns_to_preparation()
        {
            yield return OpenBattle();
            yield return Tap("auth.pve.priority:lowest_hp");
            yield return Tap("auth.pve.slot:3");
            yield return Tap("auth.pve.stage:PVE_002");
            yield return Tap("auth.pve.fight");
            var chosen = _transport.Fights.Single();
            Assert.AreEqual("PVE_002", chosen.StageId);
            Assert.AreEqual(3, chosen.Team.Single().Position);
            Assert.AreEqual("lowest_hp", chosen.Team.Single().TargetPriority);
            var waiting = Ready(_transport.Current);
            waiting.CanStart = false;
            waiting.Pending = true;
            _transport.ReplyBattle(waiting, new LocalBattleFrame {
                Phase = "Recovering", StageId = "PVE_002", Pending = true
            });
            yield return Idle();
            Assert.AreEqual(0, _transport.BattleRetries);
            yield return Tap("auth.pve.retry", twice: true);
            Assert.AreEqual(1, _transport.BattleRetries);
            var rejected = Ready(NewRead());
            rejected.ActionReceipt = Receipt("battle.resolve", rejected.Snapshot);
            rejected.ActionReceipt.Committed = false;
            rejected.ActionReceipt.ErrorCode = "STAGE_LOCKED";
            _transport.ReplyBattle(rejected, new LocalBattleFrame {
                Phase = "Rejected", StageId = "PVE_002", ErrorCode = "STAGE_LOCKED", CanStart = true
            });
            yield return Idle();
            Assert.IsNotNull(Find("auth.pve.result"));
            Assert.IsNull(Find("auth.pve.watch"));
            Assert.IsNull(Find("auth.pve.grants"));
            yield return Tap("auth.pve.prepare");
            Assert.IsNotNull(Find("auth.pve.dragon:" + Dragon));
            Assert.AreEqual(1, _transport.Fights.Count);
            Assert.AreEqual(0, _transport.ReplayReads);
            Assert.AreEqual(1000, Amount(_ctx.GameState.Snapshot, "food"));
        }

        [UnityTest]
        public IEnumerator Canvas_pve_skipping_a_slow_replay_unlocks_the_next_stage_after_the_read()
        {
            yield return OpenBattle();
            DisplaySettings.ReducedMotion = false;
            yield return Tap("auth.pve.fight");
            WinBattle();
            for (int i = 0; i < 120 && _transport.ReplayReads == 0; i++) yield return null;
            yield return Settle();
            yield return Tap("auth.pve.skip");
            yield return Tap("auth.pve.next");
            Assert.IsFalse(Node("auth.pve.fight").GetComponent<UiButton>().Interactable);
            yield return RespondWithReplay();
            Assert.IsTrue(Node("auth.pve.fight").GetComponent<UiButton>().Interactable);
            Assert.IsNull(Find("auth.pve.pause"), "A late replay cannot interrupt the next lineup");
            Assert.AreEqual(1, _transport.Fights.Count);
            Assert.IsNull(Find("local.system.reward.dismiss"));
            yield return Tap("auth.pve.exit");
        }

        [UnityTest]
        public IEnumerator Canvas_pve_retired_lineup_cannot_dispatch_after_a_fresh_read()
        {
            yield return OpenBattle();
            var fight = Node("auth.pve.fight").GetComponent<UiButton>();
            Assert.IsTrue(fight.Interactable);
            var changed = NewRead();
            changed.ActiveDragons.Single().HealthMilli = 39000;
            _transport.Current = changed;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(changed)));
            // Dispatch the actual old callback before the next frame can retire it.
            fight.SimulateClick();
            yield return Settle();
            Assert.IsEmpty(_transport.Fights);
            Assert.IsFalse(Node("auth.pve.fight").GetComponent<UiButton>().Interactable);
            Assert.IsFalse(Node("auth.pve.dragon:" + Dragon).GetComponent<UiButton>().Interactable);
            yield return Tap("auth.pve.exit");
            Assert.IsTrue(_view.SceneInputEnabled);
        }
    }
}
#endif
