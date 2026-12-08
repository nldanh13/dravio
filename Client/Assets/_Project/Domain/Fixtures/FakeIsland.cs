using Dravio.Domain.State;

namespace Dravio.Domain.Fixtures
{
    /// <summary>
    /// Dữ liệu giả cho khung UI (H08 §10 "kho giả"). Tên loài và nguyên tố lấy từ catalog dragons.json
    /// để nhìn quen mắt; mọi con số khác là giả, không phải số cân bằng.
    /// </summary>
    public static class FakeIsland
    {
        public static IslandState Create(long now)
        {
            var s = new IslandState
            {
                ActiveCap = 8,
                BuildingsFull = 2,
                StoredEggs = 1,
                FreeNests = 1,
                UnclaimedMail = 3,
                QuestClaimable = 2,
                CodexClaimable = 1,
                BagHasNew = true,
                NextEventAt = now + 2 * 3600,
            };
            s.Account = new AccountState
            {
                LeaderName = "Thủ lĩnh",
                LeaderLevel = 7,
                LeaderExp = 1240,
                LeaderNextXp = 3100,
                HqLevel = 4,
                TutorialDone = true,
                BuildersOwned = 2,
            };
            s.Balances["gold"] = 9850;
            s.Balances["food"] = 12450;
            s.Balances["wood"] = 1_240_000;
            s.Balances["stone"] = 640;
            s.Balances["crystal"] = 0;
            s.Balances["diamond"] = 120;

            s.Jobs.Add(new JobState
            {
                Id = "JOB_1", Kind = JobKind.Upgrade, BuildingName = new Text2("Nhà chính", "Headquarters"),
                TargetLevel = 5, StartAt = now - 1800, EndAt = now + 4 * 3600 + 12 * 60,
            });
            s.Jobs.Add(new JobState
            {
                Id = "JOB_2", Kind = JobKind.Incubate, BuildingName = new Text2("Ổ ấp", "Nest"),
                StartAt = now - 600, EndAt = now - 5,
            });

            s.Dragons.Add(Dragon("DRG_A1", "DRG_001", "Rồng Mộc", "Wood Dragon", "Common", 12, AgeStage.Adult, "wood",
                satiety: 82, energy: 64, health: 95, now, task: new DragonTask
                {
                    Kind = "build", BuildingName = new Text2("Nhà chính", "Headquarters"), EndAt = now + 3 * 60 + 12,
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
            return s;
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
