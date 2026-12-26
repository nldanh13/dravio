using System;
using System.Collections.Generic;
using WingsToLight.Domain.State;

namespace WingsToLight.Domain.Fixtures
{
    /// <summary>
    /// Dữ liệu giả cho khung UI (H08 §10 "kho giả"). Tên loài và nguyên tố lấy từ catalog dragons.json
    /// để nhìn quen mắt; mọi con số khác là giả, không phải số cân bằng.
    /// </summary>
    public static class FakeIsland
    {
        /// <summary>First boot only. The local server supplies the permanent profile ID and clock.</summary>
        public static IslandState CreateCampaign(long now, string uid)
        {
            if (string.IsNullOrWhiteSpace(uid)) throw new ArgumentException(nameof(uid));
            var island = CreateNew(now);
            island.Account.Uid = uid;
            return island;
        }

        /// <summary>
        /// Đảo mới cho hướng dẫn S08: đã qua hồ sơ khu vực (region_ok), chưa có tên thủ lĩnh, chưa có rồng.
        /// Nhà chính cấp 1, tổ rồng, bụi cây có trứng; số dư theo D02-Tutorial-Detail §2.
        /// </summary>
        public static IslandState CreateNew(long now)
        {
            var s = new IslandState { ActiveCap = P1Rules.Default.ActiveCapAt(1), NextEventAt = now + 3600 };
            s.Account = new AccountState
            {
                Uid = "7F3A9C21-58D4-4B6E-A0C2-91E7D45B1F08",
                CreatedAt = now,
                LeaderLevel = 1,
                LeaderNextXp = AchievementCatalog.LeaderNextXp[0],
                HqLevel = 1,
                BuildersOwned = 2,
            };
            s.Account.TutorialFlags.Add("region_ok");
            s.Quests.Roll(now);
            // D02-Tutorial-Detail §2: vàng 1.500, thức ăn 500, gỗ 1.000, đá 600, tinh thể 0, kim cương 50; trần rồng 4.
            s.Balances["gold"] = 1500;
            s.Balances["food"] = 500;
            s.Balances["wood"] = 1000;
            s.Balances["stone"] = 600;
            s.Balances["crystal"] = 0;
            s.Balances["diamond"] = 50;
            var cat = BuildingCatalog.P1;
            s.Buildings.Add(Building(cat, "B_HQ", BuildingCatalog.Hq, 1, 30, 30, now, 0));
            s.Buildings.Add(Building(cat, "B_NEST", "BLD_003", 1, 31, 39, now, 0));
            s.TutorialBush = (24, 36);
            return s;
        }

        // Dedicated Editor scenario. Keep the ordinary demo, tutorial and
        // authenticated island independent of the breeding playtest.
        public static IslandState CreateBreeding(long now)
        {
            var s = Create(now);
            s.Jobs.Clear();
            s.Eggs.Clear();
            s.Mail.Clear();
            s.Dragon("DRG_A1").Task = null;
            foreach (string id in new[] { "DRG_A2", "DRG_A4", "DRG_A6" })
            {
                var dragon = s.Dragon(id);
                dragon.Age = AgeStage.Adult;
                dragon.BornAt = now - 5 * 86400;
                dragon.Satiety = dragon.Health = dragon.Energy = 100;
            }
            s.Dragon("DRG_A2").KnownGenes["horn"] = "standard";
            s.Dragon("DRG_A4").KnownGenes["base_color"] = "palette_a";
            s.Dragon("DRG_A6").KnownGenes["base_color"] = "palette_b";
            s.Dragon("DRG_A4").KnownGenes["horn"] = "variant";
            s.Dragon("DRG_A6").KnownGenes["horn"] = "variant";
            return s;
        }

