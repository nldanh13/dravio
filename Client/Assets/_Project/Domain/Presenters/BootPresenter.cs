using System;
using Dravio.Core.Text;

namespace Dravio.Domain.Presenters
{
    /// <summary>Các bước khởi động S01 §1. Thanh tải chỉ tăng khi một bước thật xong (20/40/60/100%), không giả.</summary>
    public enum BootStep { Version = 0, Session = 1, Bootstrap = 2, Island = 3, Done = 4 }

    // The real adapter exposes an aggregate authenticated bootstrap, not
    // separate version/session callbacks. Never animate intermediate milestones.
    public sealed class AuthoritativeBootProgress
    {
        public BootStep Step { get; private set; } = BootStep.Version;
        double _started;
        public void Begin(double now) { _started = now; }
        public void CheckpointReady() { if (Step < BootStep.Island) Step = BootStep.Island; }
        public void Presented() { if (Step == BootStep.Island) Step = BootStep.Done; }
        public bool ShowRetry(double now, bool failed) => Step != BootStep.Done &&
            (failed || now - _started > BootPresenter.SlowAfterSeconds);
    }

    public sealed class BootVM
    {
        public BootStep Step;
        public float Progress01;
        public string TipText;
        /// <summary>Việc đang làm, luôn có: "Đang kết nối…", "Đang tải đảo của bạn…", "Đang dựng đảo…".</summary>
        public string StageText;
        /// <summary>"Mạng chậm, đang thử lại…" khi một bước quá 10 giây; lỗi mạng ở bước phiên; null khi bình thường.</summary>
        public string StatusText;
        public bool ShowRetry;
        /// <summary>Góc dưới phải: phiên bản + mã người chơi rút gọn (giữ 2 giây để sao chép).</summary>
        public string VersionText;
    }

    /// <summary>
    /// S01 <c>boot</c> (UX08 A1, W52): logo, thanh tải theo bước, mẹo ≤ 80 ký tự, Thử lại khi lỗi mạng, phiên bản + mã.
    /// Bản khung chưa có lớp mạng: kiểm phiên bản, phiên và <c>bootstrap</c> là bước giả, chỉ bước phiên lỗi khi mạng giả tắt.
    /// </summary>
    public static class BootPresenter
    {
        public const double SlowAfterSeconds = 10;
        public const int TipCount = 6;
        public const int TipMaxChars = 80;
        public const float HoldToCopySeconds = 2f;

        /// <summary>Tiến độ sau khi bước <paramref name="step"/> xong: bước kiểm phiên bản 20%, phiên 40%, bootstrap 60%, dựng đảo 100%.</summary>
        public static float ProgressAfter(BootStep step)
        {
            switch (step)
            {
                case BootStep.Version: return 0.2f;
                case BootStep.Session: return 0.4f;
                case BootStep.Bootstrap: return 0.6f;
                default: return 1f;
            }
        }

        /// <summary>Tiến độ khi đang làm bước <paramref name="current"/> (= mốc của bước trước, không bao giờ lùi).</summary>
        public static float ProgressAt(BootStep current) => current == BootStep.Version ? 0f : ProgressAfter(current - 1);

        public static string Tip(int index, Lang lang) =>
            Loc.Get("ui.boot.tip." + (((index % TipCount) + TipCount) % TipCount + 1), lang);

        public static string StageText(BootStep step, Lang lang) => Loc.Get(
            step <= BootStep.Session ? "ui.boot.stage.connect" : step == BootStep.Bootstrap ? "ui.boot.stage.data" : "ui.boot.stage.island", lang);

        public static BootVM View(BootStep current, bool failed, double stepSeconds, int tipIndex, string version, string uid, Lang lang)
        {
            var vm = new BootVM
            {
                Step = current,
                Progress01 = ProgressAt(current),
                TipText = Tip(tipIndex, lang),
                StageText = StageText(current, lang),
                VersionText = Loc.Format("ui.boot.version", lang, ("v", version ?? "—"), ("id", LeaderPresenter.ShortUid(uid))),
            };
            if (failed)
            {
                vm.StatusText = Loc.Get("ui.boot.offline", lang);
                vm.ShowRetry = true;
            }
            else if (stepSeconds > SlowAfterSeconds && current != BootStep.Done)
            {
                vm.StatusText = Loc.Get("ui.boot.slow", lang);
                vm.ShowRetry = true;
            }
            return vm;
        }
    }
}
