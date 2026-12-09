using System;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    /// <summary>Dựng view-model nhóm rồng theo H04 §1–3.</summary>
    public static class DragonPresenter
    {
        /// <summary>Huy hiệu ưu tiên, chỉ một (H04 §1): sức khỏe thấp &gt; đói &gt; kiệt sức &gt; xong việc &gt; tiến hóa.</summary>
        public static DragonBadge Badge(DragonState d, long now, P1Rules rules)
        {
            if (d.Health < rules.HealthLowBelow) return DragonBadge.Sick;
            if (d.Satiety < rules.HungerNormalMin) return DragonBadge.Hungry;
            if (d.Energy == 0) return DragonBadge.Tired;
            if (d.Task != null && d.Task.EndAt <= now) return DragonBadge.Done;
            if (d.Evolving) return DragonBadge.Evolving;
            return DragonBadge.None;
        }

        public static string BadgeKey(DragonBadge b)
        {
            switch (b)
            {
                case DragonBadge.Sick: return "ui.badge.sick";
                case DragonBadge.Hungry: return "ui.badge.hungry";
                case DragonBadge.Tired: return "ui.badge.tired";
                case DragonBadge.Done: return "ui.badge.done";
                case DragonBadge.Evolving: return "ui.badge.evolving";
                default: return null;
            }
        }

        public static string AgeKey(AgeStage a) =>
            a == AgeStage.Baby ? "age.baby" : a == AgeStage.Juvenile ? "age.juvenile" : "age.adult";

        /// <summary>Thức ăn để no 100: (100 − satiety) × food_per_hunger_point (H04 §2 dpanel.feed).</summary>
        public static long FoodToFull(DragonState d, P1Rules rules) =>
            Math.Max(0, 100 - d.Satiety) * (long)rules.FoodPerPoint(d.Age);

        public static string DisplayName(DragonState d, Lang lang) =>
            string.IsNullOrEmpty(d.Nickname) ? d.SpeciesName.Get(lang) : d.Nickname;

        public static string TaskText(DragonState d, long now, Lang lang)
        {
            if (d.Task == null) return Loc.Get("ui.task.resting", lang);
            string key = d.Task.Kind == "build" ? "ui.task.build" : d.Task.Kind == "breed" ? "ui.task.breed" : "ui.task.production";
            return Loc.Format(key, lang,
                ("building", d.Task.BuildingName.Get(lang)),
                ("t", Fmt.Countdown(d.Task.EndAt - now, lang)));
        }

        public static DragonCardVM Card(DragonState d, long now, Lang lang, P1Rules rules)
        {
            var badge = Badge(d, now, rules);
            var elements = new List<string> { d.ElementPrimary };
            elements.AddRange(d.ElementSecondary);
            return new DragonCardVM
            {
                DragonId = d.Id,
                NameText = DisplayName(d, lang),
                SpeciesText = d.SpeciesName.Get(lang),
                LevelText = Loc.Format("ui.hud.level", lang, ("n", d.Level.ToString())),
                ElementIds = elements.ToArray(),
                Rarity = d.Rarity,
                RarityText = Loc.Get("rarity." + d.Rarity, lang),
                AgeText = Loc.Get(AgeKey(d.Age), lang),
                Badge = badge,
                BadgeText = BadgeKey(badge) == null ? null : Loc.Get(BadgeKey(badge), lang),
                TaskText = TaskText(d, now, lang),
            };
        }

        public static DragonListVM List(IslandState s, long now, Lang lang, P1Rules rules)
        {
            var vm = new DragonListVM
            {
                CountText = Loc.Format("ui.dlist.title", lang,
                    ("n", s.Dragons.Count.ToString()), ("cap", s.ActiveCap.ToString())),
                EmptyText = Loc.Get("ui.dlist.empty", lang),
            };
            if (s.ActiveCap > 0 && s.Dragons.Count >= s.ActiveCap)
                vm.CountText += " · " + Loc.Get("ui.dlist.full", lang);
            foreach (var d in s.Dragons) vm.Cards.Add(Card(d, now, lang, rules));

            long need = 0;
            int hungry = 0;
            foreach (var d in s.Dragons)
            {
                if (d.Satiety >= rules.HungerNormalMin) continue;
                hungry++;
                need += FoodToFull(d, rules);
            }
            if (hungry > 0)
            {
                vm.FeedAll = WriteAction(s, lang, "dlist.feed_all", "UI_island_feed_all",
                    Loc.Format("ui.dlist.feed_all", lang, ("food", Fmt.Number(need, NumberStyle.Full, lang))),
                    pendingKey: "feed_all",
                    blockedReasonKey: s.Balance("food") < 1 ? "ui.reason.no_food" : null);
            }
            return vm;
        }

        public static DragonProfileVM Profile(IslandState s, DragonState d, long now, Lang lang, P1Rules rules)
        {
            var card = Card(d, now, lang, rules);
            var vm = new DragonProfileVM
            {
                Card = card,
                IdentityText = string.Join(" · ", new[]
                {
                    Loc.Get("element." + d.ElementPrimary, lang), card.SpeciesText, card.RarityText, card.AgeText,
                }),
                LevelText = card.LevelText,
                TaskText = card.TaskText,
            };
            if (d.NextXp.HasValue && d.NextXp.Value > 0)
            {
                vm.Xp01 = Math.Min(1f, (float)d.Exp / d.NextXp.Value);
                vm.XpText = Fmt.Number(d.Exp, NumberStyle.Full, lang) + " / " + Fmt.Number(d.NextXp.Value, NumberStyle.Full, lang);
            }
            else
            {
                vm.Xp01 = 1f;
                vm.XpText = Loc.Get("ui.dprof.level_max", lang);
            }

            vm.Bio.Add(Bio("satiety", "ui.bio.satiety", d.Satiety, new[] { rules.HungerStarvingMax + 1, rules.HungerNormalMin }, d.Satiety < rules.HungerNormalMin, lang));
            vm.Bio.Add(Bio("energy", "ui.bio.energy", d.Energy, new[] { rules.EnergyStopBelow }, d.Energy < rules.EnergyStopBelow, lang));
            vm.Bio.Add(Bio("health", "ui.bio.health", d.Health, new[] { rules.HealthLowBelow }, d.Health < rules.HealthLowBelow, lang));
            vm.BioStatusText = BioStatus(d, lang, rules);

            if (d.Stats != null)
            {
                vm.Combat = new List<StatVM>
                {
                    Stat("ui.stat.hp", Fmt.Number(d.Stats.Hp, NumberStyle.Full, lang), lang),
                    Stat("ui.stat.atk", Fmt.Number(d.Stats.Atk, NumberStyle.Full, lang), lang),
                    Stat("ui.stat.def", Fmt.Number(d.Stats.Def, NumberStyle.Full, lang), lang),
                    Stat("ui.stat.spd", Fmt.Number(d.Stats.Spd, NumberStyle.Full, lang), lang),
                    Stat("ui.stat.crit", Fmt.Percent(d.Stats.Crit, lang), lang),
                    Stat("ui.stat.res", Fmt.Percent(d.Stats.Res, lang), lang),
                };
            }

            long food = FoodToFull(d, rules);
            string blocked = null;
            if (d.Satiety >= 100) blocked = "ui.reason.full";
            else if (s.Balance("food") < food) blocked = "ui.reason.no_food";
            vm.Feed = WriteAction(s, lang, "dprof.ov.feed", "UI_dragon_profile_feed",
                Loc.Get("ui.btn.feed", lang) + (food > 0 ? " · " + Fmt.Number(food, NumberStyle.Full, lang) : ""),
                pendingKey: "feed:" + d.Id, blockedReasonKey: blocked);
            vm.Feed.TargetId = d.Id;
            return vm;
        }

        // ── Đảo ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Rồng trên cảnh: rồng có việc đứng cạnh công trình của việc; rồng nghỉ ở các ô trống quanh Nhà chính
        /// (vị trí giả ổn định theo id, chưa có pathing). Huy hiệu một biểu tượng theo ưu tiên H04 §1.
        /// </summary>
        public static List<SceneDragonVM> Scene(IslandState s, long now, Lang lang, P1Rules rules)
        {
            var list = new List<SceneDragonVM>();
            var cat = rules.Buildings;
            int restIndex = 0;
            foreach (var d in s.Dragons)
            {
                var badge = Badge(d, now, rules);
                var vm = new SceneDragonVM
                {
                    DragonId = d.Id,
                    ElementId = d.ElementPrimary,
                    Size = d.Age == AgeStage.Baby ? AgeSize.Small : d.Age == AgeStage.Juvenile ? AgeSize.Medium : AgeSize.Large,
                    Badge = badge,
                    BadgeText = BadgeKey(badge) != null ? Loc.Get(BadgeKey(badge), lang) : null,
                    Working = d.Task != null && d.Task.EndAt > now,
                };
                BuildingState at = null;
                if (d.Task != null && d.Task.BuildingId != null) at = s.Building(d.Task.BuildingId);
                if (at != null)
                {
                    int f = cat.Get(at.TypeId)?.Footprint ?? 3;
                    vm.X = at.X + f + 0.6f;
                    vm.Z = at.Y + 0.6f;
                }
                else
                {
                    // Vòng nghỉ quanh Nhà chính, bỏ qua điểm rơi vào chân công trình khác.
                    var hq = s.Buildings.Find(b => b.TypeId == BuildingCatalog.Hq);
                    int hqF = hq != null ? cat.Get(hq.TypeId)?.Footprint ?? 5 : 5;
                    float cx = hq != null ? hq.X + hqF / 2f : 32f, cz = hq != null ? hq.Y + hqF / 2f : 32f;
                    for (int tries = 0; tries < 24; tries++, restIndex++)
                    {
                        double a = restIndex * 2.4 + 0.6;
                        float r = hqF / 2f + 2.2f + (restIndex % 2) * 1.4f;
                        vm.X = cx + (float)Math.Cos(a) * r;
                        vm.Z = cz + (float)Math.Sin(a) * r;
                        if (!OnBuilding(s, cat, vm.X, vm.Z)) break;
                    }
                    restIndex++;
                }
                list.Add(vm);
            }
            return list;
        }

        static bool OnBuilding(IslandState s, BuildingCatalog cat, float x, float z)
        {
            foreach (var b in s.Buildings)
            {
                int f = cat.Get(b.TypeId)?.Footprint ?? 3;
                if (x > b.X - 0.6f && x < b.X + f + 0.6f && z > b.Y - 0.6f && z < b.Y + f + 0.6f) return true;
            }
            return false;
        }

        /// <summary>Panel rồng K2: tên + cấp, 3 chỉ số sinh học, việc, Giao việc · Hồ sơ · Cho ăn (H04 §2).</summary>
        public static DragonPanelVM Panel(IslandState s, string dragonId, long now, Lang lang, P1Rules rules)
        {
            var d = s.Dragon(dragonId);
            if (d == null) return null;
            var profile = Profile(s, d, now, lang, rules);
            var vm = new DragonPanelVM
            {
                DragonId = d.Id,
                Card = profile.Card,
                TitleText = profile.Card.NameText + " · " + profile.Card.LevelText,
                BioStatusText = profile.BioStatusText,
                TaskText = profile.TaskText,
                Feed = profile.Feed,
                Profile = new ActionVM { UxId = "dpanel.profile", LabelText = Loc.Get("ui.dpanel.profile", lang), Target = "dragon_profile?id=" + d.Id },
            };
            vm.Feed.UxId = "dpanel.feed";
            vm.Bio.AddRange(profile.Bio);

            // Giao việc: khóa khi đói (hunger_bands new_job = false) hoặc đang bận (H04 §2 dpanel.assign).
            // Hợp đồng P1 chưa có lệnh giao việc (screen_actions không có UI_dragon_assign) nên chưa gửi được.
            string reason = d.Satiety < rules.HungerNormalMin ? Loc.Get("ui.reason.hungry", lang)
                : d.Task != null && d.Task.EndAt > now ? Loc.Get("ui.reason.busy", lang)
                : Loc.Get("ui.reason.no_assign_action", lang);
            vm.Assign = new ActionVM
            {
                UxId = "dpanel.assign", LabelText = Loc.Get("ui.dpanel.assign", lang), Enabled = false, DisabledReasonText = reason,
            };
            return vm;
        }

        static string BioStatus(DragonState d, Lang lang, P1Rules rules)
        {
            if (d.Health < rules.HealthLowBelow) return Loc.Get("ui.bio.sick", lang);
            if (d.Satiety <= rules.HungerStarvingMax) return Loc.Get("ui.bio.starving", lang);
            if (d.Satiety < rules.HungerNormalMin)
                return Loc.Format("ui.bio.hungry", lang, ("p", Fmt.Percent(rules.HungryEfficiency * 100, lang)));
            if (d.Energy < rules.EnergyStopBelow) return Loc.Get("ui.bio.tired", lang);
            return Loc.Get("ui.bio.normal", lang);
        }

        static BioRowVM Bio(string key, string labelKey, int value, int[] thresholds, bool warn, Lang lang) =>
            new BioRowVM
            {
                Key = key,
                LabelText = Loc.Get(labelKey, lang),
                Value = value,
                ValueText = value + " / 100",
                Thresholds = thresholds,
                Warning = warn,
            };

        static StatVM Stat(string key, string value, Lang lang) => new StatVM { LabelText = Loc.Get(key, lang), ValueText = value };

        /// <summary>
        /// Nút ghi chung: mất mạng → khóa "Chờ mạng"; đang chờ biên nhận → trạng thái chờ; khóa luôn có lý do.
        /// </summary>
        internal static ActionVM WriteAction(IslandState s, Lang lang, string uxId, string endpoint, string label,
            string pendingKey, string blockedReasonKey)
        {
            var a = new ActionVM { UxId = uxId, Endpoint = endpoint, LabelText = label, PendingKey = pendingKey };
            if (!s.Online)
            {
                a.Enabled = false;
                a.DisabledReasonText = Loc.Get("ui.reason.offline", lang);
                a.LabelText = a.DisabledReasonText;
            }
            else if (blockedReasonKey != null)
            {
                a.Enabled = false;
                a.DisabledReasonText = Loc.Get(blockedReasonKey, lang);
            }
            a.Pending = pendingKey != null && s.Pending.Contains(pendingKey);
            return a;
        }
    }
}
