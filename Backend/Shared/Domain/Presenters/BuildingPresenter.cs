using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>Công trình trên cảnh và panel công trình (H03 §1 cảnh, §5 panel; H02 §4.1 đệm).</summary>
    public static class BuildingPresenter
    {
        public const string CollectEndpoint = "UI_building_collect";
        public const string UpgradeEndpoint = "UI_building_upgrade";
        /// <summary>building.cancel_job (job_id, preview_id); hoàn 50% làm tròn xuống (D04-Detail §3.4).</summary>
        public const string CancelEndpoint = "UI_building_cancel";
        public const int CancelRefundPct = 50;
        /// <summary>Chưa có lệnh xem trước hủy: client tự tính số hoàn và gửi mã xem trước cục bộ.</summary>
        public const string LocalPreviewId = "local";

        /// <summary>Giá của việc (lưu lúc bắt đầu; dữ liệu cũ thì lấy giá bậc đang làm trong catalog).</summary>
        public static System.Collections.Generic.IReadOnlyList<(string res, long amount)> JobCost(IslandState s, JobState j, BuildingCatalog cat)
        {
            if (j.Cost != null) return j.Cost;
            var b = s.Building(j.TargetId);
            var next = b != null ? NextLevel(b, cat) : null;
            return next != null ? next.CostEachStep : System.Array.Empty<(string, long)>();
        }

        public static System.Collections.Generic.List<(string res, long amount)> Refund(IslandState s, JobState j, BuildingCatalog cat)
        {
            var list = new System.Collections.Generic.List<(string, long)>();
            foreach (var (res, amount) in JobCost(s, j, cat)) list.Add((res, amount * CancelRefundPct / 100));
            return list;
        }

        /// <summary>S61 confirm_irreversible cho Hủy: tiêu đề động từ + đối tượng, số hoàn từng tài nguyên, nút nguy hiểm.</summary>
        public static CancelConfirmVM CancelConfirm(IslandState s, string jobId, Lang lang, BuildingCatalog cat)
        {
            var j = s.Jobs.Find(x => x.Id == jobId);
            if (j == null) return null;
            string name = j.BuildingName.Get(lang);
            var vm = new CancelConfirmVM
            {
                TitleText = Loc.Format(j.Kind == JobKind.Build ? "ui.bld.cancel.title_build" : "ui.bld.cancel.title", lang, ("name", name)),
                BodyText = Loc.Get("ui.bld.cancel.body", lang),
                WarningText = Loc.Get("ui.dlg.irreversible", lang),
            };
            foreach (var (res, amount) in Refund(s, j, cat))
                vm.Refund.Add(new CostLineVM
                {
                    ResourceId = res, NameText = Loc.Get("res." + res, lang), Need = amount,
                    NeedText = "+" + Fmt.Number(amount, NumberStyle.Full, lang),
                    HaveText = Loc.Format("ui.dlg.after", lang, ("n", Fmt.Number(s.Balance(res) + amount, NumberStyle.Full, lang))),
                });
            vm.Confirm = DragonPresenter.WriteAction(s, lang, "dlg.confirm", CancelEndpoint,
                Loc.Get(j.Kind == JobKind.Build ? "ui.bld.cancel.confirm_build" : "ui.bld.cancel.confirm", lang), "cancel:" + j.Id, null);
            vm.Confirm.Payload = "job_id=" + j.Id + "&preview_id=" + LocalPreviewId;
            return vm;
        }

        // ── Đệm sản xuất (H02 §4.1) ──────────────────────────────────────────────

        internal static long AccruedMilli(BuildingState b, long now) =>
            b.CarryMilli + b.RatePerHourMilli * Math.Max(0, now - b.LastSettledAt) / 3600;

        /// <summary>buffer_now = min(cap, floor((carry + rate × Δt / 3600) / 1000)).</summary>
        public static long BufferNow(BuildingState b, long now)
        {
            if (b.RatePerHourMilli <= 0 || b.BufferCap <= 0) return 0;
            return Math.Min(b.BufferCap, AccruedMilli(b, now) / 1000);
        }

        /// <summary>Thời điểm đệm đầy (giây unix), hoặc now nếu đã đầy.</summary>
        public static long FullAt(BuildingState b, long now)
        {
            if (b.RatePerHourMilli <= 0) return long.MaxValue;
            // Đếm từ lần chốt, tránh làm tròn phần đã tích lũy ở mỗi lần mở bảng.
            long missing = b.BufferCap * 1000 - b.CarryMilli;
            if (missing <= 0) return now;
            long seconds = (missing * 3600 + b.RatePerHourMilli - 1) / b.RatePerHourMilli;
            return Math.Max(now, b.LastSettledAt + seconds);
        }

        public static bool IsProducer(BuildingState b) => b.RatePerHourMilli > 0 && b.BufferCap > 0;

        /// <summary>Số công trình có đệm ≥ 1 (dòng todo.row.harvest, H03 §3).</summary>
        public static int CountReady(IslandState s, long now)
        {
            int n = 0;
            foreach (var b in s.Buildings) if (BufferNow(b, now) >= 1) n++;
            return n;
        }

        /// <summary>Thời điểm công trình sớm nhất đầy đệm, cho câu todo.empty.</summary>
        public static long NextFullAt(IslandState s, long now)
        {
            long best = long.MaxValue;
            foreach (var b in s.Buildings) if (IsProducer(b)) best = Math.Min(best, FullAt(b, now));
            return best;
        }

        public static int FreeBuilders(IslandState s) => Math.Max(0, s.Account.BuildersOwned - s.BusyBuilders);

        // ── Luật nâng cấp (chỉ để hiển thị; máy chủ kiểm lại) ──────────────────────

        /// <summary>Cấp kế mà bậc kế thuộc về, null ở cấp tối đa.</summary>
        public static BuildingLevelDef NextLevel(BuildingState b, BuildingCatalog cat)
        {
            var def = cat.Get(b.TypeId);
            if (def == null || b.Level >= def.MaxLevel) return null;
            return def.Level(b.Level + 1);
        }

        static int HqLevel(IslandState s) => s.Account.HqLevel;

        /// <summary>
        /// Lý do khóa nút nâng theo thứ tự H03 §5: tối đa, đang nâng, nhà chính thấp, không thợ, thiếu tài nguyên.
        /// Trả về null khi nâng được.
        /// </summary>
        public static string UpgradeBlock(IslandState s, BuildingState b, BuildingCatalog cat, Lang lang)
        {
            var next = NextLevel(b, cat);
            if (next == null) return Loc.Get("ui.reason.max_level", lang);
            if (s.BuildJobOn(b.Id) != null) return Loc.Get("ui.reason.upgrading", lang);
            if (b.TypeId == BuildingCatalog.Hq && s.Core.TendEndsAt != 0) return Loc.Get("error.BUSY", lang);
            if (HqLevel(s) < next.MinHq) return Loc.Format("ui.reason.hq", lang, ("n", next.MinHq.ToString()));
            if (FreeBuilders(s) < 1) return Loc.Get("error.NO_BUILDER", lang);
            foreach (var (res, amount) in next.CostEachStep)
                if (s.Balance(res) < amount) return Loc.Get("error.INSUFFICIENT", lang);
            return null;
        }

        /// <summary>Công trình đầu tiên nâng được ngay (dòng todo.row.builder), null nếu không có.</summary>
        public static BuildingState FirstUpgradable(IslandState s, BuildingCatalog cat)
        {
            if (FreeBuilders(s) < 1) return null;
            foreach (var b in s.Buildings)
                if (UpgradeBlock(s, b, cat, Lang.Vi) == null) return b;
            return null;
        }

        public static string Name(BuildingState b, BuildingCatalog cat, Lang lang)
        {
            var def = cat.Get(b.TypeId);
            return def != null ? def.Name.Get(lang) : b.TypeId;
        }

        // ── Cảnh ─────────────────────────────────────────────────────────────────

        public static List<SceneBuildingVM> Scene(IslandState s, long now, Lang lang, BuildingCatalog cat)
        {
            var list = new List<SceneBuildingVM>();
            foreach (var b in s.Buildings)
            {
                var def = cat.Get(b.TypeId);
                var vm = new SceneBuildingVM
                {
                    BuildingId = b.Id,
                    TypeId = b.TypeId,
                    NameText = Name(b, cat, lang),
                    LevelText = b.Level.ToString(),
                    X = b.X,
                    Y = b.Y,
                    Footprint = def?.Footprint ?? 3,
                };
                var job = s.BuildJobOn(b.Id);
                if (job != null)
                {
                    vm.Busy = true;
                    long total = Math.Max(1, job.EndAt - job.StartAt);
                    vm.Job01 = 1f - (float)Math.Max(0, job.EndAt - now) / total;
                }
                if (IsProducer(b))
                {
                    long buf = BufferNow(b, now);
                    vm.Bubble = buf * 2 >= b.BufferCap;
                    vm.BubbleFull = buf >= b.BufferCap;
                    vm.BubbleResource = def?.Produces;
                    vm.BubblePending = s.Pending.Contains("collect:" + b.Id) || s.Pending.Contains("harvest_all");
                }
                list.Add(vm);
            }
            return list;
        }

        // ── Panel ────────────────────────────────────────────────────────────────

        public static BuildingPanelVM Panel(IslandState s, string buildingId, long now, Lang lang, BuildingCatalog cat)
        {
            var b = s.Building(buildingId);
            if (b == null) return null;
            var def = cat.Get(b.TypeId);
            var cur = def?.Level(b.Level);
            var next = NextLevel(b, cat);
            string name = Name(b, cat, lang);
            var vm = new BuildingPanelVM
            {
                BuildingId = b.Id,
                TypeId = b.TypeId,
                TitleText = Loc.Format("ui.bld.title", lang, ("name", name), ("n", b.Level.ToString())),
                Initial = name.Substring(0, 1),
                MaxLevel = next == null,
            };

            BuildCompare(vm.Compare, cur, next, lang);
            vm.EffectText = vm.Compare.Count == 0 ? Loc.Get("ui.bld.hq_unlocks", lang) : EffectLine(vm.Compare[0], lang);
            if (b.TypeId != BuildingCatalog.Hq && vm.Compare.Count == 0) vm.EffectText = "";

            if (IsProducer(b))
            {
                long buf = BufferNow(b, now);
                vm.HasBuffer = true;
                vm.Buffer01 = (float)buf / b.BufferCap;
                string have = Fmt.Number(buf, NumberStyle.Full, lang), capText = Fmt.Number(b.BufferCap, NumberStyle.Full, lang);
                if (buf >= b.BufferCap)
                    vm.BufferText = Loc.Format("ui.bld.buffer_full", lang, ("have", have), ("cap", capText));
                else
                {
                    var at = DateTimeOffset.FromUnixTimeSeconds(FullAt(b, now)).ToLocalTime().DateTime;
                    vm.BufferText = Loc.Format("ui.bld.buffer", lang, ("have", have), ("cap", capText), ("time", Fmt.ClockTime(at)));
                }
                if (buf >= 1)
                {
                    vm.Collect = DragonPresenter.WriteAction(s, lang, "bld.info.collect", CollectEndpoint,
                        Loc.Format("ui.bld.collect", lang, ("n", Fmt.Number(buf, NumberStyle.Full, lang))),
                        "collect:" + b.Id, null);
                    vm.Collect.TargetId = b.Id;
                }
            }

            var job = s.BuildJobOn(b.Id);
            if (job != null)
            {
                long remaining = Math.Max(0, job.EndAt - now);
                long total = Math.Max(1, job.EndAt - job.StartAt);
                vm.Job = new JobSlotVM
                {
                    UxId = "bld.info.job",
                    JobId = job.Id,
                    State = remaining == 0 ? SlotState.Done : SlotState.Running,
                    TitleText = name,
                    DetailText = remaining == 0
                        ? Loc.Get("ui.bld.job_done", lang)
                        : Loc.Format("ui.bld.job", lang, ("n", job.TargetLevel.ToString()), ("t", Fmt.Countdown(remaining, lang))),
                    RemainingSeconds = remaining,
                    HasProgress = true,
                    Progress01 = 1f - (float)remaining / total,
                };
                // Hủy nằm trong ⋯ (S23 §3); việc đã tới giờ thì không hủy được (JOB_FINISHED).
                if (remaining > 0)
                    vm.Cancel = new ActionVM { UxId = "bld.info.cancel", LabelText = Loc.Get("ui.bld.cancel", lang), Endpoint = CancelEndpoint, TargetId = job.Id };
            }

            // Bậc và giá của bậc kế.
            if (next != null)
            {
                if (next.Steps > 1)
                    vm.StepsText = Loc.Format("ui.bld.steps", lang, ("k", (b.Step + 1).ToString()), ("n", next.Steps.ToString()));
                foreach (var (res, amount) in next.CostEachStep)
                {
                    long have = s.Balance(res);
                    vm.Cost.Add(new CostLineVM
                    {
                        ResourceId = res,
                        NameText = Loc.Get("res." + res, lang),
                        Need = amount,
                        Have = have,
                        NeedText = Fmt.Number(amount, NumberStyle.Full, lang),
                        HaveText = Fmt.Number(have, NumberStyle.Hud, lang),
                        IsShort = have < amount,
                    });
                }
                vm.TimeText = Loc.Format("ui.bld.time", lang, ("t", Fmt.Duration(next.SecondsEachStep, lang)));
                vm.ReqMet = HqLevel(s) >= next.MinHq;
                vm.ReqText = (vm.ReqMet ? "√ " : "× ") + Loc.Format("ui.bld.req_hq", lang, ("n", next.MinHq.ToString()));
            }

            string label = next != null && next.Steps > 1
                ? Loc.Format("ui.bld.upgrade_step", lang, ("k", (b.Step + 1).ToString()))
                : Loc.Get("ui.btn.upgrade", lang);
            vm.Upgrade = UpgradeAction(s, b, cat, lang, "bld.up.primary", label);
            vm.Primary = job != null
                ? new ActionVM { UxId = "bld.info.primary", LabelText = Loc.Get("ui.bld.progress", lang), Target = $"building?id={b.Id}&tab=up" }
                : UpgradeAction(s, b, cat, lang, "bld.info.primary", label);
            if (b.TypeId == BuildingCatalog.Warehouse) BuildStorage(vm, s, cat, lang);
            if (b.TypeId == "BLD_003")
            {
                vm.InfoLines.Add(Loc.Format("ui.bld.nest_active", lang, ("a", s.Dragons.Count.ToString()), ("b", s.ActiveCap.ToString())));
                vm.InfoLines.Add(Loc.Format("ui.hatch.storage", lang, ("c", s.StoredEggs.ToString()), ("d", BreedPresenter.EggCap(s).ToString())));
                vm.Hatch = new ActionVM { UxId = "bld.info.hatch", LabelText = Loc.Get("ui.hatch.title", lang), Target = "hatch" };
            }
            if (b.Level > 0 && P1Rules.Default.Craft.All.Exists(r => r.Station == b.TypeId))
                vm.Craft = new ActionVM { UxId = "bld.info.craft", LabelText = Loc.Get("ui.craft.title", lang), Target = "craft?station=" + b.TypeId };
            return vm;
        }

        /// <summary>Phần ngưỡng đến từ các Kho cơ bản đã xây (protection_each_resource theo cấp).</summary>
        public static long WarehouseProtection(IslandState s, BuildingCatalog cat)
        {
            long sum = 0;
            var def = cat.Get(BuildingCatalog.Warehouse);
            if (def == null) return 0;
            foreach (var b in s.Buildings)
                if (b.TypeId == BuildingCatalog.Warehouse && b.Level > 0) sum += def.Level(b.Level)?.Protection ?? 0;
            return sum;
        }

        /// <summary>
        /// Ngưỡng bảo vệ một tài nguyên = protection_base + Kho cơ bản. Phần từ Nhà chính (D11-Detail §5.1) chưa có cột trong
        /// GameData (hq_levels_release không có protection), nên chưa cộng.
        /// </summary>
        public static long Protection(IslandState s, string res, BuildingCatalog cat, P1Rules rules = null)
        {
            rules = rules ?? P1Rules.Default;
            long baseP = rules.ProtectionBase.TryGetValue(res, out var v) ? v : 0;
            return baseP + (Array.IndexOf(rules.WarehouseResources, res) >= 0 ? WarehouseProtection(s, cat) : 0);
        }

        static void BuildStorage(BuildingPanelVM vm, IslandState s, BuildingCatalog cat, Lang lang)
        {
            var rules = P1Rules.Default;
            foreach (var res in rules.WarehouseResources)
            {
                long bal = s.Balance(res), prot = Protection(s, res, cat, rules);
                vm.Storage.Add(new StorageRowVM
                {
                    ResourceId = res,
                    NameText = Loc.Get("res." + res, lang),
                    BalanceText = Fmt.Number(bal, NumberStyle.Full, lang),
                    ProtectedText = Fmt.Number(prot, NumberStyle.Full, lang),
                    Safe = bal <= prot,
                });
            }
            long basic = rules.ProtectionBase.TryGetValue("gold", out var g) ? g : 0;
            vm.StorageBreakdownText = Loc.Format("ui.bld.storage_breakdown", lang,
                ("base", Fmt.Number(basic, NumberStyle.Full, lang)), ("store", Fmt.Number(WarehouseProtection(s, cat), NumberStyle.Full, lang)));
            vm.StorageNoteText = Loc.Get("ui.bld.storage_note", lang);
            vm.EffectText = "";
        }

        static ActionVM UpgradeAction(IslandState s, BuildingState b, BuildingCatalog cat, Lang lang, string uxId, string label)
        {
            var a = DragonPresenter.WriteAction(s, lang, uxId, UpgradeEndpoint, label, "upgrade:" + b.Id, null);
            a.TargetId = b.Id;
            string block = UpgradeBlock(s, b, cat, lang);
            if (a.Enabled && block != null)
            {
                a.Enabled = false;
                a.DisabledReasonText = block;
            }
            return a;
        }

        internal static void BuildCompare(List<CompareRowVM> rows, BuildingLevelDef cur, BuildingLevelDef next, Lang lang)
        {
            if (cur == null) return;
            void Row(string key, double now, double? nxt, Func<double, string> fmt)
            {
                rows.Add(new CompareRowVM
                {
                    LabelText = Loc.Get(key, lang),
                    CurrentText = fmt(now),
                    NextText = nxt.HasValue ? fmt(nxt.Value) : null,
                    Up = nxt.HasValue && nxt.Value > now,
                });
            }
            string Num(double v) => Fmt.Number((long)Math.Round(v), NumberStyle.Full, lang);
            string Rate(double v) => Loc.Format("ui.bld.rate_value", lang, ("n", Num(v)));

            if (cur.RatePerHour > 0) Row("ui.bld.rate", cur.RatePerHour, next?.RatePerHour, Rate);
            if (cur.Capacity > 0) Row("ui.bld.capacity", cur.Capacity, next?.Capacity, Num);
            if (cur.Protection > 0) Row("ui.bld.protection", cur.Protection, next?.Protection, Num);
        }

        internal static string EffectLine(CompareRowVM r, Lang lang) => r.NextText == null
            ? Loc.Format("ui.bld.effect_max", lang, ("label", r.LabelText), ("now", r.CurrentText))
            : Loc.Format("ui.bld.effect", lang, ("label", r.LabelText), ("now", r.CurrentText), ("next", r.NextText));
    }
}