        // A reproducible hatch using the same catalog and genotype as a regular
        // Demo egg. Nothing about this family is sent to the local island.
        public const string GrowthChildId = "DRG_G1";
        public static IslandState CreateGrowth(long now)
        {
            var s = CreateBreeding(now);
            var a = s.Dragon("DRG_A4");
            var b = s.Dragon("DRG_A6");
            var birth = new DemoInheritance("B-23", a, b, P1Rules.Default.Breed);
            var species = SpeciesCatalog.P1.Get(birth.SpeciesId);
            var child = new DragonState
            {
                Id = GrowthChildId, SpeciesId = species.Id, SpeciesName = species.Name,
                ParentIds = new[] { a.Id, b.Id }, BornAt = now, Rarity = birth.Rarity,
                Health = 100, Energy = 100, Satiety = 100, Age = AgeStage.Baby, Level = 1, NextXp = 100,
            };
            birth.Reveal(child);
            DemoGrowth.Begin(child, now);
            s.Dragons.Add(child);
            s.CodexSpecies.Add(child.SpeciesId);
            s.Inventory["ITM_021"] = 1; // Training scroll from the fixture's first stage win.
            return s;
        }

        public static IslandState Create(long now)
        {
            var s = new IslandState
            {
                ActiveCap = 8,
                NextEventAt = now + 2 * 3600,
            };
            s.Account = new AccountState
            {
                LeaderName = "Thủ lĩnh",
                LeaderModel = "m",
                LeaderLevel = 7,
                LeaderExp = 1240,
                LeaderNextXp = 2277,
                Uid = "7F3A9C21-58D4-4B6E-A0C2-91E7D45B1F08",
                CreatedAt = now - 12 * 86400 - 3600,
                HqLevel = 4,
                TutorialDone = true,
                BuildersOwned = 2,
            };
            // Đảo mẫu đã qua hướng dẫn và Hành trình đầu tiên (cờ retroactive).
            foreach (var d in JourneyCatalog.Steps) s.Account.TutorialFlags.Add(WingsToLight.Domain.Presenters.JourneyPresenter.EventOf(d));
            // Danh hiệu: đã nhận "Nhà sưu tầm 1" và "Người bảo vệ đảo 1", đang đeo cái sau.
            s.Account.TitlesOwned.Add("ACH_001");
            s.Account.TitlesOwned.Add("ACH_041");
            s.Account.EquippedTitle = "ACH_041";
            s.Balances["gold"] = 9850;
            s.Balances["food"] = 12450;
            s.Balances["wood"] = 1_240_000;
            s.Balances["stone"] = 640;
            s.Balances["crystal"] = 0;
            s.Balances["diamond"] = 120;

            // Công trình P1: cấp và vị trí giả; sản lượng, sức chứa lấy từ catalog (BuildingCatalog.P1).
            var cat = BuildingCatalog.P1;
            // Vùng đã mở 32 × 32 ở giữa đảo 64 × 64 (ô 16–47); Nhà chính 5 × 5 ở tâm.
            s.Buildings.Add(Building(cat, "B_HQ", BuildingCatalog.Hq, 4, 30, 30, now, 0));
            s.Buildings.Add(Building(cat, "B_FARM", "BLD_004", 5, 21, 23, now, 12 * 3600));
            s.Buildings.Add(Building(cat, "B_LUMBER", "BLD_005", 4, 21, 38, now, 2 * 3600));
            s.Buildings.Add(Building(cat, "B_QUARRY", "BLD_006", 3, 38, 38, now, 5 * 3600));
            s.Buildings.Add(Building(cat, "B_GOLD", "BLD_007", 4, 38, 23, now, 6 * 3600));
            s.Buildings.Add(Building(cat, "B_STORE", BuildingCatalog.Warehouse, 3, 31, 22, now, 0));
            s.Buildings.Add(Building(cat, "B_NEST", "BLD_003", 2, 31, 39, now, 0));

            s.Jobs.Add(new JobState
            {
                Id = "JOB_1", Kind = JobKind.Upgrade, TargetId = "B_HQ", BuildingName = new Text2("Nhà chính", "Main Hall"),
                TargetLevel = 5, StartAt = now - 1800, EndAt = now + 4 * 3600 + 12 * 60,
            });
            s.Jobs.Add(new JobState
            {
                Id = "JOB_2", Kind = JobKind.Incubate, BuildingName = new Text2("Ổ ấp", "Nest"),
                StartAt = now - 1800, EndAt = now - 5, EggId = "EGG_0", SpeciesId = "DRG_021", Rarity = "Common",
            });

            s.Dragons.Add(Dragon("DRG_A1", "DRG_001", "Rồng Mộc", "Wood Dragon", "Common", 12, AgeStage.Adult, "wood",
                satiety: 82, energy: 64, health: 95, now, task: new DragonTask
                {
                    Kind = "build", BuildingId = "B_HQ", BuildingName = new Text2("Nhà chính", "Main Hall"), EndAt = now + 3 * 60 + 12,
                }, nickname: "Lá Non"));
            s.Dragons.Add(Dragon("DRG_A2", "DRG_006", "Rồng Lửa", "Fire Dragon", "Rare", 9, AgeStage.Juvenile, "fire",
                satiety: 18, energy: 70, health: 88, now));
            s.Dragons.Add(Dragon("DRG_A3", "DRG_016", "Rồng Dòng Sông", "River Dragon", "Uncommon", 5, AgeStage.Juvenile, "water",
                satiety: 60, energy: 0, health: 75, now));
            s.Dragons.Add(Dragon("DRG_A4", "DRG_008", "Rồng Sét", "Thunder Dragon", "Epic", 15, AgeStage.Adult, "lightning",
                satiety: 40, energy: 55, health: 32, now));
            s.Dragons.Add(Dragon("DRG_A5", "DRG_015", "Rồng Băng Sơn", "Glacier Dragon", "Common", 2, AgeStage.Baby, "ice",
                satiety: 100, energy: 100, health: 100, now));
            s.Dragons.Add(Dragon("DRG_A6", "DRG_010", "Rồng Hoàng Hôn", "Dusk Dragon", "Legendary", 20, AgeStage.Adult, "dark",
                satiety: 7, energy: 30, health: 90, now, secondary: new[] { "fire" }));
            // Khu bảo tồn (ROSTER_V1): một rồng nghỉ, sinh học đóng băng; Rồng Sét là đại diện.
            s.Preserved.Add(Dragon("DRG_P1", "DRG_005", "Rồng Cổ Thụ", "Ancient Oak Dragon", "Common", 7, AgeStage.Juvenile, "wood",
                satiety: 70, energy: 80, health: 100, now));
            s.Account.RepresentativeDragonId = "DRG_A4";
            // Kỹ năng: bẩm sinh ở ô 1; vài rồng có thêm kỹ năng học từ cuộn.
            var innate = new Dictionary<string, string>
            {
                { "DRG_A1", "SKL_004" }, { "DRG_A2", "SKL_010" }, { "DRG_A3", "SKL_014" }, { "DRG_A4", "SKL_010" }, { "DRG_A5", "SKL_002" }, { "DRG_A6", "SKL_057" },
            };
            foreach (var d in s.Dragons) d.Skills.Add(new DragonSkill { Id = innate[d.Id], Level = 1, Slot = 1, Innate = true });
            var a1 = s.Dragon("DRG_A1");
            a1.Skills[0].Level = 2;
            a1.Skills.Add(new DragonSkill { Id = "SKL_006", Level = 1, Slot = 2 });
            a1.Skills.Add(new DragonSkill { Id = "SKL_007", Level = 1 });
            var a6 = s.Dragon("DRG_A6");
            a6.Skills.Add(new DragonSkill { Id = "SKL_001", Level = 4, Slot = 2 });
            a6.Skills.Add(new DragonSkill { Id = "SKL_023", Level = 1, Slot = 3 });
            a6.Skills.Add(new DragonSkill { Id = "SKL_036", Level = 1 });
            // Trang bị: A6 mặc Nanh Gỗ I +3; A4 mặc Nanh Mây I +6 (đã trượt 0) và Giáp Đá I +5; túi có 4 món.
            // Bộ 2 của A4 giữ một món đã mất (G_X) để thử ô trống không lỗi.
            void Gear(string id, string def, int enh, string on)
            {
                s.Gear.Add(new GearState { Id = id, DefId = def, Enhance = enh, DragonId = on });
                var od = on != null ? s.Dragon(on) : null;
                if (od != null) od.GearPresets[0][GearCatalog.SlotIndex(GearCatalog.P1.Get(def).Slot)] = id;
            }
            Gear("G_1", "GEA_001", 3, "DRG_A6");
            Gear("G_2", "GEA_007", 6, "DRG_A4");
            Gear("G_3", "GEA_002", 5, "DRG_A4");
            Gear("G_4", "GEA_004", 0, null);
            Gear("G_5", "GEA_010", 1, null);
            Gear("G_6", "GEA_005", 0, null);
            Gear("G_7", "GEA_003", 0, null);
            var a4 = s.Dragon("DRG_A4");
            a4.GearPresets[1][0] = "G_5";
            a4.GearPresets[1][1] = "G_X";
            // Gen đã biết, chỉ số nguyên tố và phả hệ (A5 con của một rồng đã thả và một rồng hoang dã).
            var g1 = s.Dragon("DRG_A1");
            foreach (var (gid, v) in new[] { ("base_color", "palette_a"), ("horn", "variant"), ("build", "7"), ("growth", "6"), ("activity", "active") })
                g1.KnownGenes[gid] = v;
            foreach (var (gid, v) in new[] { ("atk", "8"), ("speed", "7"), ("tail", "standard") }) s.Dragon("DRG_A4").KnownGenes[gid] = v;
            foreach (var d in s.Dragons)
            {
                d.ElementStats.Add(new ElementStat { Element = d.ElementPrimary, Affinity = 70 + d.Level, Mastery = Math.Min(10, d.Level / 4) });
                foreach (var e in d.ElementSecondary) d.ElementStats.Add(new ElementStat { Element = e, Affinity = 35, Mastery = 1 });
            }
            s.Dragon("DRG_A5").ParentIds = new[] { "DRG_L1", "DRG_L2" };
            void Node(string id, string species, string element, string name, bool released, params string[] parents) =>
                s.Lineage[id] = new LineageNode { Id = id, SpeciesId = species, Element = element, Name = name, Released = released, ParentIds = parents.Length > 0 ? parents : null };
            Node("DRG_L1", "DRG_011", "earth", "Đá Xám", true, "DRG_L3", "DRG_L4");
            Node("DRG_L2", "DRG_014", "earth", null, false);
            Node("DRG_L3", "DRG_011", "earth", null, true, "DRG_L5", "DRG_L6");
            Node("DRG_L4", "DRG_012", "earth", "Quặng Già", true);
            Node("DRG_L5", "DRG_011", "earth", null, true);
            Node("DRG_L6", "DRG_013", "fire", null, true);

            // Kho trứng: 3 trứng (PvE, nhiệm vụ, lai chưa rõ loài); ô ấp duy nhất đang có trứng đã nở chờ nhận.
            s.Eggs.Add(new EggState { Id = "EGG_1", SpeciesId = "DRG_005", Rarity = "Common", Source = "pve", ReceivedAt = now - 86400 });
            s.Eggs.Add(new EggState { Id = "EGG_2", SpeciesId = "DRG_022", Rarity = "Uncommon", Source = "quest", ReceivedAt = now - 3600 });
            s.Eggs.Add(new EggState { Id = "EGG_3", SpeciesId = null, Rarity = "Rare", Source = "breed", ReceivedAt = now - 7200 });
            foreach (var d in s.Dragons) s.CodexSpecies.Add(d.SpeciesId);
            // Codex: đã từng sở hữu Rồng Gai Lá (đã thả); đã thấy loài của trứng trong kho.
            s.CodexSpecies.Add("DRG_002");
            foreach (var e in s.Eggs) if (e.SpeciesId != null) s.CodexSeen.Add(e.SpeciesId);
            // Đã gặp các loài trong phả hệ mẫu, không cộng vào số loài đã sở hữu.
            foreach (var n in s.Lineage.Values) s.CodexSeen.Add(n.SpeciesId);
            // Nhiệm vụ: 2 chính + 2 ngày + 1 tuần nhận được, có việc đang làm và một dòng đã nhận gần đây.
            var q = s.Quests;
            q.Roll(now);
            q.Claimed["QST_001"] = now - 3 * 86400;
            q.Claimed["QST_002"] = now - 3 * 86400;
            q.Claimed["QST_011"] = now - 2 * 3600;
            q.Claimed["QST_021"] = now - 2 * 86400;
            q.Claimed["QST_022"] = now - 2 * 86400;
            q.Claimed["QST_061"] = now - 2 * 86400;
            foreach (var (ev, v) in new[] { ("collect_gold", 180L), ("collect_food", 450L), ("collect_wood", 70L), ("collect_stone", 20L),
                         ("feed_food", 60L), ("build_steps", 3L) })
                q.Lifetime[ev] = v;
            foreach (var (ev, v) in new[] { ("collect_any", 3L), ("feed_food", 40L), ("build_steps_or_pve_win", 1L), ("collect_food", 120L),
                         ("visit_dragon_profile", 1L) })
                q.Daily[ev] = v;
            q.Claimed["DLY_03@" + q.DayId] = now - 3600;
            // Hành trình: đã nhận 3 nhiệm vụ đầu chương 1; STQ_004 (2 màn thắng lần đầu) nhận được.
            foreach (var id in new[] { "STQ_001", "STQ_002", "STQ_003" }) q.Claimed[id] = now - 86400;
            foreach (var (ev, v) in new[] { ("daily_complete", 2L), ("collect_any", 9L), ("feed_food", 300L), ("build_steps_or_pve_win", 5L) })
                q.Weekly[ev] = v;
            q.Claimed["WKL_01@" + q.WeekId] = now - 86400;

            foreach (var (item, n) in new[] { ("ITM_001", 3L), ("ITM_002", 5L), ("ITM_003", 2L), ("ITM_006", 4L), ("ITM_010", 12L), ("ITM_011", 3L), ("ITM_012", 1L),
                         ("ITM_087", 2L), ("ITM_088", 1500L), ("ITM_071", 1L), ("ITM_072", 2L), ("ITM_030", 1L) })
                s.Inventory[item] = n;
            // Đã xem: sách kỹ năng, tăng tốc 5 phút, quặng; còn lại có chấm "Mới".
            foreach (var item in new[] { "ITM_001", "ITM_003", "ITM_010", "ITM_088" }) s.SeenItems.Add(item);
            // Hộp thư: thưởng chưa đọc, thưởng sắp hết hạn, thư chờ chỗ trống, thông báo, một thư đã nhận.
            QuestReward Res(string id, long n) => new QuestReward { Type = QuestReward.Kind.Resource, Id = id, Qty = n };
            s.Mail.Add(new MailState
            {
                Id = "MAIL_1", Kind = "reward", CreatedAt = now - 5 * 3600, ExpiresAt = now + 6 * 86400 + 3600,
                Title = new Text2("Việc ngày chưa nhận", "Unclaimed daily tasks"),
                Body = new Text2("Phần thưởng việc ngày hôm qua bạn đã xong nhưng chưa nhận. Chúng tôi giữ lại ở đây.",
                    "Rewards from yesterday's finished daily tasks you hadn't claimed. We kept them here."),
                Rewards = new[] { Res("gold", 60) },
            });
            s.Mail.Add(new MailState
            {
                Id = "MAIL_2", Kind = "reward", CreatedAt = now - 2 * 86400, ExpiresAt = now + 2 * 86400, ReadAt = now - 86400,
                Title = new Text2("Quà bù bảo trì", "Maintenance compensation"),
                Body = new Text2("Cảm ơn bạn đã chờ trong lúc bảo trì máy chủ.", "Thanks for waiting during server maintenance."),
                Rewards = new[] { Res("diamond", 50), new QuestReward { Type = QuestReward.Kind.Item, Id = "ITM_003", Qty = 2 } },
            });
            s.Mail.Add(new MailState
            {
                Id = "MAIL_3", Kind = "reward", CreatedAt = now - 3 * 86400, WaitingReason = "egg_storage_full",
                Title = new Text2("Trứng chờ chỗ trống", "Egg waiting for space"),
                Body = new Text2("Kho trứng đã đầy nên trứng thưởng được giữ ở đây, không mất và không hết hạn.",
                    "Your egg storage was full, so this reward egg is kept here. It won't be lost or expire."),
                Rewards = new[] { new QuestReward { Type = QuestReward.Kind.Egg, Id = "DRG_024", Qty = 1 } },
            });
            s.Mail.Add(new MailState
            {
                Id = "MAIL_4", Kind = "notice", CreatedAt = now - 8 * 3600,
                Title = new Text2("Lịch bảo trì", "Maintenance schedule"),
                Body = new Text2("Máy chủ bảo trì 30 phút vào 07:00 thứ Ba. Việc đang chạy vẫn tiếp tục.",
                    "Servers will be down for 30 minutes at 07:00 on Tuesday. Running jobs continue."),
            });
            s.Mail.Add(new MailState
            {
                Id = "MAIL_5", Kind = "reward", CreatedAt = now - 4 * 86400, ExpiresAt = now + 26 * 86400,
                ReadAt = now - 3 * 86400, ClaimedAt = now - 3 * 86400,
                Title = new Text2("Chào mừng tới đảo", "Welcome to your island"),
                Body = new Text2("Một ít vàng để bắt đầu.", "A little gold to get started."),
                Rewards = new[] { Res("gold", 200) },
            });
            // PvE: đã thắng 3 màn đầu, đã dùng 1/3 lượt thưởng lặp hôm nay, đội lần trước 2 rồng.
            foreach (var st in new[] { "PVE_001", "PVE_002", "PVE_003" }) s.Pve.FirstWins.Add(st);
            s.Pve.RepeatDay = QuestProgress.Day(now);
            s.Pve.RepeatUsed = 1;
            s.Pve.LastStage = "PVE_003";
            s.Pve.LastLineup[0] = "DRG_A2";
            s.Pve.LastLineup[1] = "DRG_A3";
            return s;
        }

