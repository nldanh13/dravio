using System;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    /// <summary>Dựng view-model HUD đảo, việc cần làm và sổ tài nguyên theo H03 §1, §3, §4.</summary>
    public static class IslandPresenter
    {
        /// <summary>Read-only pose selection for campaign dragons. A countdown alone never releases a task.</summary>
        public static DragonIdleStyle CampaignPose(DragonState dragon, P1Rules rules)
        {
            if (dragon == null || dragon.Evolving || dragon.Task != null || dragon.Health < rules.HealthLowBelow ||
                dragon.Energy < rules.EnergyStopBelow || dragon.Satiety <= rules.HungerStarvingMax)
                return DragonIdleStyle.Rest;
            return dragon.Satiety < rules.HungerNormalMin ? DragonIdleStyle.Hungry : DragonIdleStyle.Playful;
        }

        public static IslandHudVM Hud(IslandState s, long now, Lang lang, P1Rules rules)
        {
            var a = s.Account;
            var todo = Todo(s, now, lang, rules);
            int questClaimable = QuestPresenter.ClaimableCount(s, rules.Quests);
            var vm = new IslandHudVM
            {
                LeaderName = a.LeaderName,
                LeaderTemplate = a.LeaderModel,
                AvatarTarget = "leader_profile",
                ResourceTarget = "resource_ledger",
                LevelText = Loc.Format("ui.hud.level", lang, ("n", a.LeaderLevel.ToString())),
                HasXp = true,
                LevelMax = !a.LeaderNextXp.HasValue,
                Online = s.Online,
            };
            vm.Xp01 = vm.LevelMax ? 1f : Math.Min(1f, (float)a.LeaderExp / Math.Max(1, a.LeaderNextXp.Value));

            foreach (var id in rules.ResourceOrder)
            {
                // Tinh thể ẩn tới Nhà chính 10; kim cương luôn hiện (H03 §1).
                if (id == "crystal" && a.HqLevel < rules.CrystalVisibleFromHq) continue;
                if (!a.TutorialDone && id != "gold" && id != "food") continue;
                long amount = s.Balance(id);
                vm.Resources.Add(new ResourceChipVM
                {
                    UxId = "island.hud.res." + id,
                    ResourceId = id,
                    AmountExact = amount,
                    AmountText = Fmt.Number(amount, NumberStyle.Hud, lang),
                    NameText = Loc.Get("res." + id, lang),
                });
            }

            vm.Side.Add(new HudButtonVM
            {
                UxId = "island.side.quest", LabelText = Loc.Get("ui.hud.side.quest", lang), Icon = "quest",
                // Gộp Việc cần làm vào nút Nhiệm vụ (Duy Anh chốt 22/12): huy hiệu cộng cả hai; không có nhiệm vụ
                // nhận được mà còn việc cần làm thì mở thẳng tab Việc cần làm.
                Visible = a.TutorialDone, BadgeCount = questClaimable + todo.Rows.Count,
                Target = questClaimable == 0 && todo.Rows.Count > 0 ? "quest?tab=todo" : "quest",
            });
            vm.Side.Add(new HudButtonVM
            {
                UxId = "island.side.mail", LabelText = Loc.Get("ui.hud.side.mail", lang), Icon = "mail",
                Visible = a.HqLevel >= rules.MailBagVisibleFromHq, BadgeCount = MailPresenter.UnclaimedCount(s, now), Target = "mail",
            });
            vm.Side.Add(new HudButtonVM
            {
                UxId = "island.side.bag", LabelText = Loc.Get("ui.hud.side.bag", lang), Icon = "bag",
                Visible = a.HqLevel >= rules.MailBagVisibleFromHq, Dot = BagPresenter.HasNew(s, rules.Items), Target = "bag",
            });
            vm.Side.Add(new HudButtonVM
            {
                UxId = "island.side.codex", LabelText = Loc.Get("ui.hud.side.codex", lang), Icon = "codex",
                Visible = a.HqLevel >= rules.CodexVisibleFromHq, BadgeCount = s.CodexClaimable, Target = "codex",
            });
            vm.Side.Add(new HudButtonVM
            {
                UxId = "island.side.settings", LabelText = Loc.Get("ui.hud.side.settings", lang), Icon = "settings",
                Dot = s.RecommendedUpdate, Target = "settings",
            });

            BuildBuilders(vm, s, now, lang, rules);

            vm.Main.Add(new HudButtonVM
            {
                UxId = "island.main.build", LabelText = Loc.Get("ui.hud.main.build", lang), Icon = "build", Target = "build_catalog",
            });
            vm.Main.Add(new HudButtonVM
            {
                UxId = "island.main.pve", LabelText = Loc.Get("ui.hud.main.pve", lang), Icon = "pve",
                Visible = a.HqLevel >= rules.PveVisibleFromHq, Target = "pve",
            });
            vm.Main.Add(new HudButtonVM
            {
                UxId = "island.main.dragons", LabelText = Loc.Get("ui.hud.main.dragons", lang), Icon = "dragons", Target = "dragon_list",
            });
            vm.Main.Add(new HudButtonVM
            {
                // Campaign access comes from the server. An Editor preview remains read-only.
                UxId = "island.main.world", LabelText = Loc.Get("ui.hud.main.world", lang), Icon = "world",
                Visible = WorldCatalog.PreviewEnabled || WorldMapPresenter.Available(s), Target = "world_map",
                BadgeCount = s.World.Missions.Count,
            });
            vm.Main.Add(new HudButtonVM
            {
                // Đảo cục bộ: nằm trong nút Nhiệm vụ (tab Việc cần làm), không còn biểu tượng riêng.
                UxId = "island.main.todo", LabelText = Loc.Get("ui.hud.main.todo", lang), Icon = "todo",
                Visible = false, BadgeCount = todo.Rows.Count, Target = "quest?tab=todo",
            });
            if (!a.TutorialDone)
            {
                vm.TutorialMode = true;
                foreach (var b in vm.Side) b.Visible = false;
                foreach (var b in vm.Main) b.Visible = false;
            }
            return vm;
        }

        static void BuildBuilders(IslandHudVM vm, IslandState s, long now, Lang lang, P1Rules rules)
        {
            var jobs = s.Jobs.FindAll(j => j.Kind == JobKind.Build || j.Kind == JobKind.Upgrade);
            jobs.Sort((x, y) => x.StartAt.CompareTo(y.StartAt));
            for (int i = 0; i < rules.BuilderUnlockHq.Length; i++)
            {
                var slot = new JobSlotVM { UxId = $"island.builder.slot[{i + 1}]" };
                if (i >= s.Account.BuildersOwned)
                {
                    slot.State = SlotState.Locked;
                    slot.TitleText = Loc.Format("ui.builder.locked", lang, ("hq", rules.BuilderUnlockHq[i].ToString()));
                }
                else if (i < jobs.Count)
                {
                    var j = jobs[i];
                    long remaining = Math.Max(0, j.EndAt - now);
                    long total = Math.Max(1, j.EndAt - j.StartAt);
                    slot.JobId = j.Id;
                    if (j.TargetId != null) slot.Target = DeepLink.IslandFocus("job", j.Id);
                    slot.TitleText = j.BuildingName.Get(lang);
                    slot.RemainingSeconds = remaining;
                    slot.Progress01 = 1f - (float)remaining / total;
                    slot.HasProgress = true;
                    if (remaining == 0)
                    {
                        slot.State = SlotState.Done;
                        slot.DetailText = Loc.Get("ui.builder.done", lang);
                    }
                    else
                    {
                        slot.State = SlotState.Running;
                        slot.DetailText = Loc.Format("ui.builder.target", lang, ("n", j.TargetLevel.ToString()))
                                          + " · " + Fmt.Countdown(remaining, lang);
                    }
                }
                else
                {
                    slot.State = SlotState.Idle;
                    slot.TitleText = Loc.Get("ui.builder.idle", lang);
                }
                vm.Builders.Add(slot);
            }
        }

        /// <summary>Dòng việc cần làm theo thứ tự bảng H03 §3; dòng bằng 0 thì không hiện.</summary>
        public static TodoVM Todo(IslandState s, long now, Lang lang, P1Rules rules)
        {
            var vm = new TodoVM();
            int ready = BuildingPresenter.CountReady(s, now);
            if (ready > 0)
            {
                vm.Rows.Add(new TodoRowVM
                {
                    UxId = "todo.row.harvest",
                    Text = Loc.Format("ui.todo.harvest", lang, ("n", ready.ToString())),
                    Action = DragonPresenter.WriteAction(s, lang, "todo.row.harvest", "UI_island_harvest_all",
                        Loc.Get("ui.todo.harvest_all", lang), "harvest_all", null),
                });
            }
            int hungry = s.Dragons.FindAll(d => d.Satiety < rules.HungerNormalMin).Count;
            if (hungry > 0)
            {
                vm.Rows.Add(new TodoRowVM
                {
                    UxId = "todo.row.feed",
                    Text = Loc.Format("ui.todo.feed", lang, ("n", hungry.ToString())),
                    Action = DragonPresenter.WriteAction(s, lang, "todo.row.feed", "UI_island_feed_all",
                        Loc.Get("ui.todo.feed_all", lang), "feed_all",
                        s.Balance("food") < 1 ? "ui.reason.no_food" : null),
                });
            }
            foreach (var j in s.Jobs)
            {
                if (j.Kind != JobKind.Incubate || j.EndAt > now) continue;
                vm.Rows.Add(new TodoRowVM
                {
                    UxId = "todo.row.claim",
                    Text = Loc.Get("ui.todo.claim.incubate", lang),
                    Action = new ActionVM { UxId = "todo.row.claim", LabelText = Loc.Get("ui.btn.claim", lang), Target = "hatch" },
                });
                break;
            }
            var upgradable = BuildingPresenter.FirstUpgradable(s, rules.Buildings);
            if (upgradable != null)
            {
                // H03 §3 chỉ tới island?focus=building:<id>; khi chưa có camera đảo thì mở thẳng panel công trình.
                vm.Rows.Add(new TodoRowVM
                {
                    UxId = "todo.row.builder",
                    Text = Loc.Format("ui.todo.builder", lang, ("building", BuildingPresenter.Name(upgradable, rules.Buildings, lang))),
                    Action = new ActionVM
                    {
                        UxId = "todo.row.builder", LabelText = Loc.Get("ui.btn.view", lang), Target = DeepLink.Destination("building", upgradable.Id) + "&tab=up",
                    },
                });
            }
            if (s.FreeNests > 0 && s.StoredEggs > 0)
            {
                vm.Rows.Add(new TodoRowVM
                {
                    UxId = "todo.row.hatch",
                    Text = Loc.Format("ui.todo.hatch", lang, ("n", s.StoredEggs.ToString())),
                    Action = new ActionVM { UxId = "todo.row.hatch", LabelText = Loc.Get("ui.btn.hatch", lang), Target = "hatch" },
                });
            }
            if (MailPresenter.UnclaimedCount(s, now) > 0 && s.Account.HqLevel >= rules.MailBagVisibleFromHq)
            {
                vm.Rows.Add(new TodoRowVM
                {
                    UxId = "todo.row.mail",
                    Text = Loc.Format("ui.todo.mail", lang, ("n", MailPresenter.UnclaimedCount(s, now).ToString())),
                    Action = new ActionVM { UxId = "todo.row.mail", LabelText = Loc.Get("ui.btn.open", lang), Target = "mail" },
                });
            }
            if (vm.Rows.Count == 0)
            {
                long next = s.NextEventAt > now ? s.NextEventAt : long.MaxValue;
                next = Math.Min(next, BuildingPresenter.NextFullAt(s, now));
                foreach (var j in s.Jobs) if (j.EndAt > now) next = Math.Min(next, j.EndAt);
                if (next == long.MaxValue) next = now;
                var at = DateTimeOffset.FromUnixTimeSeconds(next).ToLocalTime().DateTime;
                vm.EmptyText = Loc.Format("ui.todo.empty", lang, ("time", Fmt.ClockTime(at)));
            }
            return vm;
        }

        /// <summary>
        /// Đích của deeplink <c>island?focus=…</c>: <c>building:&lt;id hoặc mã loại&gt;</c>, <c>job:&lt;job_id&gt;</c>,
        /// <c>dragon:&lt;id&gt;</c>. Trả link panel L2 cần mở, "" khi chỉ về đảo, null khi đích không có trên đảo.
        /// </summary>
        // Resolve only actual checkpoint rows. No definition-ID guessing,
        // no fabricated panel for a preserved dragon or missing job.
        public static bool HasSnapshotFocus(Dravio.Core.Network.SliceSnapshot snapshot, DeepLink link)
        {
            if (snapshot == null || link == null || !link.TryIslandFocus(out var kind, out var id)) return false;
            switch (kind)
            {
                case "building": return Array.Exists(snapshot.Buildings, b => b.Id == id);
                case "job": return Array.Exists(snapshot.Jobs, j => j.Id == id);
                case "dragon": return Array.Exists(snapshot.ActiveDragons, d => d.Id == id);
                default: return false;
            }
        }

        public static string FocusLink(IslandState s, string focus)
        {
            if (string.IsNullOrEmpty(focus)) return "";
            var link = new DeepLink("island", new System.Collections.Generic.Dictionary<string, string> { { "focus", focus } });
            if (!link.TryIslandFocus(out var kind, out var id)) return null;
            switch (kind)
            {
                case "building":
                    var b = s.Building(id) ?? s.Buildings.Find(x => x.TypeId == id && x.Level > 0) ?? s.Buildings.Find(x => x.TypeId == id);
                    return b != null ? DeepLink.Destination("building", b.Id) : null;
                case "job":
                    var j = s.Jobs.Find(x => x.Id == id);
                    if (j == null) return null;
                    if (j.TargetId != null && s.Building(j.TargetId) != null) return DeepLink.Destination("building", j.TargetId);
                    return j.Kind == JobKind.Incubate ? "hatch" : j.Kind == JobKind.Breed ? "breed" : null;
                case "dragon":
                    return s.Dragon(id) != null ? DeepLink.Destination("dragon_panel", id) : null;
                default:
                    return null;
            }
        }

        public static System.Collections.Generic.List<ResourceChipVM> Ledger(IslandState s, Lang lang, P1Rules rules)
        {
            var rows = new System.Collections.Generic.List<ResourceChipVM>();
            foreach (var id in rules.ResourceOrder)
            {
                if (id == "crystal" && s.Account.HqLevel < rules.CrystalVisibleFromHq) continue;
                rows.Add(new ResourceChipVM
                {
                    UxId = $"ledger.row[{rows.Count + 1}]",
                    ResourceId = id,
                    AmountExact = s.Balance(id),
                    AmountText = Fmt.Number(s.Balance(id), NumberStyle.Full, lang),
                    NameText = Loc.Get("res." + id, lang),
                });
            }
            return rows;
        }
    }
}
