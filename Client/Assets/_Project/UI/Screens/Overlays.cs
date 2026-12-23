using System;
using System.Collections;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Core.Navigation;
using Dravio.Domain.Presenters;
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
        /// <summary>Thứ tự trong hàng đợi (DialogPriority); không chen ngang hộp đang hiện.</summary>
        public int Priority = Dravio.Core.Navigation.DialogPriority.Action;
        /// <summary>Hộp neo dưới thanh tài nguyên thay vì giữa màn (resource_ledger).</summary>
        public bool AnchorTopRight;
        /// <summary>Bề rộng hộp giữa màn (dp).</summary>
        public float Width = 320;
        /// <summary>Thân tùy biến; gọi lại khi kho đổi để số luôn đúng.</summary>
        public Action<RectTransform, GameContext> BuildBody;
        /// <summary>
        /// Hàng nút tùy biến ghim dưới thân (thân cuộn, nút luôn thấy), dồn về bên phải. Chữ phóng to thì nằm cuối thân
        /// để không ăn hết chiều cao hộp. Dùng thay PrimaryLabel/SecondaryLabel khi có hơn hai nút.
        /// </summary>
        public Action<RectTransform, GameContext> BuildFooter;
        /// <summary>Hàng nút của <see cref="BuildFooter"/> chia cột bằng nhau và luôn ghim đáy hộp, kể cả khi chữ phóng to.</summary>
        public bool EvenFooter;
        /// <summary>Nút phụ ở góc phải hàng tiêu đề, dùng khi hộp không có nút ×.</summary>
        public Action<RectTransform, GameContext> BuildHead;
        /// <summary>Lề và khe dọc hẹp hơn, chừa chiều cao cho thân nhiều số liệu.</summary>
        public bool Compact;
        /// <summary>
        /// Cảnh toàn màn tự dựng thay cho hộp (khoảnh khắc nở trứng): vẫn xếp hàng, chặn chạm và nhận Back như mọi hộp L4,
        /// nhưng không có khung và không dựng lại khi kho đổi.
        /// </summary>
        public Action<RectTransform, GameContext> BuildStage;
        /// <summary>Back của máy: trả true nếu cảnh đã tự xử lý (tua nhanh), false thì đóng như thường.</summary>
        public Func<bool> OnBack;
    }

    public sealed class DialogView : MonoBehaviour
    {
        DialogSpec _spec;
        RectTransform _body;
        RectTransform _safe, _panel, _head, _viewport, _content, _actions, _footer, _tools;
        Text _title;
        UiButton _close, _primary, _secondary;
        Vector2 _layoutSize;

        public static DialogView Create(RectTransform layer, DialogSpec spec, UiRoot root, GameContext ctx)
        {
            var host = Ui.Node("Dialog_" + spec.Id, layer);
            Ui.Stretch(host);
            var view = host.gameObject.AddComponent<DialogView>();
            view._spec = spec;
            if (spec.BuildStage != null)
            {
                spec.BuildStage(host, ctx);
                return view;
            }

            // Nền mờ 55% chặn chạm lớp dưới; chạm nền = đóng nếu hộp cho phép.
            var scrim = Ui.Image(host, "Scrim", Tokens.BgScrim, 0, raycast: true);
            Ui.Stretch(scrim.rectTransform);
            var scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() => { if (spec.Closable && !spec.PrimaryDanger) root.CloseDialog(spec); });

            var safe = Ui.Node("Safe", host);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            view._safe = safe;

            var panel = Ui.Panel(safe, "Box", Tokens.RadiusL);
            var prt = panel.rectTransform;
            view._panel = prt;
            if (spec.AnchorTopRight)
                Ui.Place(prt, Ui.TopRight, new Vector2(-Tokens.HudMargin, -64), new Vector2(256, 10));
            else
                Ui.Place(prt, Ui.Center, Vector2.zero, new Vector2(spec.Width, 10));
            UxId.Tag(panel.gameObject, spec.Id);
            // Viền gỗ mảnh cho hộp thoại, cùng chất liệu với cửa sổ màn con.
            Ui.Ring(prt, "WoodRim", Tokens.FrameWood, Tokens.RadiusL, 3);
            var head = Ui.Node("Head", prt);
            view._head = head;
            var title = Ui.Text(head, "Title", spec.Title, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            view._title = title;
            if (spec.Closable)
            {
                var close = Ui.Button(head, ButtonKind.Icon, "×", spec.Id + ".close");
                view._close = close;
                Ui.Size(close, 48, 48);
                close.Clicked += () => root.CloseDialog(spec);
            }

            if (spec.BuildHead != null)
            {
                view._tools = Ui.Node("Tools", head);
                Ui.WrapRow(view._tools, Tokens.TouchGap).alignEnd = true;
            }

            view._viewport = Ui.Node("Details", prt);
            view._content = Ui.ScrollV(view._viewport, Tokens.Space2, out _);
            if (!string.IsNullOrEmpty(spec.Body))
                Ui.Text(view._content, "Body", spec.Body, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);

            if (spec.BuildBody != null)
            {
                view._body = Ui.Node("Custom", view._content);
                Ui.Column(view._body, Tokens.Space1);
            }

            if (spec.PrimaryLabel != null || spec.SecondaryLabel != null)
            {
                var row = Ui.Node("Actions", prt);
                view._actions = row;
                if (spec.SecondaryLabel != null)
                {
                    var b = Ui.Button(row, ButtonKind.Secondary, spec.SecondaryLabel, spec.Id + ".secondary");
                    view._secondary = b;
                    b.Clicked += () =>
                    {
                        if (root.CloseDialog(spec)) spec.OnSecondary?.Invoke();
                    };
                }
                if (spec.PrimaryLabel != null)
                {
                    var b = Ui.Button(row, ButtonKind.Primary, spec.PrimaryLabel, spec.Id + ".primary");
                    view._primary = b;
                    if (spec.PrimaryDanger) b.SetDanger(true);
                    b.Clicked += () =>
                    {
                        if (root.CloseDialog(spec)) spec.OnPrimary?.Invoke();
                    };
                }
            }
            if (spec.BuildFooter != null && (spec.EvenFooter || BottomCard.Beside))
            {
                view._footer = Ui.Node("Footer", prt);
                if (spec.EvenFooter) Ui.Row(view._footer, Tokens.TouchGap);
                else Ui.WrapRow(view._footer, Tokens.TouchGap).alignEnd = true;
            }
            view.Refresh(ctx);
            return view;
        }

        public void Refresh(GameContext ctx)
        {
            if (_spec.BuildStage != null) return;
            if (_body != null && _spec.BuildBody != null)
            {
                Clear(_body);
                _spec.BuildBody(_body, ctx);
                if (_footer == null && _spec.BuildFooter != null)
                {
                    var actions = Ui.Node("Actions", _body);
                    Ui.WrapRow(actions, Tokens.TouchGap);
                    _spec.BuildFooter(actions, ctx);
                }
            }
            if (_tools != null)
            {
                Clear(_tools);
                _spec.BuildHead(_tools, ctx);
            }
            if (_footer != null)
            {
                Clear(_footer);
                _spec.BuildFooter(_footer, ctx);
            }
            Layout();
        }

        static void Clear(RectTransform host)
        {
            for (int i = host.childCount - 1; i >= 0; i--)
            {
                var child = host.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        void LateUpdate()
        {
            if (_safe != null && _safe.rect.size != _layoutSize) Layout();
            Pop();
        }

        // GAME_FEEL_SPECS §4: hộp mở phóng .92 → 1 trong 180 ms (EaseOutBack). Chỉ đổi scale hiển thị,
        // không khóa input, bỏ qua khi giảm chuyển động.
        public const float PopSeconds = 0.18f, PopFrom = 0.92f;
        float _pop;

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        void Pop()
        {
            if (_panel == null || _pop >= PopSeconds) return;
            _pop = DisplaySettings.ReducedMotion ? PopSeconds : _pop + Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_pop / PopSeconds);
            _panel.localScale = Vector3.one * Mathf.LerpUnclamped(PopFrom, 1f, EaseOutBack(k));
        }

        void Layout()
        {
            _layoutSize = _safe.rect.size;
            float safeWidth = _safe.rect.width > 0 ? _safe.rect.width : Tokens.CanvasDp.x;
            float safeHeight = _safe.rect.height > 0 ? _safe.rect.height : Tokens.CanvasDp.y;
            float requestedWidth = _spec.AnchorTopRight ? Mathf.Max(256, Mathf.Min(480, 256 * DisplaySettings.TextScale)) : _spec.Width;
            float width = Mathf.Max(1, Mathf.Min(requestedWidth, safeWidth - 2 * Tokens.HudMargin));
            float pad = _spec.Compact ? 12 : 16, gap = _spec.Compact ? Tokens.Space1 : Tokens.Space2;
            float innerWidth = Mathf.Max(1, width - 2 * pad);
            float closeWidth = _close != null ? Mathf.Max(Tokens.TouchMin, _close.Label.preferredWidth + 24) : 0;
            float titleWidth = Mathf.Max(1, innerWidth - (closeWidth > 0 ? closeWidth + Tokens.Space2 : 0));
            float toolsHeight = 0;
            if (_tools != null)
            {
                Ui.Place(_tools, Ui.TopRight, Vector2.zero, new Vector2(innerWidth * 0.7f, 1));
                LayoutRebuilder.ForceRebuildLayoutImmediate(_tools);
                float toolsWidth = Mathf.Min(innerWidth * 0.7f, LayoutUtility.GetPreferredWidth(_tools));
                toolsHeight = LayoutUtility.GetPreferredHeight(_tools);
                _tools.sizeDelta = new Vector2(toolsWidth, toolsHeight);
                titleWidth = Mathf.Max(1, titleWidth - toolsWidth - Tokens.Space2);
            }
            float headerHeight = Mathf.Max(toolsHeight, Ui.TextHeight(_title, titleWidth, Tokens.TouchMin));
            Ui.Place(_title.rectTransform, Ui.TopLeft, Vector2.zero, new Vector2(titleWidth, headerHeight));
            if (_close != null)
            {
                var rt = (RectTransform)_close.transform;
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, closeWidth);
                headerHeight = Mathf.Max(headerHeight, _close.preferredHeight);
                Ui.Place(rt, Ui.TopRight, Vector2.zero, new Vector2(closeWidth, _close.preferredHeight));
            }
            float primaryWidth = _primary != null ? Mathf.Min(innerWidth, Mathf.Max(120, _primary.Label.preferredWidth + 24)) : 0;
            float secondaryWidth = _secondary != null ? Mathf.Min(innerWidth, Mathf.Max(96, _secondary.Label.preferredWidth + 24)) : 0;
            bool stack = _primary != null && _secondary != null && primaryWidth + secondaryWidth + Tokens.TouchGap > innerWidth;
            if (stack) primaryWidth = secondaryWidth = innerWidth;
            if (_primary != null) ((RectTransform)_primary.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, primaryWidth);
            if (_secondary != null) ((RectTransform)_secondary.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, secondaryWidth);
            float primaryHeight = _primary != null ? _primary.preferredHeight : 0;
            float secondaryHeight = _secondary != null ? _secondary.preferredHeight : 0;
            float actionsHeight = stack ? primaryHeight + Tokens.TouchGap + secondaryHeight : Mathf.Max(primaryHeight, secondaryHeight);

            // Establish the real constrained width before measuring wrapped/custom
            // body content. Only the body scrolls; close and explicit actions stay visible.
            _panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            if (_footer != null)
            {
                Ui.Place(_footer, Ui.BottomLeft, new Vector2(pad, pad), new Vector2(innerWidth, 1));
                LayoutRebuilder.ForceRebuildLayoutImmediate(_footer);
                actionsHeight = LayoutUtility.GetPreferredHeight(_footer);
                _footer.sizeDelta = new Vector2(innerWidth, actionsHeight);
            }
            _viewport.gameObject.SetActive(true);
            Ui.Place(_viewport, Ui.TopLeft, new Vector2(pad, -pad - headerHeight - gap), new Vector2(innerWidth, 1));
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            float bodyHeight = LayoutUtility.GetPreferredHeight(_content);
            float fixedHeight = 2 * pad + headerHeight + (bodyHeight > 0 ? gap : 0) + (actionsHeight > 0 ? gap + actionsHeight : 0);
            float availableHeight = Mathf.Max(1, safeHeight - (_spec.AnchorTopRight ? 64 : Tokens.HudMargin) - Tokens.HudMargin);
            float viewportHeight = Mathf.Min(bodyHeight, Mathf.Max(0, availableHeight - fixedHeight));
            float height = fixedHeight + viewportHeight;
            if (_spec.AnchorTopRight)
                Ui.Place(_panel, Ui.TopRight, new Vector2(-Tokens.HudMargin, -64), new Vector2(width, height));
            else
                Ui.Place(_panel, Ui.Center, Vector2.zero, new Vector2(width, height));
            Ui.Place(_head, Ui.TopLeft, new Vector2(pad, -pad), new Vector2(innerWidth, headerHeight));
            Ui.Place(_viewport, Ui.TopLeft, new Vector2(pad, -pad - headerHeight - gap), new Vector2(innerWidth, viewportHeight));
            _viewport.gameObject.SetActive(bodyHeight > 0);
            if (_actions != null) Ui.Place(_actions, Ui.BottomLeft, new Vector2(pad, pad), new Vector2(innerWidth, actionsHeight));
            if (_primary != null)
                Ui.Place((RectTransform)_primary.transform, Ui.BottomRight, Vector2.zero, new Vector2(primaryWidth, primaryHeight));
            if (_secondary != null)
                Ui.Place((RectTransform)_secondary.transform, Ui.BottomLeft, new Vector2(0, stack ? primaryHeight + Tokens.TouchGap : 0),
                    new Vector2(secondaryWidth, secondaryHeight));
        }
    }

    /// <summary>C-17 toast: neo trên giữa, rộng theo vùng an toàn tới 640 dp; chiều cao theo chữ ở cỡ đã chọn.</summary>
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
            float iconWidth = Mathf.Max(24, icon.preferredWidth);
            Ui.Place(icon.rectTransform, Ui.MiddleLeft, new Vector2(12, 0), new Vector2(iconWidth, Ui.TextHeight(icon, iconWidth, 24)));
            var t = Ui.Text(rt, "Text", text, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            float available = layer.rect.width > 0 ? layer.rect.width : Tokens.CanvasDp.x;
            float left = 12 + iconWidth + 8;
            float width = Mathf.Min(Mathf.Clamp(t.preferredWidth + left + 16, 240, 640), Mathf.Max(1, available - 2 * Tokens.HudMargin));
            float height = Mathf.Max(48, Ui.TextHeight(t, width - left - 16) + 16);
            Ui.Place(rt, Ui.TopCenter, new Vector2(0, -Tokens.HudMargin), new Vector2(width, height));
            Ui.Stretch(t.rectTransform, left, 16, 8, 8);
            return bg.gameObject;
        }
    }

    /// <summary>
    /// C-19 banner mạng ở L5: không chặn chạm; mất mạng (vàng), đã kết nối (xanh lục 2 giây). Mất mạng chia tầng
    /// (<see cref="SystemPresenter.Cue"/>): dưới 3 giây chỉ có chấm xoay nhỏ ở góc phải, 3–30 giây mới hiện dải vàng,
    /// từ 30 giây là màn offline_full. Chập chờn 0,5 giây trên 4G không làm cả màn nhấp nháy.
    /// </summary>
    public sealed class NetworkBanner : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        Image _bg;
        Text _text;
        GameObject _corner;
        Text _cornerText;
        bool _online = true;
        float _offlineAt = -1;
        bool _barShown;
        // Back online after a blip nobody saw: the follow-up sync also stays in the corner.
        bool _quiet;
        int _dots;
        Coroutine _hide;
        bool _suppressed;

        /// <summary>Chạm dải khi đang mất mạng: mở lại popup.</summary>
        public event Action Tapped;

        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e)
        {
            if (!_online) Tapped?.Invoke();
        }

        /// <summary>Popup mạng đang hiện thì dải và chấm góc ẩn, không báo cùng một việc hai lần.</summary>
        public bool Suppressed
        {
            set
            {
                if (_suppressed == value) return;
                _suppressed = value;
                if (_online) return;
                _barShown |= value; // người chơi đã thấy popup nên khi có mạng lại vẫn báo "Đã kết nối"
                ApplyOffline();
            }
        }

        public static NetworkBanner Create(RectTransform layer)
        {
            var safe = Ui.Node("BannerSafe", layer);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            // Dải mảnh 28 dp sát mép trên, rộng theo chữ: không rơi giữa màn che tab hay nội dung.
            var bg = Ui.Image(safe, "Banner", Tokens.Warning, 14);
            // Dải mảnh nhưng vùng chạm cao 48 dp.
            bg.raycastPadding = new Vector4(0, -20, 0, 0);
            Ui.Place(bg.rectTransform, Ui.TopCenter, new Vector2(0, -2), new Vector2(200, 28));
            UxId.Tag(bg.gameObject, "island.banner");
            var b = bg.gameObject.AddComponent<NetworkBanner>();
            b._bg = bg;
            b._text = Ui.Text(bg.rectTransform, "Text", "", Tokens.TypeCaption, Tokens.TextOnBrand, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            Ui.Stretch(b._text.rectTransform, 12, 12, 2, 2);
            bg.gameObject.SetActive(false);

            var corner = Ui.Image(safe, "NetCue", Tokens.BgPanel, Tokens.RadiusPill);
            Ui.Place(corner.rectTransform, Ui.TopRight, new Vector2(-Tokens.HudMargin, -(Tokens.TopBarHeight + Tokens.Space2)), new Vector2(44, 24));
            UxId.Tag(corner.gameObject, "island.net_cue");
            b._cornerText = Ui.Text(corner.rectTransform, "Dots", "•", Tokens.TypeCaption, Tokens.Warning, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(b._cornerText.rectTransform);
            b._corner = corner.gameObject;
            b._corner.SetActive(false);
            return b;
        }

        /// <summary>Gọi mỗi giây (UiRoot): chuyển tầng chỉ báo khi mất mạng kéo dài.</summary>
        public void Tick()
        {
            if (_online || _offlineAt < 0) return;
            ApplyOffline();
        }

        void ApplyOffline()
        {
            long away = (long)(Time.unscaledTime - _offlineAt);
            var cue = SystemPresenter.Cue(false, false, 0, away);
            // Quá 30 giây mà popup đã được đóng thì dải vẫn giữ trạng thái mất mạng.
            bool bar = !_suppressed && cue != ConnectionCue.Spinner;
            if (_corner != null)
            {
                _corner.SetActive(!_suppressed && cue == ConnectionCue.Spinner);
                _dots = _dots % 3 + 1;
                _cornerText.text = new string('•', _dots);
            }
            if (bar == gameObject.activeSelf) return;
            gameObject.SetActive(bar);
            if (!bar) return;
            _barShown = true;
            Layout();
        }

        bool _syncing;

        /// <summary>Vàng "Mất kết nối…" → xanh dương "Đang đồng bộ…" (khóa ghi) → xanh lá "Đã kết nối" 2 giây (UX04 F-16).</summary>
        public void Set(bool online, bool syncing)
        {
            if (online == _online && syncing == _syncing) return;
            bool wasOnline = _online;
            _online = online;
            _syncing = syncing;
            _bg.raycastTarget = !online; // chỉ nhận chạm khi mất mạng, không chắn HUD lúc báo đã kết nối
            if (_hide != null) StopCoroutine(_hide);
            bool announced = _barShown;
            if (online)
            {
                if (!wasOnline) _quiet = !announced;
                _offlineAt = -1;
                _barShown = false;
                if (_corner != null) _corner.SetActive(false);
            }
            if (online && _quiet)
            {
                if (!syncing) _quiet = false;
                if (_corner != null) _corner.SetActive(syncing);
                gameObject.SetActive(false);
                return;
            }
            gameObject.SetActive(true);
            if (!online)
            {
                _bg.color = Tokens.Warning;
                _text.color = Tokens.On(Tokens.Warning, Tokens.TextOnBrand);
                _text.text = Loc.Get("ui.banner.offline");
                if (_offlineAt < 0) _offlineAt = Time.unscaledTime;
                _quiet = false;
                gameObject.SetActive(false);
                ApplyOffline();
                return;
            }
            else if (syncing)
            {
                _bg.color = Tokens.Info;
                _text.color = Tokens.On(Tokens.Info, Tokens.TextOnBrand);
                _text.text = Loc.Get("ui.banner.syncing");
            }
            else if (!wasOnline || _bg.color == Tokens.Info)
            {
                _bg.color = Tokens.SuccessBg;
                _text.color = Tokens.On(Tokens.SuccessBg, Tokens.TextPrimary);
                _text.text = Loc.Get("ui.banner.online");
                _hide = StartCoroutine(HideAfter(2f));
            }
            else gameObject.SetActive(false);
            Layout();
        }

        void Layout()
        {
            var parent = (RectTransform)transform.parent;
            float available = parent.rect.width > 0 ? parent.rect.width : Tokens.CanvasDp.x;
            float width = Mathf.Min(Mathf.Ceil(_text.preferredWidth) + 28, Mathf.Max(1, available - 2 * Tokens.HudMargin));
            Ui.Place(_bg.rectTransform, Ui.TopCenter, new Vector2(0, -2), new Vector2(width, Mathf.Max(28, Ui.TextHeight(_text, width - 24) + 4)));
        }

        void OnRectTransformDimensionsChange()
        {
            if (_text != null) Layout();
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
                    // Một hàng ngang: icon · tên · số. Số không xuống dòng, tên nhường chỗ trước.
                    Ui.Row(r, Tokens.Space2);
                    Ui.Size(r, null, 32);
                    UxId.Tag(r.gameObject, row.UxId);
                    var icon = ResourceIcon.Create(r, row.ResourceId, 24);
                    Ui.Size(icon, 24, 24);
                    var name = Ui.Text(r, "Name", row.NameText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                    Ui.Size(name, 48, null, 1);
                    var amount = Ui.Text(r, "Amount", row.AmountText, Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight);
                    Ui.Size(amount, Mathf.Ceil(amount.preferredWidth));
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
                art.preserveAspect = true;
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

    /// <summary>
    /// Huy hiệu tròn có khối cho thưởng không phải tài nguyên (XP, sách, tăng tốc, trứng…): vành đồng nâu, mặt vàng kem,
    /// bóng ấm và biểu tượng vẽ, cùng cỡ với đồng xu tài nguyên. Thay ô chữ "XP", "S".
    /// </summary>
    public static class RewardBadge
    {
        public static RectTransform Create(Transform parent, string category, float size, bool dim)
        {
            Color rimColor = dim ? Tokens.TextTertiary : Tokens.BrandPrimary;
            var rim = Ui.Image(parent, "RewardBadge", rimColor);
            rim.sprite = SpriteFactory.Circle();
            rim.type = Image.Type.Simple;
            rim.rectTransform.sizeDelta = new Vector2(size, size);
            Ui.LiftShadow(rim);
            var face = Ui.Image(rim.rectTransform, "Face", dim ? Tokens.BgRaised : Skin.Palette("color.selected", Tokens.BgRaised));
            face.sprite = SpriteFactory.Circle();
            face.type = Image.Type.Simple;
            float edge = Mathf.Max(1.5f, size * 0.08f);
            Ui.Stretch(face.rectTransform, edge, edge, edge, edge);
            var glyph = Ui.Image(face.rectTransform, "Glyph", rimColor);
            glyph.sprite = SpriteFactory.ItemIcon(category);
            glyph.preserveAspect = true;
            float pad = size * 0.12f;
            Ui.Stretch(glyph.rectTransform, pad, pad, pad, pad);
            return rim.rectTransform;
        }
    }
}