        static BuildingState Building(BuildingCatalog cat, string id, string type, int level, int x, int y, long now,
            long producedSeconds)
        {
            var def = cat.Get(type).Level(level);
            return new BuildingState
            {
                Id = id, TypeId = type, Level = level, X = x, Y = y,
                RatePerHourMilli = (long)System.Math.Round(def.RatePerHour * 1000),
                BufferCap = def.Capacity,
                LastSettledAt = now - producedSeconds,
            };
        }

        static DragonState Dragon(string id, string species, string vi, string en, string rarity, int level, AgeStage age,
            string element, int satiety, int energy, int health, long now, DragonTask task = null, string nickname = null,
            string[] secondary = null)
        {
            return new DragonState
            {
                Id = id,
                SpeciesId = species,
                SpeciesName = new Text2(vi, en),
                Nickname = nickname,
                Rarity = rarity,
                Level = level,
                Exp = level * 97,
                NextXp = level * 260,
                Age = age,
                ElementPrimary = element,
                ElementSecondary = secondary ?? new string[0],
                Satiety = satiety,
                Energy = energy,
                Health = health,
                Task = task,
                BornAt = now - level * 3600,
                Stats = new CombatStats
                {
                    Hp = 450 + level * 38, Atk = 40 + level * 4, Def = 30 + level * 3, Spd = 11 + level / 4,
                    Crit = 5 + level * 0.25, Res = 8,
                },
            };
        }
    }
}
