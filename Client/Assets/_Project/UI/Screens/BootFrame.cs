using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Khung chung của S01: nền giấy ấm, logo, việc đang làm, thanh tải, mẹo (hoặc nút Thử lại ở đúng chỗ của mẹo), phiên bản.
    /// <see cref="LaunchScreen"/> (trước khi có đảo) và <see cref="BootScreen"/> (lúc dựng đảo) dùng cùng khung này nên lúc
    /// chuyển giữa hai màn không có khung trống và không phần tử nào đổi chỗ.
    /// </summary>
    public sealed class BootFrame : MonoBehaviour
    {
        const float LogoMin = 72, LogoMax = 168, BarHeight = 12;
        static int _tip = -1;

        /// <summary>Một mẹo cho cả lần mở game, để chữ không đổi khi chuyển màn.</summary>
        public static int TipIndex
        {
            get
            {
                if (_tip < 0) _tip = Random.Range(0, BootPresenter.TipCount);
                return _tip;
            }
        }

        public static Color Background => Tokens.Pal("boot.bg", "#14202A");

        public ProgressBar Bar { get; private set; }
        public Text Status { get; private set; }
        public Text Tip { get; private set; }
        public Text Version { get; private set; }
        public UiButton Retry { get; private set; }
        RectTransform _safe, _logo;
        Vector2 _layoutSize;
        float _progress = -1;

        public static BootFrame Build(RectTransform host)
        {
            var bg = Ui.Image(host, "Bg", Background, 0, raycast: true);
            Ui.Stretch(bg.rectTransform);
            Skin.Apply(bg, "bg.boot");
            var safe = Ui.Node("Safe", host);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var f = host.gameObject.AddComponent<BootFrame>();
            f._safe = safe;

            var logo = Ui.Image(safe, "Logo", Color.clear);
            f._logo = logo.rectTransform;
            UxId.Tag(logo.gameObject, "boot.logo");
            if (Skin.Apply(logo, "logo.dravio")) logo.preserveAspect = true;
            else
            {
                var word = Ui.Text(logo.rectTransform, "Word", "DRAVIO", Tokens.TypeDisplay, Tokens.BrandPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(word.rectTransform);
            }
            f.Status = Ui.Text(safe, "Status", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.LowerCenter, true, FontStyle.Bold);
            UxId.Tag(f.Status.gameObject, "boot.status");
            f.Bar = Ui.Bar(safe, "Progress", Tokens.BrandPrimary, BarHeight);
            UxId.Tag(f.Bar.gameObject, "boot.progress");
            f.Tip = Ui.Text(safe, "Tip", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperCenter, true);
            UxId.Tag(f.Tip.gameObject, "boot.tip");
            f.Retry = Ui.Button(safe, ButtonKind.Primary, Loc.Get("ui.btn.retry"), "boot.retry", new Vector2(176, Tokens.TouchMin));
            f.Retry.gameObject.SetActive(false);
            f.Version = Ui.Text(safe, "Version", "", Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.LowerRight, true);
            UxId.Tag(f.Version.gameObject, "boot.version");
            return f;
        }

        public void Show(float progress, string status, bool warn, string tip, string version, bool retry)
        {
            // Lần đầu đặt thẳng, sau đó chạy mượt tới mốc thật vừa xong; không bao giờ lùi.
            if (_progress < 0) Bar.Set(progress);
            else if (progress > _progress) Bar.SetSmooth(progress);
            _progress = Mathf.Max(_progress, progress);
            string retryLabel = Loc.Get("ui.btn.retry");
            bool changed = Status.text != status || Tip.text != tip || Version.text != version ||
                Retry.gameObject.activeSelf != retry || Retry.Label.text != retryLabel;
            Status.text = status;
            Status.color = warn ? Tokens.Warning : Tokens.TextPrimary;
            Tip.text = tip;
            Version.text = version;
            Retry.gameObject.SetActive(retry);
            if (Retry.Label.text != retryLabel) Retry.SetLabel(retryLabel);
            if (changed) Layout();
        }

        void LateUpdate()
        {
            if (_safe.rect.size != _layoutSize) Layout();
        }

        void Layout()
        {
            _layoutSize = _safe.rect.size;
            float safeWidth = _safe.rect.width > 0 ? _safe.rect.width : Tokens.CanvasDp.x;
            float safeHeight = _safe.rect.height > 0 ? _safe.rect.height : Tokens.CanvasDp.y;
            float width = Mathf.Max(1, Mathf.Min(560, safeWidth - 2 * Tokens.HudMargin));
            bool retry = Retry.gameObject.activeSelf;
            float versionHeight = Ui.TextHeight(Version, width, 16);
            float statusHeight = Ui.TextHeight(Status, width, 24);
            float retryWidth = Mathf.Min(width, Mathf.Max(176, Retry.Label.preferredWidth + 32));
            ((RectTransform)Retry.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, retryWidth);
            float tipHeight = Ui.TextHeight(Tip, width, Tokens.TouchMin);
            float slot = retry ? Mathf.Max(tipHeight, Retry.preferredHeight) : tipHeight;
            float available = safeHeight - 2 * Tokens.Space3 - versionHeight - Tokens.Space2;
            float rest = Tokens.Space4 + statusHeight + Tokens.Space2 + BarHeight + Tokens.Space3 + slot;
            // Chữ phóng to: logo nhỏ lại trước; vẫn thiếu chỗ thì bỏ mẹo. Trạng thái, thanh tải và Thử lại không bao giờ bị cắt.
            bool showTip = !retry && available - rest >= LogoMin;
            if (!retry && !showTip) rest -= slot;
            float logo = Mathf.Clamp(available - rest, 0, LogoMax);
            Tip.gameObject.SetActive(showTip);

            float y = -(Tokens.Space3 + Mathf.Max(0, (available - rest - logo) * 0.5f));
            Ui.Place(_logo, Ui.TopCenter, new Vector2(0, y), new Vector2(Mathf.Min(width, logo * 2), logo));
            y -= logo + Tokens.Space4;
            Ui.Place(Status.rectTransform, Ui.TopCenter, new Vector2(0, y), new Vector2(width, statusHeight));
            y -= statusHeight + Tokens.Space2;
            Ui.Place((RectTransform)Bar.transform, Ui.TopCenter, new Vector2(0, y), new Vector2(Mathf.Min(width, safeWidth * .5f), BarHeight));
            y -= BarHeight + Tokens.Space3;
            Ui.Place(Tip.rectTransform, Ui.TopCenter, new Vector2(0, y), new Vector2(width, tipHeight));
            Ui.Place((RectTransform)Retry.transform, Ui.TopCenter, new Vector2(0, y), new Vector2(retryWidth, Mathf.Max(Tokens.TouchMin, Retry.preferredHeight)));
            Ui.Place(Version.rectTransform, Ui.BottomRight, new Vector2(-Tokens.HudMargin, Tokens.Space3), new Vector2(width, versionHeight));
        }
    }
}
