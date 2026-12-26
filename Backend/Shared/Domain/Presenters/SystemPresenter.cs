using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>Màn hệ thống L5 trong P1 (S01-system §2). <c>playtime_limit</c> (S12) chưa làm: PLAYTIME_LIMIT là P3.</summary>
    public enum SystemKind { ForceUpdate, Maintenance, SessionReplaced, OfflineFull, TakeoverRequired, SessionInUse, AuthRequired, SyncBlocked, PendingStorage, Reconnecting }

    /// <summary>Chỉ báo mạng không chặn chạm trước khi tới màn offline_full.</summary>
    public enum ConnectionCue { None, Spinner, Banner }

    // One 30-second grace window for a single unresolved exchange. Time is
    // unscaled local monotonic time, never the server clock or device wall clock.
    public sealed class CampaignReconnect
    {
        double _since = -1, _next;
        int _attempt;

        public static bool Transient(string code) => code == "DISCONNECTED" || code == "SERVER_BUSY";
        public static double Delay(int attempt, double jitter)
        {
            if (double.IsNaN(jitter) || double.IsInfinity(jitter)) jitter = .5;
            jitter = Math.Max(0, Math.Min(1, jitter));
            return Math.Min(8, (1 << Math.Min(3, Math.Max(0, attempt))) * (.85 + .30 * jitter));
        }

        public void Failed(double now, double jitter, bool stagingP1 = false)
        {
            if (_since < 0) _since = now;
            _next = now + (stagingP1 ? (2 << Math.Min(2, _attempt)) : Delay(_attempt, jitter));
            _attempt = Math.Min(3, _attempt + 1);
        }

        public bool InGrace(double now) => _since >= 0 && now - _since < SystemPresenter.OfflineFullAfterSeconds;
        public bool Expired(double now) => _since >= 0 && !InGrace(now);
        public bool CanRetry(double now) => InGrace(now) && now >= _next;
        public void Reset() { _since = -1; _next = 0; _attempt = 0; }
    }

    public sealed class SystemScreenVM
    {
        public SystemKind Kind;
        public string ScreenId;
        /// <summary>Ký hiệu tạm thay minh họa 120 dp (hộp quà mới, búa, hai điện thoại, mây đứt) cho tới khi có art.</summary>
        public string IconText;
        public string TitleText;
        public string BodyText;
        public ActionVM Primary;
        /// <summary>Nút phụ: Đóng (popup mạng, bảo trì) hoặc Thoát (xung đột phiên, lỗi xác thực); null khi nút chính đã là Thoát.</summary>
        public ActionVM Secondary;
    }

    public sealed class WelcomeBackVM
    {
        public string TitleText;
        /// <summary>Tối đa 3 dòng theo ưu tiên S13 §2: đầy hàng, việc xong, rồng đói.</summary>
        public readonly List<TodoRowVM> Lines = new List<TodoRowVM>();
        public ActionVM Primary;
    }

    /// <summary>
    /// S02 <c>force_update</c>, S03 <c>maintenance</c>, S09 <c>session_replaced</c>, S11 <c>offline_full</c>, S13 <c>welcome_back</c>.
    /// Chữ màn hệ thống lấy theo <c>ui.sys.*</c> trong GameData/localization; nút theo S01-system §2.
    /// </summary>
    public static class SystemPresenter
    {
        public const long OfflineFullAfterSeconds = 30;
        /// <summary>S11: tự thử lại 5 → 10 → 20 → 30 giây (giữ 30 về sau).</summary>
        public static readonly int[] RetryBackoff = { 5, 10, 20, 30 };
        public const long WelcomeBackAwaySeconds = 4 * 3600;
        public const int WelcomeBackMaxLines = 3;

        public static readonly Dictionary<string, SystemKind> Ids = new Dictionary<string, SystemKind>
        {
            { "force_update", SystemKind.ForceUpdate },
            { "maintenance", SystemKind.Maintenance },
            { "session_replaced", SystemKind.SessionReplaced },
            { "offline_full", SystemKind.OfflineFull },
            { "takeover_required", SystemKind.TakeoverRequired },
            { "session_in_use", SystemKind.SessionInUse },
            { "auth_required", SystemKind.AuthRequired },
            { "sync_blocked", SystemKind.SyncBlocked },
            { "pending_storage", SystemKind.PendingStorage },
            { "reconnecting", SystemKind.Reconnecting },
        };

        public const string TakeoverEndpoint = "session.takeover";

        /// <summary>session.takeover: xác nhận tường minh + epoch phiên trước (bootstrap takeover_required.expected_previous_epoch).</summary>
        public static string TakeoverPayload(long expectedPreviousEpoch) =>
            "expected_previous_epoch=" + expectedPreviousEpoch + "&confirm=true";

        public static string Id(SystemKind k)
        {
            foreach (var kv in Ids) if (kv.Value == k) return kv.Key;
            return null;
        }

        /// <summary>S03 §2: bảo trì tự hỏi lại mỗi 60 giây.</summary>
        public const int MaintenanceRetrySeconds = 60;

        /// <summary>Popup mạng: đóng lại khi mạng về; dưới 3 giây chỉ có chấm nhỏ ở góc, chưa có bảng.</summary>
        public static bool IsNetwork(SystemKind k) => k == SystemKind.Reconnecting || k == SystemKind.OfflineFull;

        /// <summary>Bảng có nút Đóng. Xung đột phiên, xác thực và dữ liệu chưa khớp phải được giải quyết nên không đóng được.</summary>
        public static bool Dismissible(SystemKind k) => IsNetwork(k) || k == SystemKind.Maintenance;

        /// <summary>Bảng theo số giây mất mạng liên tục; null khi mạng còn hoặc mất dưới 3 giây.</summary>
        public static SystemKind? NetworkPopup(bool online, long away)
        {
            if (online || away < ConnectionBannerAfterSeconds) return null;
            return away < OfflineFullAfterSeconds ? SystemKind.Reconnecting : SystemKind.OfflineFull;
        }

        public static int RetryDelay(int attempt) => RetryBackoff[Math.Min(Math.Max(attempt, 0), RetryBackoff.Length - 1)];

        public static bool ShouldShowOffline(bool online, long offlineSince, long now) =>
            !online && offlineSince >= 0 && now - offlineSince >= OfflineFullAfterSeconds;

        /// <summary>Mất mạng dưới mốc này chỉ hiện biểu tượng xoay nhỏ ở góc (MOBILE_RECONNECT_V1 §4: 0–3 giây).</summary>
        public const long ConnectionBannerAfterSeconds = 3;

        /// <summary>
        /// Chỉ báo mạng nhiều tầng, không khóa màn: đang đồng bộ hoặc mất mạng dưới 3 giây → xoay nhỏ ở góc;
        /// 3–30 giây → dải "Đang kết nối lại…" không chặn chạm; từ 30 giây → màn offline_full (S11) thay thế.
        /// Từ 23/12/2026 bảng Đang nối lại (<see cref="NetworkPopup"/>) đứng trước dải; dải chỉ còn sau khi người chơi đóng bảng.
        /// </summary>
        public static ConnectionCue Cue(bool online, bool syncing, long offlineSince, long now)
        {
            if (online) return syncing ? ConnectionCue.Spinner : ConnectionCue.None;
            if (offlineSince < 0) return ConnectionCue.Spinner;
            long away = now - offlineSince;
            if (away >= OfflineFullAfterSeconds) return ConnectionCue.None;
            return away >= ConnectionBannerAfterSeconds ? ConnectionCue.Banner : ConnectionCue.Spinner;
        }

        /// <summary>Mã lỗi biên nhận dẫn tới màn hệ thống (H06 §1 bước 3); null = toast bình thường.</summary>
        /// <summary>
        /// Cổng gửi lệnh ghi (MOBILE_RECONNECT_V1 §4): mất mạng → không gửi (không có hàng đợi ngoại tuyến); đang đồng bộ →
        /// chờ mốc ready; mỗi lúc chỉ một thao tác chưa có kết quả. Trả khóa chữ để báo, null khi được gửi.
        /// </summary>
        public static string MutationBlock(IslandState s, string pendingKey)
        {
            if (!s.Online) return "error.OFFLINE";
            if (s.Syncing) return "ui.reason.syncing";
            if (s.Pending.Contains(pendingKey)) return "";
            if (s.Pending.Count > 0) return "ui.toast.wait_previous";
            return null;
        }

        /// <summary>Lỗi trình bày dạng hộp "Đồng bộ lại" (error_catalog ui_presentation = modal_confirm) thay vì toast.</summary>
        public static bool IsSyncModal(string code) => code == "BATTLE_BUSY" || code == "BATTLE_ABORTED";

        public static SystemKind? FromError(string code)
        {
            if (code == "SESSION_REPLACED") return SystemKind.SessionReplaced;
            if (code == "MAINTENANCE") return SystemKind.Maintenance;
            if (code == "SESSION_IN_USE") return SystemKind.SessionInUse;
            if (code == "AUTH_REQUIRED") return SystemKind.AuthRequired;
            if (code == "SYNC_BLOCKED") return SystemKind.SyncBlocked;
            if (code == "CLIENT_UPDATE_REQUIRED") return SystemKind.ForceUpdate;
            return null;
        }

        /// <param name="maintenanceEndAt">S:flags.maintenance_end_at (giây unix); ≤ 0 = chưa rõ.</param>
        /// <param name="localTime">Đổi giây unix sang giờ địa phương đã định dạng.</param>
        public static SystemScreenVM View(SystemKind k, long maintenanceEndAt, Lang lang, Func<long, string> localTime, bool pending)
        {
            string id = Id(k);
            var vm = new SystemScreenVM { Kind = k, ScreenId = id };
            string btn;
            switch (k)
            {
                case SystemKind.ForceUpdate:
                    vm.IconText = "↑";
                    btn = "ui.sys.btn.update";
                    vm.BodyText = Loc.Get("ui.sys.force_update_body", lang);
                    break;
                case SystemKind.Maintenance:
                    vm.IconText = "⚒";
                    btn = "ui.btn.retry";
                    string eta = maintenanceEndAt > 0 ? localTime(maintenanceEndAt) : Loc.Get("ui.sys.eta_unknown", lang);
                    vm.BodyText = Loc.Format("ui.sys.maintenance_body", lang, ("eta_local", eta));
                    break;
                case SystemKind.TakeoverRequired:
                    // bootstrap trả takeover_required: không tự tiếp quản, người chơi phải xác nhận (D23.06, F-17).
                    vm.IconText = "⇄";
                    btn = "ui.sys.btn.takeover";
                    vm.BodyText = Loc.Get("ui.sys.takeover_required_body", lang);
                    break;
                case SystemKind.SessionInUse:
                case SystemKind.AuthRequired:
                case SystemKind.SyncBlocked:
                    vm.IconText = k == SystemKind.SessionInUse ? "⇄" : "!";
                    btn = "ui.btn.retry";
                    vm.BodyText = Loc.Get("ui.sys." + id + "_body", lang);
                    break;
                case SystemKind.PendingStorage:
                    vm.IconText = "!";
                    btn = "ui.btn.quit";
                    vm.BodyText = Loc.Get("ui.sys.pending_storage_body", lang);
                    break;
                case SystemKind.Reconnecting:
                    vm.IconText = "☁";
                    btn = "ui.btn.retry";
                    vm.BodyText = Loc.Get("ui.sys.reconnecting_body", lang);
                    break;
                case SystemKind.SessionReplaced:
                    vm.IconText = "⇄";
                    btn = "ui.sys.btn.reenter";
                    vm.BodyText = Loc.Get("ui.sys.session_replaced_body", lang);
                    break;
                default:
                    vm.IconText = "☁";
                    btn = "ui.btn.retry";
                    vm.BodyText = Loc.Get("ui.sys.offline_body", lang);
                    break;
            }
            string titleKey = k == SystemKind.OfflineFull ? "ui.sys.offline_title" : "ui.sys." + id + "_title";
            vm.TitleText = Loc.Get(titleKey, lang);
            vm.Primary = new ActionVM { UxId = "sys.primary", LabelText = Loc.Get(btn, lang), Pending = pending };
            if (btn != "ui.btn.quit")
                vm.Secondary = new ActionVM { UxId = "sys.secondary", LabelText = Loc.Get(Dismissible(k) ? "ui.btn.close" : "ui.btn.quit", lang) };
            return vm;
        }

        /// <summary>
        /// S13: chỉ khi vắng &gt; 4 giờ và có ít nhất một dòng. <paramref name="lastSeen"/> ≤ 0 (lần đầu mở) thì không hiện.
        /// Việc "đã xong" là việc tới giờ sau lúc rời đi mà máy chủ chưa chốt.
        /// </summary>
        // Only fields available in the verified slice: ready jobs with a known
        // end time, and actual active dragon satiety. Buffer capacity is absent.
        public static string[] SnapshotWelcome(WingsToLight.Core.Network.SliceSnapshot snapshot, long lastSeen, Lang lang, int hungerNormalMin)
        {
            if (snapshot == null || !snapshot.ServerReady || lastSeen <= 0 ||
                snapshot.AsOfMilliseconds / 1000 - lastSeen <= WelcomeBackAwaySeconds)
                return Array.Empty<string>();
            int ready = Array.FindAll(snapshot.Jobs, j => j.State == "ready" && j.HasEndAt &&
                j.EndAtMilliseconds / 1000 > lastSeen && j.EndAtMilliseconds <= snapshot.AsOfMilliseconds).Length;
            int hungry = Array.FindAll(snapshot.ActiveDragons, d => d.SatietyMilli < hungerNormalMin * 1000).Length;
            var lines = new List<string>();
            if (ready > 0) lines.Add(Loc.Format("ui.wb.jobs_done", lang, ("n", ready.ToString())));
            if (hungry > 0) lines.Add(Loc.Format("ui.wb.hungry", lang, ("n", hungry.ToString())));
            return lines.ToArray();
        }

        public static WelcomeBackVM WelcomeBack(IslandState s, long now, long lastSeen, Lang lang, P1Rules rules,
            string settledSummary = null)
        {
            if (lastSeen <= 0 || now - lastSeen <= WelcomeBackAwaySeconds) return null;
            var vm = new WelcomeBackVM { TitleText = Loc.Get("ui.wb.title", lang) };
            int ready = BuildingPresenter.CountReady(s, now);
            if (ready > 0)
                vm.Lines.Add(new TodoRowVM { UxId = "wb.line[1]", Text = Loc.Format("ui.wb.full", lang, ("n", ready.ToString())) });

            var done = s.Jobs.FindAll(j => j.EndAt <= now && j.EndAt > lastSeen);
            if (!string.IsNullOrEmpty(settledSummary))
                vm.Lines.Add(new TodoRowVM { UxId = $"wb.line[{vm.Lines.Count + 1}]", Text = settledSummary });
            else if (done.Count == 1)
                vm.Lines.Add(new TodoRowVM { UxId = $"wb.line[{vm.Lines.Count + 1}]", Text = Loc.Format("ui.wb.job_done", lang, ("job", JobName(done[0], lang))) });
            else if (done.Count > 1)
                vm.Lines.Add(new TodoRowVM { UxId = $"wb.line[{vm.Lines.Count + 1}]", Text = Loc.Format("ui.wb.jobs_done", lang, ("n", done.Count.ToString())) });

            int hungry = s.Dragons.FindAll(d => d.Satiety < rules.HungerNormalMin).Count;
            if (hungry > 0)
                vm.Lines.Add(new TodoRowVM { UxId = $"wb.line[{vm.Lines.Count + 1}]", Text = Loc.Format("ui.wb.hungry", lang, ("n", hungry.ToString())) });

            if (vm.Lines.Count == 0) return null;
            vm.Primary = ready > 0
                ? DragonPresenter.WriteAction(s, lang, "wb.harvest_all", "UI_island_harvest_all", Loc.Get("ui.todo.harvest_all", lang), "harvest_all", null)
                : new ActionVM { UxId = "wb.home", LabelText = Loc.Get("ui.wb.home", lang) };
            return vm;
        }

        public static string JobName(JobState j, Lang lang)
        {
            switch (j.Kind)
            {
                case JobKind.Incubate: return Loc.Get("ui.wb.job.incubate", lang);
                case JobKind.Breed: return Loc.Get("ui.wb.job.breed", lang);
                case JobKind.Evolve: return Loc.Get("ui.wb.job.evolve", lang);
                default:
                    return Loc.Format("ui.wb.job.upgrade", lang, ("building", j.BuildingName.Get(lang)), ("n", j.TargetLevel.ToString()));
            }
        }
    }
}
