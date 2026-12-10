using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Cây node chuẩn của màn L3 (H01 §3): nền, TopBar 56 (Back · Title · TopRight · Close), Body,
    /// PrimaryAction neo DP cách mép 16 dp. Nền tràn viền; nội dung nằm trong safe area.
    /// </summary>
    public sealed class ScreenChrome
    {
        public RectTransform Safe;
        public RectTransform TopBar;
        public Text Title;
        public RectTransform TopRight;
        public RectTransform Body;
        public RectTransform PrimaryHost;

        public static ScreenChrome Build(RectTransform host, string screenId, UiRoot root)
        {
            var c = new ScreenChrome();
            var bg = Ui.Panel(host, "Background", 0, slot: null);
            Ui.Stretch(bg.rectTransform);
            // Nền màn L3: art riêng của màn, không có thì nền chung, không có nữa thì màu panel tạm.
            if (Skin.Sprite("bg.screen." + screenId) != null) Skin.Apply(bg, "bg.screen." + screenId);
            else if (!Skin.Apply(bg, "bg.screen"))
                bg.color = Tokens.BgPanelOpaque; // nền tạm đặc: ngoài đảo không thấy cảnh/nhãn đảo xuyên qua
            UxId.Tag(bg.gameObject, screenId);

            c.Safe = Ui.Node("Safe", host);
            Ui.Stretch(c.Safe);
            c.Safe.gameObject.AddComponent<SafeAreaFitter>();

            c.TopBar = Ui.Node("TopBar", c.Safe);
            c.TopBar.anchorMin = new Vector2(0, 1);
            c.TopBar.anchorMax = new Vector2(1, 1);
            c.TopBar.pivot = new Vector2(0.5f, 1);
            c.TopBar.sizeDelta = new Vector2(0, Tokens.TopBarHeight);
            c.TopBar.anchoredPosition = Vector2.zero;
            var row = Ui.Row(c.TopBar, Tokens.Space2);
            row.padding = new RectOffset(8, 8, 4, 4);

            var back = Ui.Button(c.TopBar, ButtonKind.Icon, "‹", screenId + ".top.back");
            Ui.Size(back, 48, 48);
            back.Clicked += root.Back;

            c.Title = Ui.Text(c.TopBar, "Title", "", Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UxId.Tag(c.Title.gameObject, screenId + ".top.title");
            Ui.Size(c.Title, null, 48, 1);

            c.TopRight = Ui.Node("TopRight", c.TopBar);
            Ui.Row(c.TopRight, Tokens.Space2, TextAnchor.MiddleRight);
            Ui.Size(c.TopRight, null, 48, 0);

            var close = Ui.Button(c.TopBar, ButtonKind.Icon, "×", screenId + ".top.close");
            Ui.Size(close, 48, 48);
            close.Clicked += root.CloseAllScreens;

            c.Body = Ui.Node("Body", c.Safe);
            Ui.Stretch(c.Body, Tokens.HudMargin, Tokens.HudMargin, Tokens.TopBarHeight + Tokens.Space2, Tokens.HudMargin);

            c.PrimaryHost = Ui.Node("PrimaryAction", c.Safe);
            Ui.Place(c.PrimaryHost, Ui.BottomRight, new Vector2(-Tokens.HudMargin, Tokens.HudMargin), new Vector2(10, Tokens.TouchPrimary));
            Ui.Row(c.PrimaryHost, Tokens.TouchGap, TextAnchor.MiddleRight).childForceExpandHeight = false;
            var fit = c.PrimaryHost.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            return c;
        }
    }
}
