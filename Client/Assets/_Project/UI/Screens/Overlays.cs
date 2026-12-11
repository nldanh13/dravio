using System;
using System.Collections;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Core.Navigation;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>Mô tả một hộp thoại K6. Hàng nút: phụ trái 48, chính phải 64.</summary>
    public sealed class DialogSpec
    {
        public string Id;
        public string Title;
        public string Body;
        public string PrimaryLabel;
        public string SecondaryLabel;
        public Action OnPrimary;
        public Action OnSecondary;
        /// <summary>S61 confirm_irreversible: nút chính kiểu nguy hiểm; không đóng bằng chạm nền.</summary>
        public bool PrimaryDanger;
        public bool Closable = true;
        /// <summary>Hộp neo dưới thanh tài nguyên thay vì giữa màn (resource_ledger).</summary>
        public bool AnchorTopRight;
        /// <summary>Bề rộng hộp giữa màn (dp).</summary>
        public float Width = 320;
        /// <summary>Thân tùy biến; gọi lại khi kho đổi để số luôn đúng.</summary>
        public Action<RectTransform, GameContext> BuildBody;
    }

    public sealed class DialogView : MonoBehaviour
    {
        DialogSpec _spec;
        RectTransform _body;

        public static DialogView Create(RectTransform layer, DialogSpec spec, UiRoot root, GameContext ctx)
        {
            var host = Ui.Node("Dialog_" + spec.Id, layer);
            Ui.Stretch(host);
            var view = host.gameObject.AddComponent<DialogView>();
            view._spec = spec;

            // Nền mờ 60% chặn chạm lớp dưới; chạm nền = đóng nếu hộp cho phép.
            var scrim = Ui.Image(host, "Scrim", Tokens.BgScrim, 0, raycast: true);
            Ui.Stretch(scrim.rectTransform);
            var scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() => { if (spec.Closable && !spec.PrimaryDanger) root.CloseDialog(spec); });

            var safe = Ui.Node("Safe", host);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var panel = Ui.Panel(safe, "Box", Tokens.RadiusL);
            var prt = panel.rectTransform;
            if (spec.AnchorTopRight)
                Ui.Place(prt, Ui.TopRight, new Vector2(-Tokens.HudMargin, -64), new Vector2(256, 10));
            else
                Ui.Place(prt, Ui.Center, Vector2.zero, new Vector2(spec.Width, 10));
            UxId.Tag(panel.gameObject, spec.Id);
            var col = Ui.Column(prt, Tokens.Space2);
            col.padding = new RectOffset(16, 16, 16, 16);
            var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var head = Ui.Node("Head", prt);
            Ui.Row(head, Tokens.Space2);
            var title = Ui.Text(head, "Title", spec.Title, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Size(title, null, 48, 1);
            if (spec.Closable)
            {
                var close = Ui.Button(head, ButtonKind.Icon, "×", spec.Id + ".close");
                Ui.Size(close, 48, 48);
                close.Clicked += () => root.CloseDialog(spec);
            }

            if (!string.IsNullOrEmpty(spec.Body))
                Ui.Text(prt, "Body", spec.Body, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);

            if (spec.BuildBody != null)
            {
                view._body = Ui.Node("Custom", prt);
                Ui.Column(view._body, Tokens.Space1);
            }

            if (spec.PrimaryLabel != null || spec.SecondaryLabel != null)
            {
                var row = Ui.Node("Actions", prt);
                Ui.Row(row, Tokens.TouchGap, TextAnchor.MiddleRight);
                if (spec.SecondaryLabel != null)
                {
                    var b = Ui.Button(row, ButtonKind.Secondary, spec.SecondaryLabel, spec.Id + ".secondary");
                    Ui.FitWidth(b, 96);
                    b.Clicked += () =>
                    {
                        if (root.CloseDialog(spec)) spec.OnSecondary?.Invoke();
                    };
                }
                if (spec.PrimaryLabel != null)
                {
                    var b = Ui.Button(row, ButtonKind.Primary, spec.PrimaryLabel, spec.Id + ".primary");
                    if (spec.PrimaryDanger) b.SetDanger(true);
                    Ui.FitWidth(b, 120);
                    b.Clicked += () =>
                    {
                        if (root.CloseDialog(spec)) spec.OnPrimary?.Invoke();
                    };
                }
            }
            view.Refresh(ctx);
            return view;
        }

        public void Refresh(GameContext ctx)
        {
            if (_body == null || _spec.BuildBody == null) return;
            for (int i = _body.childCount - 1; i >= 0; i--)
            {
                var child = _body.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            _spec.BuildBody(_body, ctx);
        }
    }

    /// <summary>C-17 toast: neo trên giữa, rộng ≤ 640 dp, ≤ 2 dòng.</summary>
    public static class ToastView
    {
        public static GameObject Create(RectTransform layer, string text, ToastKind kind)
        {
            var bg = Ui.Panel(layer, "Toast", Tokens.RadiusM, raycast: false);
            var rt = bg.rectTransform;
            UxId.Tag(bg.gameObject, "toast");
            string glyph = kind == ToastKind.Error ? "!" : kind == ToastKind.Success ? "✓" : "i";
            Color accent = kind == ToastKind.Error ? Tokens.DangerText : kind == ToastKind.Success ? Tokens.SuccessText : Tokens.Info;
            var icon = Ui.Text(rt, "Icon", glyph, Tokens.TypeLabel, accent, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Place(icon.rectTransform, Ui.MiddleLeft, new Vector2(12, 0), new Vector2(24, 24));
            var t = Ui.Text(rt, "Text", text, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            // Rộng theo chữ trong khoảng 240–640 dp; tối đa 2 dòng (C-17).
            float width = Mathf.Clamp(t.preferredWidth + 64, 240, 640);
            int lines = Mathf.Clamp(Mathf.CeilToInt(t.preferredWidth / (width - 60)), 1, 2);
            float height = Mathf.Max(48, lines * t.fontSize * 1.35f + 16);
            Ui.Place(rt, Ui.TopCenter, new Vector2(0, -Tokens.HudMargin), new Vector2(width, height));
            Ui.Stretch(t.rectTransform, 44, 16, 8, 8);
            return bg.gameObject;
        }
    }

    /// <summary>C-19 banner mạng ở L5: không chặn chạm; mất mạng (vàng), đã kết nối (xanh lục 2 giây).</summary>
    public sealed class NetworkBanner : MonoBehaviour
    {
        Image _bg;
        Text _text;
        bool _online = true;
        Coroutine _hide;

        public static NetworkBanner Create(RectTransform layer)
        {
            var safe = Ui.Node("BannerSafe", layer);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var bg = Ui.Image(safe, "Banner", Tokens.Warning, Tokens.RadiusS);
            Ui.Place(bg.rectTransform, Ui.TopCenter, new Vector2(0, -64), new Vector2(360, 40));
            UxId.Tag(bg.gameObject, "island.banner");
            var b = bg.gameObject.AddComponent<NetworkBanner>();
            b._bg = bg;
            b._text = Ui.Text(bg.rectTransform, "Text", "", Tokens.TypeBody, Tokens.TextOnBrand, TextAnchor.MiddleCenter);
            Ui.Stretch(b._text.rectTransform, 12, 12, 0, 0);
            bg.gameObject.SetActive(false);
            return b;
        }

        bool _syncing;

        /// <summary>Vàng "Mất kết nối…" → xanh dương "Đang đồng bộ…" (khóa ghi) → xanh lá "Đã kết nối" 2 giây (UX04 F-16).</summary>
        public void Set(bool online, bool syncing)
        {
            if (online == _online && syncing == _syncing) return;
            bool wasOnline = _online;
            _online = online;
            _syncing = syncing;
            if (_hide != null) StopCoroutine(_hide);
            gameObject.SetActive(true);
            if (!online)
            {
                _bg.color = Tokens.Warning;
                _text.color = Tokens.TextOnBrand;
                _text.text = Loc.Get("ui.banner.offline");
            }
            else if (syncing)
            {
                _bg.color = Tokens.Info;
                _text.color = Tokens.TextOnBrand;
                _text.text = Loc.Get("ui.banner.syncing");
            }
            else if (!wasOnline || _bg.color == Tokens.Info)
            {
                _bg.color = Tokens.SuccessBg;
                _text.color = Tokens.TextPrimary;
                _text.text = Loc.Get("ui.banner.online");
                _hide = StartCoroutine(HideAfter(2f));
            }
            else gameObject.SetActive(false);
        }

        IEnumerator HideAfter(float s)
        {
            yield return new WaitForSecondsRealtime(s);
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Giữ chỗ cho L0 (cảnh đảo 3D). Chỉ là nền biển và một hòn đảo phẳng để thấy HUD trên cảnh;
    /// cảnh thật (camera, lưới, rồng) dựng ở Features/Island.
    /// </summary>
    /// <summary>
    /// Lớp L0 trên Canvas: chỉ còn phủ màu đêm (không nhận chạm). Cảnh đảo là 3D (<c>IslandWorld</c>), chạm cảnh
    /// do camera đảo bắt. Trả về nút chứa lớp UI bám cảnh (nhãn, bong bóng), nằm dưới lớp phủ đêm.
    /// </summary>
    public static class SceneBackdrop
    {
        public static RectTransform Build(RectTransform layer)
        {
            var overlay = Ui.Node("SceneOverlay", layer);
            Ui.Stretch(overlay);
            var night = Ui.Image(layer, "NightTint", Tokens.Pal("night", "#0B1A2A", 0f));
            Ui.Stretch(night.rectTransform);
            night.raycastTarget = false;
            night.gameObject.AddComponent<NightTint>();
            return overlay;
        }
    }

    /// <summary>Phủ màu đêm lên cảnh giữ chỗ theo NightBorder.Level để kiểm viền panel trên nền tối.</summary>
    public sealed class NightTint : MonoBehaviour
    {
        Image _img;
        void Awake() => _img = GetComponent<Image>();
        void LateUpdate()
        {
            var c = _img.color;
            // Cảnh 3D đã tối theo ánh sáng ngày đêm; lớp phủ chỉ thêm chút sắc xanh cho UI bám cảnh.
            c.a = 0.18f * NightBorder.Level;
            _img.color = c;
        }
    }

    /// <summary>resource_ledger (K6 nhỏ neo dưới thanh tài nguyên): số đầy đủ có dấu chấm nghìn.</summary>
    public static class ResourceLedger
    {
        public static DialogSpec Spec(GameContext ctx) => new DialogSpec
        {
            Id = "resource_ledger",
            Title = Loc.Get("ui.ledger.title"),
            AnchorTopRight = true,
            // UX09 §1.1: một dòng "Ngưỡng bảo vệ xem ở Kho" + Tới Kho; không có sản lượng/giờ hay biểu đồ.
            PrimaryLabel = Loc.Get("ui.ledger.to_storage"),
            OnPrimary = () => ctx.Root.Open(DeepLink.IslandFocus("building", Domain.State.BuildingCatalog.Warehouse)),
            BuildBody = (body, c) =>
            {
                foreach (var row in Domain.Presenters.IslandPresenter.Ledger(c.State, Loc.Current, c.Rules))
                {
                    var r = Ui.Node("Row_" + row.ResourceId, body);
                    Ui.Row(r, Tokens.Space2);
                    Ui.Size(r, null, 32);
                    UxId.Tag(r.gameObject, row.UxId);
                    var icon = ResourceIcon.Create(r, row.ResourceId, 24);
                    Ui.Size(icon, 24, 24);
                    var name = Ui.Text(r, "Name", row.NameText, Tokens.TypeBody, Tokens.TextSecondary);
                    Ui.Size(name, null, null, 1);
                    var amount = Ui.Text(r, "Amount", row.AmountText, Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight);
                    Ui.Size(amount, null, null, 0);
                }
                var hint = Ui.Text(body, "ProtectHint", Loc.Get("ui.ledger.protect_hint"), Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
                UxId.Tag(hint.gameObject, "ledger.protect_hint");
                Ui.Size(hint, null, 20);
            },
        };
    }

    /// <summary>Biểu tượng tài nguyên tạm: hình khác nhau theo ART_BIBLE §4 (tròn, thoi…) vẽ bằng sprite chung.</summary>
    public static class ResourceIcon
    {
        static readonly Dictionary<string, (string hex, float radius, float rot)> Shapes = new Dictionary<string, (string, float, float)>
        {
            { "gold", ("#F2C94C", 64, 0) },      // đồng xu tròn
            { "food", ("#E07A5F", 8, 0) },       // miếng thịt
            { "wood", ("#A0703F", 4, 0) },       // khúc gỗ
            { "stone", ("#9AA5AE", 2, 0) },      // khối đá góc cạnh
            { "crystal", ("#B48CFF", 2, 45) },   // lăng trụ
            { "diamond", ("#5BB8F5", 3, 45) },   // hình thoi cắt mặt
        };

        public static RectTransform Create(Transform parent, string id, float size)
        {
            var holder = Ui.Node("Icon_" + id, parent);
            holder.sizeDelta = new Vector2(size, size);
            // Icon từ skin (đã duyệt) thay hình khối tạm.
            if (Skin.Sprite("icon.res." + id) != null)
            {
                var art = Ui.Image(holder, "Art", Color.white);
                Ui.Stretch(art.rectTransform);
                Skin.Apply(art, "icon.res." + id);
                return holder;
            }
            if (Skin.ShowSlotNames) SlotLabel.Attach(holder, "icon.res." + id);
            var s = Shapes.TryGetValue(id, out var v) ? v : ("#FFFFFF", 4, 0);
            var img = Ui.Image(holder, "Shape", Tokens.Pal("res." + id, s.Item1), s.Item2);
            float inner = s.Item3 != 0 ? size * 0.7f : size * 0.85f;
            Ui.Place(img.rectTransform, Ui.Center, Vector2.zero, new Vector2(inner, id == "wood" ? inner * 0.6f : inner));
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, s.Item3);
            return holder;
        }
    }
}
