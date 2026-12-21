using System;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Shared island chrome. It only renders a supplied HUD view-model and emits navigation;
    /// state, commands, clocks, tutorial cards and job ownership stay with its caller.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SharedIslandHud : MonoBehaviour
    {
        Image _xpFill, _leaderArt;
        Text _level;
        Text _leaderName;
        RectTransform _levelChip;
        Button _avatarButton;

        sealed class ResourceView
        {
            public RectTransform Root;
            public Text Amount;
            public Button Button;
        }

        readonly Dictionary<string, ResourceView> _res = new Dictionary<string, ResourceView>();
        readonly HashSet<string> _seenResources = new HashSet<string>();
        readonly List<string> _resourceOrder = new List<string>();
        readonly List<RectTransform> _ownedNodes = new List<RectTransform>();
        readonly List<CanvasGroup> _groups = new List<CanvasGroup>();
        RectTransform _resRow;
        RectTransform _avatar, _mainRow, _goals, _side, _sideContent;
        readonly List<float> _resWidths = new List<float>();
        Action<string> _navigate;
        bool _detailFocus, _interactable = true;
        float _reservedLeftWidth, _textScale;
        bool _highContrast, _slotNames;
        object _skinManifest;
        Vector2 _layoutSize;

        /// <summary>Distance from the host's top to the clear area below avatar, wallet and goal row.</summary>
        public float TopInset { get; private set; }

        /// <summary>Hàng mục tiêu (Nhiệm vụ · Việc cần làm) dưới chân dung: khoảng cách từ đỉnh host tới hàng.</summary>
        public float GoalsTop { get; private set; }

        /// <summary>Mép trái mà người gọi có thể đặt tiếp phần tử của nhóm mục tiêu (vd. chip Hành trình) trên cùng hàng.</summary>
        public float GoalsRight { get; private set; }

        /// <summary>Mép phải khung tài nguyên và chiều cao một hàng của nó (để người gọi đặt chỉ báo trạng thái kế bên).</summary>
        public float ResourcesRight { get; private set; }
        public float ResourceRowHeight { get; private set; }

        /// <summary>Bề ngang người gọi cần giữ bên phải khung tài nguyên (vd. chỉ báo thợ xây). Đặt trước Reflow.</summary>
        public float TopReserve { get; set; }

        /// <summary>
        /// Attach to the caller's safe-area host. Owned visual nodes are direct children;
        /// panels, scene input and overlays remain owned by the caller.
        /// </summary>
        public static SharedIslandHud Create(RectTransform host, Action<string> navigate)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var view = host.gameObject.AddComponent<SharedIslandHud>();
            view._navigate = navigate;
            view.Build();
            view.Bind(null);
            return view;
        }

        void Build()
        {
            var root = (RectTransform)transform;
            BuildAvatar(root);
            BuildGoals(root);
            BuildResources(root);
            BuildSide(root);
            BuildMain(root);
            _textScale = DisplaySettings.TextScale;
            _highContrast = DisplaySettings.HighContrast;
            _slotNames = Skin.ShowSlotNames;
            _skinManifest = Skin.Manifest;
        }

        RectTransform Own(RectTransform node)
        {
            _ownedNodes.Add(node);
            var group = node.gameObject.AddComponent<CanvasGroup>();
            group.interactable = _interactable;
            group.blocksRaycasts = _interactable;
            _groups.Add(group);
            return node;
        }

        void RefreshStyle()
        {
            if (_textScale == DisplaySettings.TextScale && _highContrast == DisplaySettings.HighContrast &&
                _slotNames == Skin.ShowSlotNames && ReferenceEquals(_skinManifest, Skin.Manifest)) return;
            // Rebuild only this renderer's children. Never remove the caller's dock,
            // current form or confirmation, even when they share the same host.
            for (int i = _flights.Count - 1; i >= 0; i--) RemoveFlight(i);
            foreach (var node in _ownedNodes)
                if (node != null)
                {
                    node.gameObject.SetActive(false);
                    node.name += "_Retired";
                    Destroy(node.gameObject);
                }
            _ownedNodes.Clear();
            _groups.Clear();
            _res.Clear();
            _resourceOrder.Clear();
            _strips.Clear();
            _resWidths.Clear();
            _buttons.Clear();
            _balances.Clear();
            Build();
        }

        public void Bind(IslandHudVM vm)
        {
            RefreshStyle();
            _vm = vm;
            bool hasLeader = vm != null && (!string.IsNullOrEmpty(vm.LeaderName) || !string.IsNullOrEmpty(vm.LevelText) ||
                !string.IsNullOrEmpty(vm.AvatarTarget) || vm.HasXp);
            _avatar.gameObject.SetActive(hasLeader && !vm.TutorialMode);
            string model = vm?.LeaderTemplate;
            _leaderArt.sprite = model == "f" || model == "m" ? Skin.Sprite("portrait.leader." + model) : null;
            _leaderArt.gameObject.SetActive(_leaderArt.sprite != null);
            _leaderName.gameObject.SetActive(_leaderArt.sprite == null);
            _leaderName.text = string.IsNullOrEmpty(vm?.LeaderName) ? "?" : vm.LeaderName.Substring(0, 1);
            _level.text = vm?.LevelText ?? "";
            _levelChip.gameObject.SetActive(!string.IsNullOrEmpty(vm?.LevelText));
            _xpFill.gameObject.SetActive(vm != null && vm.HasXp);
            _xpFill.fillAmount = vm != null && vm.HasXp ? Mathf.Clamp01(vm.Xp01) : 0;

            _seenResources.Clear();
            _resourceOrder.Clear();
            if (vm != null)
                foreach (var chip in vm.Resources)
                {
                    if (chip == null || string.IsNullOrEmpty(chip.ResourceId) || !_seenResources.Add(chip.ResourceId)) continue;
                    if (!_res.TryGetValue(chip.ResourceId, out var resource)) resource = ResourceChip(chip.ResourceId);
                    bool wasVisible = resource.Root.gameObject.activeInHierarchy;
                    resource.Root.gameObject.SetActive(true);
                    BindBalance(chip, resource.Amount, wasVisible);
                    int index = _strips.Count + _resourceOrder.Count;
                    if (resource.Root.GetSiblingIndex() != index) resource.Root.SetSiblingIndex(index);
                    _resourceOrder.Add(chip.ResourceId);
                }
            foreach (var resource in _res)
                if (!_seenResources.Contains(resource.Key))
                {
                    resource.Value.Root.gameObject.SetActive(false);
                    _balances.Remove(resource.Key);
                }
            for (int i = _flights.Count - 1; i >= 0; i--)
                if (_flights[i].Destination == null || !_flights[i].Destination.gameObject.activeInHierarchy) RemoveFlight(i);
            _resRow.gameObject.SetActive(_resourceOrder.Count > 0);
            // Iterate existing controls as well as the new model, so removed
            // capabilities cannot leave a previous action visible or clickable.
            foreach (var pair in _buttons) ApplyButton(pair.Key, pair.Value);
            ApplyDetailFocus();
            ApplyInteraction();
            Reflow(_reservedLeftWidth);
        }

        public void SetDetailFocus(bool focused)
        {
            _detailFocus = focused;
            ApplyDetailFocus();
            Reflow(_reservedLeftWidth);
        }

        void ApplyDetailFocus()
        {
            bool shown = _vm != null && !_detailFocus;
            _mainRow.gameObject.SetActive(shown);
            // Việc cần làm cũng là lối tắt hành động: thẻ chi tiết đang mở thì ẩn như hàng nút chính.
            if (_buttons.TryGetValue("island.main.todo", out var todo))
            {
                ApplyButton("island.main.todo", todo);
                if (!shown) todo.btn.gameObject.SetActive(false);
            }
        }

        /// <summary>Block HUD navigation while a caller-owned confirmation or overlay has input.</summary>
        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            ApplyInteraction();
        }

        void ApplyInteraction()
        {
            foreach (var group in _groups)
            {
                group.interactable = _interactable;
                group.blocksRaycasts = _interactable;
            }
            _avatarButton.interactable = _interactable && !string.IsNullOrEmpty(_vm?.AvatarTarget);
            foreach (var resource in _res.Values)
                resource.Button.interactable = _interactable && !string.IsNullOrEmpty(_vm?.ResourceTarget);
        }

        // UiButton also supports direct keyboard/test invocation. Recheck the
        // actual hierarchy at dispatch instead of relying solely on raycasting.
        internal static bool AllowsNavigation(Behaviour source)
        {
            if (source == null || !source.isActiveAndEnabled) return false;
            for (var node = source.transform; node != null; node = node.parent)
            {
                bool ignoreParents = false;
                foreach (var group in node.GetComponents<CanvasGroup>())
                {
                    if (!group.enabled) continue;
                    if (!group.interactable || !group.blocksRaycasts) return false;
                    ignoreParents |= group.ignoreParentGroups;
                }
                if (ignoreParents) break;
            }
            return true;
        }

        bool CanNavigate(Behaviour source) => _interactable && isActiveAndEnabled && _vm != null && AllowsNavigation(source);

        void NavigateAvatar(Button button)
        {
            if (CanNavigate(button) && button.IsInteractable() && !string.IsNullOrEmpty(_vm.AvatarTarget))
                _navigate?.Invoke(_vm.AvatarTarget);
        }

        void NavigateResource(string id, Button button)
        {
            if (!CanNavigate(button) || !button.IsInteractable() || string.IsNullOrEmpty(_vm.ResourceTarget)) return;
            foreach (var chip in _vm.Resources)
                if (chip != null && chip.ResourceId == id) { _navigate?.Invoke(_vm.ResourceTarget); return; }
        }

        void NavigateButton(string uxId, UiButton button)
        {
            var vm = Find(uxId);
            if (CanNavigate(button) && button.Interactable && vm != null && vm.Visible && vm.Enabled && !string.IsNullOrEmpty(vm.Target))
                _navigate?.Invoke(vm.Target);
        }

        void ApplyButton(string uxId, (UiButton btn, Badge badge) pair)
        {
            var vm = Find(uxId);
            // Unknown capabilities are absent. An explicitly disabled capability
            // may remain visible when its presenter supplied a reason.
            bool visible = vm != null && vm.Visible && (vm.Enabled
                ? !string.IsNullOrEmpty(vm.Target) : !string.IsNullOrEmpty(vm.DisabledReasonText));
            pair.btn.gameObject.SetActive(visible);
            pair.badge.Set(vm?.BadgeCount ?? 0, vm != null && vm.Dot);
            if (pair.btn.Caption != null) pair.btn.Caption.text = vm?.LabelText ?? "";
            if (visible) pair.btn.SetEnabled(vm.Enabled, vm.DisabledReasonText);
            else pair.btn.SetEnabled(true); // A retained hidden control must not display an obsolete disabled reason.
        }

        // Presentation only: targets come from the confirmed HUD VM, never from predicted rewards.
        sealed class BalanceMotion
        {
            public Text Label;
            public long Current, Start, Target;
            public float Elapsed;
            public Lang Language;
        }

        sealed class HarvestFlight
        {
            public RectTransform Node, Destination;
            public CanvasGroup Group;
            public Vector2 Start;
            public float Elapsed;
        }

        readonly Dictionary<string, BalanceMotion> _balances = new Dictionary<string, BalanceMotion>();
        readonly List<RectTransform> _strips = new List<RectTransform>();
        readonly List<HarvestFlight> _flights = new List<HarvestFlight>();
        const int MaxFlights = 6;
        readonly Dictionary<string, (UiButton btn, Badge badge)> _buttons = new Dictionary<string, (UiButton, Badge)>();
        void BuildAvatar(RectTransform root)
        {
            var holder = Own(Ui.Node("Avatar", root));
            _avatar = holder;
            Ui.Place(holder, Ui.TopLeft, new Vector2(Tokens.HudMargin, -Tokens.HudMargin), new Vector2(64, 64));
            UxId.Tag(holder.gameObject, "island.hud.avatar");
            var bg = Ui.Image(holder, "Portrait", Tokens.BgPanel, 32, raycast: true);
            bg.sprite = SpriteFactory.Circle();
            Ui.Place(bg.rectTransform, Ui.TopCenter, new Vector2(0, -4), new Vector2(56, 56));
            bg.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            _leaderArt = Ui.Image(bg.rectTransform, "LeaderArt", Color.white);
            // Chân dung cao hơn rộng: phủ kín vòng tròn, phần thừa trên dưới bị mặt nạ cắt.
            Ui.Place(_leaderArt.rectTransform, Ui.Center, Vector2.zero, new Vector2(56, 56f * 312 / 248));
            _leaderArt.raycastTarget = false;
            _leaderName = Ui.Text(bg.rectTransform, "Initial", "", Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(_leaderName.rectTransform);

            // Vòng XP quanh viền: Image Filled kiểu Radial360.
            var ring = Ui.Image(holder, "XpRing", Tokens.BrandPrimary);
            ring.sprite = SpriteFactory.CircleRing(4);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            Ui.Place(ring.rectTransform, Ui.TopCenter, Vector2.zero, new Vector2(64, 64));
            _xpFill = ring;

            var chip = Ui.Image(holder, "LevelChip", Tokens.BrandPrimary, 10);
            _levelChip = chip.rectTransform;
            Ui.Place(chip.rectTransform, Ui.BottomCenter, Vector2.zero, new Vector2(44, 20));
            _level = Ui.Text(chip.rectTransform, "Level", "", Tokens.TypeCaption, Tokens.On(Tokens.BrandPrimary, Tokens.TextOnBrand), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(_level.rectTransform, 2, 2, 0, 0);

            var btn = bg.gameObject.AddComponent<Button>();
            _avatarButton = btn;
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => NavigateAvatar(btn));
        }

        void BuildResources(RectTransform root)
        {
            // Reserve the right shortcut column; resources wrap by measured size.
            _resRow = Own(Ui.Node("Resources", root));
            Ui.Place(_resRow, Ui.TopLeft, new Vector2(104, -Tokens.HudMargin), new Vector2(480, Tokens.TouchMin));
        }

        ResourceView ResourceChip(string id)
        {
            // Keep the common HUD compact: total amount and icon. Reservation
            // details belong to the wallet panel and command cost review.
            // Ô trong suốt chỉ để chạm: cả hàng nằm chung một khung (ResourceStrip), không mỗi loại một khung.
            var bg = Ui.Image(_resRow, "Res_" + id, new Color(0, 0, 0, 0), 0, raycast: true);
            UxId.Tag(bg.gameObject, "island.hud.res." + id);
            var icon = ResourceIcon.Create(bg.rectTransform, id, 32);
            Ui.Place(icon, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(26, 26));
            var amount = Ui.Text(bg.rectTransform, "Amount", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Stretch(amount.rectTransform, 38, 4, 4, 4);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => NavigateResource(id, btn));
            var resource = new ResourceView { Root = bg.rectTransform, Amount = amount, Button = btn };
            _res[id] = resource;
            return resource;
        }

        float LayoutResources(float rootWidth, float sideWidth)
        {
            ResourcesRight = 0;
            ResourceRowHeight = 0;
            if (_resourceOrder.Count == 0) return 0;
            float left = Tokens.HudMargin + (_avatar.gameObject.activeSelf ? _avatar.sizeDelta.x : 64) + Tokens.Space5;
            float available = Mathf.Max(84, rootWidth - left - Tokens.HudMargin - sideWidth - Tokens.TouchGap - Mathf.Max(0, TopReserve));
            int count = _resourceOrder.Count;
            // Mỗi ô rộng theo số của chính nó: khung chung ôm sát nội dung, không dư khoảng trống sau số cuối.
            _resWidths.Clear();
            float height = Tokens.TouchMin;
            foreach (var id in _resourceOrder)
            {
                float w = Mathf.Min(available, Mathf.Max(64, Mathf.Ceil(_res[id].Amount.preferredWidth) + 46));
                _resWidths.Add(w);
                height = Mathf.Max(height, Ui.TextHeight(_res[id].Amount, w - 42) + 8);
            }
            int rows = 0;
            float x = 0, maxRow = 0;
            for (int i = 0; i <= count; i++)
            {
                bool wrap = i == count || (x > 0 && x + _resWidths[i] > available);
                if (wrap)
                {
                    if (rows == _strips.Count)
                    {
                        var strip = Ui.Panel(_resRow, "ResourceStrip", 18, raycast: false, slot: "frame.chip");
                        strip.pixelsPerUnitMultiplier = 1.5f;
                        strip.rectTransform.SetAsFirstSibling();
                        _strips.Add(strip.rectTransform);
                    }
                    // Một khung chung cho mỗi hàng, mảnh hơn vùng chạm 48 dp.
                    _strips[rows].gameObject.SetActive(true);
                    Ui.Place(_strips[rows], Ui.TopLeft, new Vector2(-4, -rows * height - 4), new Vector2(x + 8, height - 8));
                    maxRow = Mathf.Max(maxRow, x);
                    rows++;
                    x = 0;
                    if (i == count) break;
                }
                var chip = _res[_resourceOrder[i]];
                Ui.Place(chip.Root, Ui.TopLeft, new Vector2(x, -(rows * height)), new Vector2(_resWidths[i], height));
                x += _resWidths[i];
            }
            for (int r = rows; r < _strips.Count; r++) _strips[r].gameObject.SetActive(false);
            float totalHeight = rows * height;
            Ui.Place(_resRow, Ui.TopLeft, new Vector2(left, -Tokens.HudMargin), new Vector2(maxRow, totalHeight));
            ResourcesRight = left + maxRow + 4;
            ResourceRowHeight = height;
            return totalHeight;
        }

        void BuildSide(RectTransform root)
        {
            // Cột phải chỉ còn điều hướng hệ thống: Cài đặt trên cùng (vùng hệ thống, xa hàng nút chính),
            // rồi Hộp thư · Túi đồ · Sổ tay. Nhiệm vụ chuyển sang nhóm mục tiêu bên trái.
            _side = Own(Ui.Node("Side", root));
            Ui.Place(_side, Ui.TopRight, new Vector2(-Tokens.HudMargin, -Tokens.HudMargin), new Vector2(48, SideIds.Length * 48 + (SideIds.Length - 1) * Tokens.TouchGap));
            _sideContent = Ui.ScrollV(_side, Tokens.TouchGap, out _);
            // Notification badges extend 6 dp above/right of their button.
            // Keep that decoration inside the scroll viewport's clipping area.
            _sideContent.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 8, 8, 0);
            foreach (var id in SideIds)
                AddIconButton(_sideContent, root, "island.side." + id, SideGlyph(id), captionRight: false);
        }

        static readonly string[] SideIds = { "settings", "mail", "bag", "codex" };

        /// <summary>
        /// Nhóm mục tiêu "giờ mình cần làm gì": Nhiệm vụ và Việc cần làm cạnh nhau ngay dưới chân dung,
        /// người gọi nối chip Hành trình vào cuối hàng (UX08 B1). Nút vuông 48 dp, nhãn chỉ hiện khi chạm giữ.
        /// </summary>
        void BuildGoals(RectTransform root)
        {
            _goals = Own(Ui.Node("Goals", root));
            Ui.Place(_goals, Ui.TopLeft, new Vector2(Tokens.HudMargin, -96), new Vector2(2 * 48 + Tokens.Space2, 48));
            Ui.Row(_goals, Tokens.Space2, TextAnchor.UpperLeft);
            AddIconButton(_goals, root, "island.side.quest", SideGlyph("quest"), captionRight: true);
            AddIconButton(_goals, root, "island.main.todo", "", captionRight: true);
        }

        void AddIconButton(RectTransform parent, RectTransform host, string uxId, string glyph, bool captionRight)
        {
            AddHudButton(parent, ButtonKind.Icon, uxId, glyph, new Vector2(48, 48));
            // Nhãn chữ hiện cạnh biểu tượng khi đang chạm/giữ (hoặc rê chuột), để người mới biết cuộn giấy
            // hay quyển sách là gì mà HUD vẫn gọn. Không nhận chạm, không chiếm chỗ trong bố cục.
            var b = _buttons[uxId].btn;
            var caption = Ui.Text(b.transform, "SideCaption", "", Tokens.TypeCaption, Tokens.TextOnScene,
                captionRight ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, false, FontStyle.Bold);
            caption.raycastTarget = false;
            var shadow = caption.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.8f);
            b.Caption = caption;
            caption.gameObject.SetActive(false);
            var hint = b.gameObject.AddComponent<HoldCaption>();
            hint.Caption = caption;
            hint.Host = host;
            hint.Right = captionRight;
        }

        static string SideGlyph(string id)
        {
            switch (id)
            {
                case "quest": return "!";
                case "mail": return "@";
                case "bag": return "#";
                case "codex": return "≡";
                default: return "*";
            }
        }

        void AddHudButton(RectTransform parent, ButtonKind kind, string uxId, string glyph, Vector2 size)
        {
            var b = Ui.Button(parent, kind, glyph, uxId, size);
            Ui.Size(b, size.x, size.y);
            var badge = Ui.Badge(b.transform);
            _buttons[uxId] = (b, badge);
            b.Clicked += () => NavigateButton(uxId, b);
        }

        /// <summary>
        /// Nút tròn chính 56 dp (vẫn ≥ 48 chạm) + nhãn 12 sp: nhỏ hơn 64 dp cũ để góc phải dưới không
        /// chiếm gần nửa chiều cao màn ngang.
        /// </summary>
        const float MainSize = 56, MainTile = 72;

        static readonly string[] MainIds = { "world", "pve", "dragons", "build" };

        void BuildMain(RectTransform root)
        {
            // DP: một hàng thẳng [Quần đảo (bản dev) · PvE · Rồng · Xây]; Xây là hành động chính nên nằm
            // sát góc phải dưới, chỗ ngón cái chạm dễ nhất (UX08 B1). Không còn nút treo phía trên hàng.
            var row = Own(Ui.Node("Main", root));
            _mainRow = row;
            Ui.Place(row, Ui.BottomRight, new Vector2(-Tokens.HudMargin, Tokens.HudMargin), new Vector2(3 * MainSize + 2 * 16, MainTile));
            Ui.Row(row, Tokens.Space4, TextAnchor.LowerRight).childForceExpandHeight = false;
            foreach (var id in MainIds)
                AddHudButton(row, ButtonKind.Round, "island.main." + id, null, new Vector2(MainSize, MainTile));
        }

        IslandHudVM _vm;

        HudButtonVM Find(string uxId)
        {
            if (_vm == null) return null;
            foreach (var b in _vm.Side) if (b != null && b.UxId == uxId) return b;
            foreach (var b in _vm.Main) if (b != null && b.UxId == uxId) return b;
            return null;
        }

        void LateUpdate()
        {
            if (_vm != null && ((RectTransform)transform).rect.size != _layoutSize) Reflow(_reservedLeftWidth);
        }

        /// <summary>Lay out the common chrome while reserving room for the caller's left dock or panel.</summary>
        public void Reflow(float reservedLeftWidth)
        {
            _reservedLeftWidth = Mathf.Max(0, reservedLeftWidth);
            if (_avatar == null) return;
            var root = (RectTransform)transform;
            _layoutSize = root.rect.size;
            if (_vm == null)
            {
                TopInset = GoalsTop = GoalsRight = Tokens.HudMargin;
                _side.gameObject.SetActive(false);
                _goals.gameObject.SetActive(false);
                return;
            }
            float rootWidth = root.rect.width > 0 ? root.rect.width : Tokens.CanvasDp.x;
            float rootHeight = root.rect.height > 0 ? root.rect.height : Tokens.CanvasDp.y;

            if (_levelChip.gameObject.activeSelf)
            {
                float levelWidth = Mathf.Max(44, Mathf.Ceil(_level.preferredWidth) + 8);
                float levelHeight = Mathf.Max(20, Ui.TextHeight(_level, levelWidth - 4) + 4);
                Ui.Place(_levelChip, Ui.BottomCenter, Vector2.zero, new Vector2(levelWidth, levelHeight));
                _avatar.sizeDelta = new Vector2(Mathf.Max(64, levelWidth), 64 + levelHeight - 6);
            }
            else _avatar.sizeDelta = new Vector2(64, 64);

            float sideWidth = Tokens.TouchMin;
            foreach (var id in SideIds)
            {
                var entry = _buttons["island.side." + id];
                if (entry.btn.gameObject.activeSelf) sideWidth = Mathf.Max(sideWidth, entry.btn.Label.preferredWidth + 24);
            }
            foreach (var pair in _buttons)
            {
                var caption = pair.Value.btn.Caption;
                if (pair.Value.btn.Kind != ButtonKind.Icon || caption == null) continue;
                caption.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(caption.preferredWidth) + 2, Mathf.Max(16, caption.preferredHeight));
            }
            float resourcesHeight = LayoutResources(rootWidth, sideWidth + 8);

            float mainWidth = Mathf.Max(3 * MainSize + 2 * Tokens.Space4, rootWidth - _reservedLeftWidth - 3 * Tokens.HudMargin);
            float tileWidth = MainSize;
            int mainCount = 0;
            foreach (var id in MainIds)
            {
                var button = _buttons["island.main." + id].btn;
                if (!button.gameObject.activeSelf) continue;
                mainCount++;
                if (button.Caption != null) tileWidth = Mathf.Max(tileWidth, button.Caption.preferredWidth + 4);
            }
            tileWidth = Mathf.Min(tileWidth, Mathf.Min(144, (mainWidth - Mathf.Max(0, mainCount - 1) * Tokens.Space4) / Mathf.Max(3, mainCount)));
            float tileHeight = MainTile;
            foreach (var id in MainIds)
            {
                var button = _buttons["island.main." + id].btn;
                if (!button.gameObject.activeSelf) continue;
                ((RectTransform)button.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, tileWidth);
                tileHeight = Mathf.Max(tileHeight, button.preferredHeight);
            }
            float rowWidth = 0;
            foreach (var id in MainIds)
            {
                var button = _buttons["island.main." + id].btn;
                var rt = (RectTransform)button.transform;
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, tileWidth);
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, tileHeight);
                Ui.Size(button, tileWidth, tileHeight);
                button.RefreshLayout();
                if (button.gameObject.activeSelf) rowWidth += tileWidth + Tokens.Space4;
            }
            rowWidth = Mathf.Max(0, rowWidth - Tokens.Space4);
            Ui.Place(_mainRow, Ui.BottomRight, new Vector2(-Tokens.HudMargin, Tokens.HudMargin), new Vector2(rowWidth, tileHeight));

            float sideHeight = 0;
            foreach (var id in SideIds)
            {
                var entry = _buttons["island.side." + id];
                if (!entry.btn.gameObject.activeSelf) continue;
                var rt = (RectTransform)entry.btn.transform;
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, sideWidth);
                float height = Mathf.Max(Tokens.TouchMin, entry.btn.preferredHeight);
                Ui.Size(entry.btn, sideWidth, height);
                sideHeight += height + Tokens.TouchGap;
            }
            sideHeight = sideHeight > 0 ? sideHeight - Tokens.TouchGap + 8 : 0;
            // Một hàng nút chính: cột phải chỉ cần chừa đúng một hàng (cộng khe) phía dưới.
            float sideBottom = !_detailFocus && rowWidth > 0 ? tileHeight + Tokens.Space4 : 0;
            float sideAvailable = Mathf.Max(Tokens.TouchMin, rootHeight - 2 * Tokens.HudMargin - sideBottom);
            Ui.Place(_side, Ui.TopRight, new Vector2(-Tokens.HudMargin, -Tokens.HudMargin),
                new Vector2(sideWidth + 8, Mathf.Min(sideHeight, sideAvailable)));
            _side.gameObject.SetActive(sideHeight > 0);

            float headerHeight = Mathf.Max(_avatar.gameObject.activeSelf ? _avatar.sizeDelta.y : 0, resourcesHeight);
            GoalsTop = Tokens.HudMargin + headerHeight + Tokens.Space2;
            float goalsWidth = 0;
            foreach (Transform child in _goals)
                if (child.gameObject.activeSelf) goalsWidth += Tokens.TouchMin + Tokens.Space2;
            goalsWidth = Mathf.Max(0, goalsWidth - Tokens.Space2);
            Ui.Place(_goals, Ui.TopLeft, new Vector2(Tokens.HudMargin, -GoalsTop), new Vector2(goalsWidth, Tokens.TouchMin));
            _goals.gameObject.SetActive(goalsWidth > 0);
            GoalsRight = Tokens.HudMargin + (goalsWidth > 0 ? goalsWidth + Tokens.Space2 : 0);
            TopInset = goalsWidth > 0 ? GoalsTop + Tokens.TouchMin + Tokens.Space2 : GoalsTop;
        }

        void BindBalance(ResourceChipVM chip, Text label, bool wasVisible)
        {
            if (!_balances.TryGetValue(chip.ResourceId, out var motion))
            {
                motion = new BalanceMotion { Label = label };
                _balances.Add(chip.ResourceId, motion);
                wasVisible = false;
            }
            if (!wasVisible || !isActiveAndEnabled || DisplaySettings.ReducedMotion || motion.Language != Loc.Current)
            {
                motion.Current = motion.Start = motion.Target = chip.AmountExact;
                motion.Elapsed = Tokens.MotionNumber;
                motion.Language = Loc.Current;
                label.text = chip.AmountText;
                return;
            }
            if (motion.Target == chip.AmountExact) return; // A refresh/tick must not restart an in-flight number.
            motion.Start = motion.Current;
            motion.Target = chip.AmountExact;
            motion.Elapsed = 0f;
        }

        void Update()
        {
            bool balanceChanged = false;
            foreach (var motion in _balances.Values)
            {
                if (motion.Elapsed >= Tokens.MotionNumber) continue;
                motion.Elapsed = DisplaySettings.ReducedMotion ? Tokens.MotionNumber
                    : Mathf.Min(Tokens.MotionNumber, motion.Elapsed + Time.unscaledDeltaTime);
                // Use decimal for interpolation so large integer balances do not lose precision as floats.
                decimal t = (decimal)(motion.Elapsed / Tokens.MotionNumber);
                long next = motion.Elapsed >= Tokens.MotionNumber ? motion.Target
                    : (long)((decimal)motion.Start + ((decimal)motion.Target - motion.Start) * t);
                if (next == motion.Current) continue;
                motion.Current = next;
                string text = Fmt.Number(next, NumberStyle.Hud, motion.Language);
                if (motion.Label.text != text) { motion.Label.text = text; balanceChanged = true; }
            }
            if (balanceChanged) Reflow(_reservedLeftWidth);

            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var flight = _flights[i];
                if (DisplaySettings.ReducedMotion || !_interactable || flight.Node == null || flight.Destination == null ||
                    !flight.Destination.gameObject.activeInHierarchy)
                {
                    RemoveFlight(i);
                    continue;
                }
                flight.Elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(flight.Elapsed / Tokens.MotionHarvest);
                var layer = (RectTransform)flight.Node.parent;
                var end = (Vector2)layer.InverseTransformPoint(flight.Destination.TransformPoint(flight.Destination.rect.center));
                // Ease into the resource chip, with a bounded arc that scales
                // to short flights rather than crossing the entire HUD.
                float eased = t * t * (3f - 2f * t);
                float lift = Mathf.Min(40f, Vector2.Distance(flight.Start, end) * 0.20f);
                var position = Vector2.Lerp(flight.Start, end, eased) + Vector2.up * (lift * 4f * eased * (1f - eased));
                position.y = Mathf.Min(position.y, layer.rect.yMax - flight.Node.rect.height * .5f);
                flight.Node.anchoredPosition = position - layer.rect.center;
                flight.Node.localScale = Vector3.one * Mathf.Lerp(1f, 0.65f, Mathf.InverseLerp(0.65f, 1f, t));
                flight.Group.alpha = 1f - Mathf.InverseLerp(0.72f, 1f, t);
                if (t >= 1f) RemoveFlight(i);
            }
        }

        /// <summary>C-20: a confirmed positive collection flies to its visible resource chip; never receives input.</summary>
        public void PlayHarvest(Vector2 screenPoint, string resourceId, long amount)
            => TryPlayHarvest(screenPoint, resourceId, amount, (RectTransform)transform);

        // The local host supplies its safe overlay above the jobs and details
        // panels. The HUD still owns cleanup on disable and style changes.
        public bool TryPlayHarvest(Vector2 screenPoint, string resourceId, long amount, RectTransform layer)
        {
            if (amount <= 0 || !isActiveAndEnabled || !_interactable || DisplaySettings.ReducedMotion ||
                _flights.Count >= MaxFlights || layer == null || !layer.gameObject.activeInHierarchy) return false;
            if (string.IsNullOrEmpty(resourceId) || !_res.TryGetValue(resourceId, out var chip) ||
                !chip.Root.gameObject.activeInHierarchy) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screenPoint, null, out var start) ||
                !layer.rect.Contains(start)) return false;
            var node = Ui.Node("HarvestFlight", layer);
            Ui.Place(node, Ui.Center, start, new Vector2(112, 32));
            UxId.Tag(node.gameObject, "island.fx.harvest");
            var group = node.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var bg = Ui.Skinned(node, "GainBackground", "frame.chip", Tokens.BgPanelOpaque, 12);
            Ui.Stretch(bg.rectTransform);
            var icon = ResourceIcon.Create(node, resourceId, 26);
            Ui.Place(icon, Ui.MiddleLeft, new Vector2(6, 0), new Vector2(26, 26));
            var label = Ui.Text(node, "Gain", "+" + Fmt.Number(amount, NumberStyle.Full, Loc.Current),
                Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            // Use actual text width for the confirmed amount, within the canvas.
            float width = Mathf.Clamp(label.preferredWidth + 46f, 112f, Mathf.Max(112f, layer.rect.width - 16f));
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            float height = Mathf.Max(32, Ui.TextHeight(label, width - 46) + 8);
            node.sizeDelta = new Vector2(width, height);
            Ui.Stretch(label.rectTransform, 38, 8, 4, 4);
            var bounds = layer.rect;
            float halfWidth = width * 0.5f;
            start.x = Mathf.Clamp(start.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth);
            start.y = Mathf.Clamp(start.y, bounds.yMin + height * .5f, bounds.yMax - height * .5f);
            node.anchoredPosition = start - bounds.center;
            _flights.Add(new HarvestFlight { Node = node, Destination = chip.Root, Group = group, Start = start });
            return true;
        }

        void RemoveFlight(int index)
        {
            var node = _flights[index].Node;
            if (node != null)
            {
                node.gameObject.SetActive(false);
                Destroy(node.gameObject);
            }
            _flights.RemoveAt(index);
        }

        void OnDisable()
        {
            // A hidden HUD must not resume stale numbers or leave orphaned flights on return.
            foreach (var motion in _balances.Values)
            {
                motion.Current = motion.Start = motion.Target;
                motion.Elapsed = Tokens.MotionNumber;
                if (motion.Label != null)
                    motion.Label.text = Fmt.Number(motion.Target, NumberStyle.Hud, motion.Language);
            }
            for (int i = _flights.Count - 1; i >= 0; i--) RemoveFlight(i);
        }

    }

    /// <summary>Hiện nhãn của nút biểu tượng khi chạm giữ hoặc rê chuột; ẩn sau khi thả 0,8 giây.</summary>
    public sealed class HoldCaption : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler,
        UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public Text Caption;
        /// <summary>Lớp HUD ngoài cột cuộn: nhãn treo ở đây để mặt nạ của cột không cắt mất.</summary>
        public RectTransform Host;
        /// <summary>true: nhãn nằm bên phải nút (nhóm mục tiêu ở mép trái); false: bên trái (cột phải).</summary>
        public bool Right;
        float _hideAt = -1;
        static readonly Vector3[] Corners = new Vector3[4];

        void Show()
        {
            _hideAt = -1;
            if (Caption == null || string.IsNullOrEmpty(Caption.text)) return;
            var rt = Caption.rectTransform;
            if (Host != null && rt.parent != Host) rt.SetParent(Host, false);
            rt.SetAsLastSibling();
            ((RectTransform)transform).GetWorldCorners(Corners);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(Right ? 0 : 1, 0.5f);
            rt.position = Right ? (Corners[2] + Corners[3]) * 0.5f : (Corners[0] + Corners[1]) * 0.5f;
            rt.anchoredPosition += new Vector2(Right ? 6 : -6, 0);
            Caption.gameObject.SetActive(true);
        }
        void HideSoon() => _hideAt = Time.unscaledTime + 0.8f;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => Show();
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => Show();
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => HideSoon();
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => HideSoon();

        void Update()
        {
            if (_hideAt >= 0 && Time.unscaledTime >= _hideAt && Caption != null)
            {
                Caption.gameObject.SetActive(false);
                _hideAt = -1;
            }
        }

        void OnDisable()
        {
            if (Caption != null) Caption.gameObject.SetActive(false);
            _hideAt = -1;
        }

        void OnDestroy()
        {
            if (Caption != null && Caption.transform.parent != transform) Destroy(Caption.gameObject);
        }
    }
}
