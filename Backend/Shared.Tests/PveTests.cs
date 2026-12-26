using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class PveTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;


        static FakeReceipt Fight(FakeServer server, IslandState s, string req, string stage, params string[] team)
        {
            var r = server.Resolve(req, PvePresenter.ResolveEndpoint, stage, PvePresenter.Payload(stage, team, "nearest", R));
            FakeServer.Apply(s, r);
            return r;
        }

        [Test]
        public void Catalog_has_20_p1_stages()
        {
            Assert.AreEqual(20, R.Pve.Stages.Count);
            Assert.AreEqual("PVE_003", R.Pve.Get("PVE_004").Previous);
            Assert.AreEqual(1.2f, R.Pve.Factor("fire", "wood"));
            Assert.AreEqual(1f, R.Pve.Factor("fire", "earth"), "cặp không có trong bảng là 1");
        }

        [TestCase("fire", "wood", 12_000, 120)]
        [TestCase("fire", "water", 8_000, 80)]
        [TestCase("fire", "earth", 10_000, 100)]
        [TestCase("dark", "light", 12_000, 120)]
        [TestCase("light", "light", 10_000, 100)]
        public void Element_factors_are_exact_and_keep_the_existing_realm_percent_scale(
            string attacker, string defender, int bp, int percent)
        {
            Assert.AreEqual(bp, R.Pve.FactorBasisPoints(attacker, defender));
            Assert.AreEqual(percent, R.Pve.FactorPercent(attacker, defender));
        }

        [Test]
        public void Result_reports_actual_hp_deltas_and_keeps_the_battle_portrait_when_roster_changes()
        {
            var s = FakeIsland.Create(Now);
            var o = new BattleOutcome { StageId = "PVE_004", Seconds = 8, Win = false };
            o.Team.AddRange(new[] { "DRG_A2", "DRG_A4", "DRG_A6" });
            o.Portraits = DemoReplay.Capture(s, o, new[] { "DRG_A2", null, null, "DRG_A4", "DRG_A6" });
            string oldName = o.Portraits.Get("DRG_A4").Name.Get(Lang.Vi);
            s.Dragons.RemoveAll(d => d.Id == "DRG_A4");

            o.Log.AddRange(new[] {
                new BattleEvent { Tick = 1, Actor = "DRG_A2", Target = "enemy", Amount = int.MaxValue },
                new BattleEvent { Tick = 2, Actor = "DRG_A2", Target = "enemy", Amount = 40, Crit = true },
                new BattleEvent { Tick = 3, Actor = "enemy", Target = "DRG_A2", Amount = 31 },
                new BattleEvent { Tick = 4, Actor = "DRG_A4", Target = "DRG_A2", Amount = 7, Heal = true },
                new BattleEvent { Tick = 5, Actor = "DRG_A2", Target = "DRG_A2", Amount = 3, Heal = true },
                new BattleEvent { Tick = 6, Actor = "DRG_A4", Target = "DRG_A2", Amount = 400, Cast = true },
                new BattleEvent { Tick = 7, Actor = "enemy", Target = "enemy", Amount = 200, Heal = true },
                new BattleEvent { Tick = 8, Actor = "enemy", Target = "DRG_A4", Amount = 0 },
            });

            var result = PvePresenter.Result(s, o, Now, Lang.Vi, R);
            Assert.False(result.ContributionLogUnavailable);
            Assert.AreEqual(3, result.Contributions.Count);
            Assert.AreEqual((int.MaxValue + 40L, 31L, 3L), Values(result.Contributions[0]));
            Assert.AreEqual((0L, 0L, 7L), Values(result.Contributions[1]));
            Assert.AreEqual((0L, 0L, 0L), Values(result.Contributions[2]));
            Assert.AreEqual("Ô 4 · " + oldName, result.Contributions[1].Label);
            Assert.IsEmpty(result.Rewards, "The report is not a reward");
            Assert.AreEqual(8, o.Log.Count, "The report must not consume or replay events");
        }

        [Test]
        public void Result_does_not_guess_values_for_a_summary_or_an_invalid_log()
        {
            var s = FakeIsland.Create(Now);
            var o = new BattleOutcome { StageId = "PVE_004", Seconds = 20 };
            o.Team.Add("DRG_A2");
            var summary = PvePresenter.Result(s, o, Now, Lang.En, R);
            Assert.True(summary.ContributionLogUnavailable);
            Assert.IsEmpty(summary.Contributions);

            o.Log.Add(new BattleEvent { Tick = 1, Actor = "DRG_A2", Target = "enemy", Amount = 3 });
            var older = PvePresenter.Result(s, o, Now, Lang.En, R);
            Assert.False(older.ContributionLogUnavailable);
            Assert.AreEqual("Slot 1", older.Contributions.Single().Label);
            Assert.AreEqual((3L, 0L, 0L), Values(older.Contributions.Single()));

            o.Log.Add(new BattleEvent { Tick = 2, Actor = "unknown", Target = "DRG_A2", Amount = 5 });
            var invalid = PvePresenter.Result(s, o, Now, Lang.En, R);
            Assert.True(invalid.ContributionLogUnavailable);
            Assert.IsEmpty(invalid.Contributions, "Do not show partial totals from an invalid log");
        }

        static (long, long, long) Values(PveContributionVM row) =>
            (row.DamageDealt, row.DamageTaken, row.HealingDone);

        [Test]
        public void Map_marks_won_next_and_locked_stages()
        {
            var s = FakeIsland.Create(Now);
            var vm = PvePresenter.Map(s, null, Now, Lang.Vi, R);
            Assert.AreEqual(20, vm.Nodes.Count);
            Assert.AreEqual(PveNodeState.Won, vm.Nodes[0].State);
            Assert.AreEqual(PveNodeState.Next, vm.Nodes[3].State);
            Assert.IsTrue(vm.Nodes[3].Selected, "mặc định chọn màn kế tiếp");
            Assert.AreEqual(PveNodeState.Locked, vm.Nodes[4].State);
            Assert.IsNull(vm.Nodes[4].LockText, "khóa vì màn trước: không ghi NC");
            Assert.IsTrue(vm.Nodes.Any(n => n.LockText == "NC 5"));
            Assert.IsTrue(vm.Nodes[3].Boss);
            Assert.AreEqual("4. Tổ Vua Bọ", vm.Card.TitleText);
            Assert.AreEqual("Thưởng lặp: 2/3", vm.Card.RepeatLeftText);
            Assert.IsTrue(vm.Card.FirstWin.Any(w => w.NameText == "Trứng Rồng Gai Lá" || w.Id == "DRG_005"));
            Assert.IsTrue(vm.Card.Prepare.Enabled);
            Assert.AreEqual("pve_prep?stage=PVE_004", vm.Card.Prepare.Target);
            Assert.IsNull(vm.Card.Quick, "màn chưa đánh lần nào: không có đánh nhanh");

            var locked = PvePresenter.Map(s, "PVE_005", Now, Lang.Vi, R).Card;
            Assert.AreEqual("Thắng màn 4 trước", locked.LockText);
            Assert.IsFalse(locked.Prepare.Enabled);
            Assert.AreEqual("Thắng màn 4 trước", locked.Prepare.DisabledReasonText);
        }

        [Test]
        public void Quick_fight_uses_last_team_or_sends_to_prep()
        {
            var s = FakeIsland.Create(Now);
            var card = PvePresenter.Map(s, "PVE_003", Now, Lang.Vi, R).Card;
            Assert.IsTrue(card.FirstWinClaimed);
            Assert.AreEqual(PvePresenter.ResolveEndpoint, card.Quick.Endpoint);
            Assert.AreEqual("Đánh nhanh với đội cũ", card.Quick.LabelText);
            StringAssert.Contains("lineup=DRG_A2,DRG_A3,,,", card.Quick.Payload);
            StringAssert.EndsWith("config_version=GCD-1.0", card.Quick.Payload);

            s.Dragon("DRG_A3").Health = 10;
            card = PvePresenter.Map(s, "PVE_003", Now, Lang.Vi, R).Card;
            Assert.AreEqual("Đội cũ thiếu 1 rồng", card.Quick.LabelText);
            Assert.IsNull(card.Quick.Endpoint);
            Assert.AreEqual("pve_prep?stage=PVE_003", card.Quick.Target);
        }

        [Test]
        public void Prep_gives_one_reason_per_unusable_dragon()
        {
            var s = FakeIsland.Create(Now);
            var empty = PvePresenter.Prep(s, "PVE_006", new string[5], "nearest", Now, Lang.Vi, R);
            Assert.IsFalse(empty.Fight.Enabled);
            Assert.AreEqual("Chọn ít nhất 1 rồng", empty.Fight.DisabledReasonText);
            Assert.AreEqual("DRG_A6", empty.Roster[0].DragonId, "sắp theo cấp giảm dần");
            string Reason(string id) => empty.Roster.Single(d => d.DragonId == id).ReasonText;
            Assert.AreEqual("Đang làm việc", Reason("DRG_A1"));
            Assert.AreEqual("Sức khỏe dưới 40", Reason("DRG_A4"));
            Assert.AreEqual("Chưa đủ tuổi (cần Thiếu niên)", Reason("DRG_A5"));
            Assert.IsNull(Reason("DRG_A2"));
            Assert.IsNotNull(empty.AutoFill);

            var one = PvePresenter.Prep(s, "PVE_006", new[] { "DRG_A6", null, null, null, null }, "strongest", Now, Lang.Vi, R);
            Assert.IsTrue(one.Fight.Enabled);
            Assert.AreEqual("Ít hơn số rồng gợi ý (2)", one.FewerText);
            Assert.AreEqual("Đã trong đội", one.Roster.Single(d => d.DragonId == "DRG_A6").ReasonText);
            Assert.AreEqual("Mục tiêu: Mạnh nhất", one.TacticsText);
            Assert.AreEqual("stage_id=PVE_006&lineup=DRG_A6,,,,&tactics=strongest&config_version=GCD-1.0", one.Fight.Payload);

            var fire = PvePresenter.Prep(s, "PVE_006", new[] { "DRG_A2", null, null, null, null }, "nearest", Now, Lang.Vi, R);
            Assert.IsNotNull(fire.Slots[0].MatchText);
            var last = PvePresenter.Prep(s, "PVE_004", s.Pve.LastLineup, "nearest", Now, Lang.Vi, R);
            Assert.IsNull(last.AutoFill, "đội đã là đội lần trước");
        }

        [Test]
        public void Reaction_catalog_maps_applier_from_element_status()
        {
            Assert.AreEqual(6, R.Pve.Reactions.Count);
            var freeze = R.Pve.Reactions.Single(r => r.Id == "REA_002");
            Assert.AreEqual("water", freeze.Applier, "STS_005 Ướt do Thủy gây");
            Assert.AreEqual("ice", freeze.Trigger);
            Assert.AreEqual("fire", R.Pve.Reactions.Single(r => r.Id == "REA_003").Applier);
            Assert.AreEqual("earth", R.Pve.Reactions.Single(r => r.Id == "REA_004").Applier);
            Assert.AreEqual("dark", R.Pve.Reactions.Single(r => r.Id == "REA_005").Applier);
            Assert.AreEqual("light", R.Pve.Reactions.Single(r => r.Id == "REA_006").Applier);
            Assert.IsFalse(R.Pve.ReactionsSupported, "máy chủ giả chưa áp phản ứng");
        }

        [Test]
        public void Prep_hints_reactions_only_for_valid_team_pairs()
        {
            var s = FakeIsland.Create(Now);
            s.Dragon("DRG_A4").Health = 90; // Lôi
            var none = PvePresenter.Prep(s, "PVE_006", new[] { "DRG_A3", "DRG_A2", null, null, null }, "nearest", Now, Lang.Vi, R);
            Assert.AreEqual(0, none.Reactions.Count, "Thủy + Hỏa không có phản ứng");
            Assert.IsNull(none.ReactionsHeader);

            var shock = PvePresenter.Prep(s, "PVE_006", new[] { "DRG_A4", null, "DRG_A3", null, null }, "nearest", Now, Lang.Vi, R);
            Assert.AreEqual(1, shock.Reactions.Count);
            var h = shock.Reactions[0];
            Assert.AreEqual("REA_001", h.ReactionId);
            Assert.AreEqual(2, h.FromSlot, "ô Thủy gây Ướt");
            Assert.AreEqual(0, h.ToSlot, "ô Lôi kích hoạt");
            Assert.AreEqual("Điện giật (Thủy → Lôi)", h.TitleText);
            Assert.AreEqual("Sát thương nguyên tố ×1,3", h.EffectText);
            Assert.AreEqual("Thủy gây Ướt, rồi Lôi đánh trúng", h.ConditionText);
            Assert.AreEqual("Có thể", h.TagText);
            Assert.AreEqual("Phản ứng có thể kích hoạt", shock.ReactionsHeader);
            Assert.AreEqual("Bản thử nghiệm chưa hỗ trợ phản ứng này.", shock.ReactionsUnsupportedText);
            Assert.IsNull(shock.MoreReactionsText);

            // Băng non (chưa đủ tuổi) nằm trong ô nhưng không hợp lệ: không tính Đóng băng.
            var baby = PvePresenter.Prep(s, "PVE_006", new[] { "DRG_A3", "DRG_A5", null, null, null }, "nearest", Now, Lang.Vi, R);
            Assert.AreEqual(0, baby.Reactions.Count);

            var en = PvePresenter.Prep(s, "PVE_006", new[] { "DRG_A4", "DRG_A3", null, null, null }, "nearest", Now, Lang.En, R);
            Assert.AreEqual("Elemental damage ×1.3", en.Reactions[0].EffectText);
        }

        [Test]
        public void Prep_caps_reaction_hints_at_two()
        {
            var s = FakeIsland.Create(Now);
            s.Dragon("DRG_A4").Health = 90; // Lôi
            var ice = s.Dragon("DRG_A5");
            ice.Age = AgeStage.Adult; // Băng
            s.Dragon("DRG_A1").Task = null; // Mộc, rảnh
            s.Dragon("DRG_A1").ElementPrimary = "light";
            // Thủy + Lôi (REA_001), Thủy + Băng (REA_002), Ám + Quang (REA_005), Quang + Ám (REA_006).
            var vm = PvePresenter.Prep(s, "PVE_006", new[] { "DRG_A3", "DRG_A4", "DRG_A5", "DRG_A6", "DRG_A1" }, "nearest", Now, Lang.Vi, R);
            Assert.AreEqual(2, vm.Reactions.Count);
            Assert.AreEqual("REA_001", vm.Reactions[0].ReactionId);
            Assert.AreEqual("REA_002", vm.Reactions[1].ReactionId);
            Assert.AreEqual("Đóng băng kẻ địch 1 giây", vm.Reactions[1].EffectText);
            Assert.AreEqual("+2 phản ứng khác", vm.MoreReactionsText);
        }

        [Test]
        public void Reaction_effect_text_names_consumed_status()
        {
            var light = R.Pve.Reactions.Single(r => r.Id == "REA_005");
            Assert.AreEqual("Sát thương nguyên tố ×1,2 · gỡ Suy yếu", PvePresenter.ReactionEffect(light, Lang.Vi));
            Assert.AreEqual("Lan Bỏng sang 1 kẻ địch khác", PvePresenter.ReactionEffect(R.Pve.Reactions.Single(r => r.Id == "REA_003"), Lang.Vi));
            Assert.AreEqual("Nặng nề kéo dài thêm 2 giây", PvePresenter.ReactionEffect(R.Pve.Reactions.Single(r => r.Id == "REA_004"), Lang.Vi));
        }

        [Test]
        public void First_win_grants_rewards_once_and_opens_next_stage()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            int eggs = s.StoredEggs;
            long exp = s.Dragon("DRG_A2").Exp;
            var r = Fight(server, s, "b1", "PVE_004", "DRG_A2", "DRG_A3");
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.IsTrue(r.Battle.Win);
            Assert.IsTrue(r.Battle.FirstWin);
            Assert.IsTrue(s.Pve.FirstWins.Contains("PVE_004"));
            Assert.AreEqual(eggs + 1, s.StoredEggs);
            Assert.AreEqual(exp + R.Pve.Get("PVE_004").FirstXp, s.Dragon("DRG_A2").Exp);
            Assert.AreEqual(1, s.Quests.Lifetime["pve_first_wins"]);
            Assert.AreEqual("PVE_004", s.Pve.LastStage);
            Assert.AreEqual(1, s.Pve.RepeatUsed, "thắng lần đầu không tính lượt lặp");

            var vm = PvePresenter.Result(s, r.Battle, Now, Lang.Vi, R);
            Assert.AreEqual("Thắng", vm.TitleText);
            Assert.IsNotNull(vm.EggText);
            Assert.AreEqual(2, vm.Xp.Count);
            Assert.AreEqual("result.next", vm.Primary.UxId);
            Assert.AreEqual("pve_prep?stage=PVE_005", vm.Primary.Target);
            Assert.AreEqual(PveNodeState.Next, PvePresenter.Map(s, null, Now, Lang.Vi, R).Nodes[4].State);
        }

        [Test]
        public void Repeat_rewards_stop_at_daily_cap()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            Assert.IsNotNull(Fight(server, s, "r1", "PVE_003", "DRG_A6").Battle.Rewards);
            Assert.IsNotNull(Fight(server, s, "r2", "PVE_003", "DRG_A6").Battle.Rewards);
            Assert.AreEqual(0, s.Pve.RepeatLeft(Now));
            var r = Fight(server, s, "r3", "PVE_003", "DRG_A6");
            Assert.IsTrue(r.Battle.Win);
            Assert.IsNull(r.Battle.Rewards);
            var vm = PvePresenter.Result(s, r.Battle, Now, Lang.Vi, R);
            Assert.AreEqual("Hết thưởng lặp hôm nay", vm.LeftText);
            Assert.AreEqual("result.home", vm.Primary.UxId);
            Assert.AreEqual(3, s.Pve.RepeatLeft(Now + 86400), "ngày mới có lại 3 lượt");
        }

        [Test]
        public void Loss_costs_nothing_and_gives_a_tip()
        {
            var s = FakeIsland.Create(Now);
            s.Pve.FirstWins.Add("PVE_004");
            s.Pve.FirstWins.Add("PVE_005"); // Two opponents outmatch the single juvenile.
            var server = new FakeServer(s, R, () => Now);
            long gold = s.Balance("gold");
            var r = Fight(server, s, "l1", "PVE_006", "DRG_A3");
            Assert.IsTrue(r.Accepted);
            Assert.IsFalse(r.Battle.Win);
            Assert.AreEqual(gold, s.Balance("gold"));
            Assert.IsNotNull(s.Dragon("DRG_A3"));
            var vm = PvePresenter.Result(s, r.Battle, Now, Lang.Vi, R);
            Assert.AreEqual("Không có thưởng khi thua", vm.NoRewardText);
            Assert.IsNotNull(vm.TipText);
            Assert.AreEqual("result.retry", vm.Primary.UxId);
            Assert.AreEqual(2, vm.Secondary.Count);
        }

        [Test]
        public void Server_rejects_invalid_fights()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            Assert.AreEqual("STAGE_LOCKED", Fight(server, s, "e1", "PVE_005", "DRG_A2").ErrorCode);
            Assert.AreEqual("DRAGON_INELIGIBLE", Fight(server, s, "e2", "PVE_004", "DRG_A4").ErrorCode);
            Assert.AreEqual("LINEUP_INVALID", Fight(server, s, "e3", "PVE_004").ErrorCode);
            Assert.AreEqual("LINEUP_INVALID", Fight(server, s, "e4", "PVE_004", "DRG_A2", "DRG_A2").ErrorCode);
            var old = server.Resolve("e5", PvePresenter.ResolveEndpoint, "PVE_004",
                "stage_id=PVE_004&lineup=DRG_A2,,,,&tactics=nearest&config_version=GCD-0.9");
            Assert.AreEqual("VERSION_MISMATCH", old.ErrorCode);
            var tac = server.Resolve("e6", PvePresenter.ResolveEndpoint, "PVE_004",
                "stage_id=PVE_004&lineup=DRG_A2,,,,&tactics=random&config_version=GCD-1.0");
            Assert.AreEqual("TACTICS_INVALID", tac.ErrorCode);
            Assert.IsFalse(s.Pve.FirstWins.Contains("PVE_004"));
        }
    }
}
