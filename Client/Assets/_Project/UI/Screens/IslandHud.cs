using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Core.Navigation;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// HUD đảo, mẫu K1 (H01 §2, H03 §1, UX08 B1): avatar TT, ô tài nguyên TP, cột 5 nút phải giữa,
    /// ô thợ DT, nút tròn DP. Chỉ đọc IslandHudVM.
    /// </summary>
    public sealed class IslandHud : ViewBase
    {
        Image _xpFill;
        Text _level;
        Text _leaderName;
        RectTransform _levelChip;
        readonly Dictionary<string, (RectTransform go, Text amount)> _res = new Dictionary<string, (RectTransform, Text)>();
        readonly HashSet<string> _seenResources = new HashSet<string>();
        RectTransform _resRow;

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
        readonly List<HarvestFlight> _flights = new List<HarvestFlight>();
        const int MaxFlights = 6;
        readonly Dictionary<string, (UiButton btn, Badge badge)> _buttons = new Dictionary<string, (UiButton, Badge)>();
        readonly List<BuilderSlotView> _builders = new List<BuilderSlotView>();

        protected override void Build()
        {
            var root = (RectTransform)transform;
            BuildAvatar(root);
            BuildResources(root);
            BuildLeftDock(root);
            BuildSide(root);
            BuildBuilders(root);
            BuildMain(root);
            BuildReminder(root);
            BuildJourney(root);
        }

        RectTransform _avatar, _buildersCol, _journey, _journeyChip;
        RectTransform _mainRow, _mainAbove, _mainCorner;
        RectTransform _leftDock, _leftContent, _side, _sideContent;
        Vector2 _layoutSize;
        bool _detailFocus;
        Text _journeyStep, _journeyReward, _journeyChipText;
        UiButton _journeyGo;
        bool _journeyCollapsed;
        int _journeyNumber = -1;
        JourneyCardVM _journeyVm;

        void BuildLeftDock(RectTransform root)
        {
            // Text scaling can make the journey plus three jobs taller than the
            // safe area. Keep complete cards in a bounded scroll column rather
            // than shrinking their text or drawing over the avatar/resources.
            _leftDock = Ui.Node("LeftHud", root);
            Ui.Place(_leftDock, Ui.BottomLeft, new Vector2(Tokens.HudMargin, Tokens.HudMargin), new Vector2(208, 208));
            _leftContent = Ui.ScrollV(_leftDock, Tokens.Space2, out _);
        }

        /// <summary>
        /// Thẻ "Hành trình đầu tiên" (S04 §5) nằm trên thanh thợ trong cột trái; chiều cao theo chữ và hành động.
        /// ˅ thu gọn thành chip "Hành trình n/10"; cột cuộn khi vượt vùng an toàn.
        /// </summary>
        void BuildJourney(RectTransform root)
        {
            var card = Ui.Panel(_leftContent, "Journey", Tokens.RadiusM);
            _journey = card.rectTransform;
            _journey.SetAsFirstSibling();
            Ui.Size(card, JourneyW, JourneyH);
            UxId.Tag(card.gameObject, "journey.card");
            _journeyStep = Ui.Text(_journey, "Step", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
            Ui.Place(_journeyStep.rectTransform, Ui.TopLeft, new Vector2(12, -8), new Vector2(JourneyW - 12 - JourneyCollapse - 8, 44));
            _journeyReward = Ui.Text(_journey, "Reward", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Place(_journeyReward.rectTransform, Ui.BottomLeft, new Vector2(12, 8), new Vector2(JourneyW - 12 - JourneyGoW - 16, 40));
            _journeyGo = Ui.Button(_journey, ButtonKind.Primary, "", "journey.go");
            Ui.Place((RectTransform)_journeyGo.transform, Ui.BottomRight, new Vector2(-8, 8), new Vector2(JourneyGoW, 40));
            _journeyGo.Clicked += () => { if (_journeyVm?.Go != null) Ctx.Root.Open(_journeyVm.Go.Target); };
            var collapse = Ui.Button(_journey, ButtonKind.Icon, "˅", "journey.collapse", new Vector2(JourneyCollapse, JourneyCollapse));
            Ui.Place((RectTransform)collapse.transform, Ui.TopRight, new Vector2(-4, -4), new Vector2(JourneyCollapse, JourneyCollapse));
            collapse.Clicked += () => { _journeyCollapsed = true; Refresh(); };

            var chip = Ui.Button(_leftContent, ButtonKind.Secondary, "", "journey.chip", new Vector2(160, 48));
            _journeyChip = (RectTransform)chip.transform;
            _journeyChip.SetSiblingIndex(1);
            Ui.Size(chip, 160, Tokens.TouchMin);
            _journeyChipText = chip.Label;
            chip.Clicked += () => { _journeyCollapsed = false; Refresh(); };
            _journey.gameObject.SetActive(false);
            _journeyChip.gameObject.SetActive(false);
        }

        const float JourneyW = 320, JourneyH = 112, JourneyGoW = 104, JourneyCollapse = Tokens.TouchMin;

        void RefreshJourney(bool reminderShown)
        {
            _journeyVm = JourneyPresenter.Card(Ctx.State, Loc.Current, Ctx.Rules.Quests);
            if (_journeyVm != null && _journeyNumber > 0 && _journeyVm.Number > _journeyNumber)
                Ctx.Root.Toast(Loc.Format("ui.journey.done", ("goal", JourneyPresenter.Goal(JourneyCatalog.Steps[_journeyNumber - 1], Loc.Current))), ToastKind.Success);
            _journeyNumber = _journeyVm?.Number ?? -1;
            // Thẻ nhắc liên kết (tạm thời, hiếm) cùng vùng trái nên được ưu tiên.
            bool show = _journeyVm != null && !reminderShown;
            _journey.gameObject.SetActive(show && !_journeyCollapsed);
            _journeyChip.gameObject.SetActive(show && _journeyCollapsed);
            if (!show) return;
            _journeyStep.text = _journeyVm.StepText;
            _journeyReward.text = _journeyVm.RewardText;
            _journeyChipText.text = _journeyVm.ChipText;
            _journeyGo.gameObject.SetActive(_journeyVm.Go != null);
            if (_journeyVm.Go != null) _journeyGo.SetLabel(_journeyVm.Go.LabelText);
        }

        RectTransform _reminder;
        Text _reminderBody;
        UiButton _reminderLater, _reminderLink;

        /// <summary>link_reminder (S59 §4): thẻ không chặn trong cột trái; Liên kết · Để sau 7 ngày.</summary>
        void BuildReminder(RectTransform root)
        {
            var card = Ui.Panel(_leftContent, "LinkReminder", Tokens.RadiusL);
            _reminder = card.rectTransform;
            _reminder.SetAsFirstSibling();
            Ui.Size(card, 320, 120);
            UxId.Tag(card.gameObject, "link_reminder");
            var body = Ui.Text(_reminder, "Body", Loc.Get("ui.remind.body"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            _reminderBody = body;
            Ui.Stretch(body.rectTransform, 12, 12, 10, 64);
            var later = Ui.Button(_reminder, ButtonKind.Flat, Loc.Get("ui.remind.later"), "link_reminder.later");
            _reminderLater = later;
            Ui.Place((RectTransform)later.transform, Ui.BottomLeft, new Vector2(8, 8), new Vector2(148, Tokens.TouchMin));
            later.Clicked += () =>
            {
                var v = SettingsStore.Current.Clone();
                v.LinkReminderSnoozeUntil = Ctx.Now + AccountPresenter.ReminderSnoozeSeconds;
                SettingsStore.Set(v);
                Refresh();
            };
            var link = Ui.Button(_reminder, ButtonKind.Primary, Loc.Get("ui.remind.link"), "link_reminder.link");
            _reminderLink = link;
            Ui.Place((RectTransform)link.transform, Ui.BottomRight, new Vector2(-8, 8), new Vector2(148, Tokens.TouchMin));
            link.Clicked += () =>
            {
                var v = SettingsStore.Current.Clone();
                v.LinkReminderDay = QuestProgress.Day(Ctx.Now);
                SettingsStore.Set(v);
                Ctx.Root.Open("account_view");
            };
            card.gameObject.SetActive(false);
        }

        void BuildAvatar(RectTransform root)
        {
            var holder = Ui.Node("Avatar", root);
            _avatar = holder;
            Ui.Place(holder, Ui.TopLeft, new Vector2(Tokens.HudMargin, -Tokens.HudMargin), new Vector2(64, 64));
            UxId.Tag(holder.gameObject, "island.hud.avatar");
            var bg = Ui.Image(holder, "Portrait", Tokens.BgPanel, 32, raycast: true);
            bg.sprite = SpriteFactory.Circle();
            Ui.Place(bg.rectTransform, Ui.TopCenter, new Vector2(0, -4), new Vector2(56, 56));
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
            _level = Ui.Text(chip.rectTransform, "Level", "", Tokens.TypeCaption, Tokens.TextOnBrand, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(_level.rectTransform, 2, 2, 0, 0);

            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => Ctx.Root.Open("leader_profile"));
        }

        void BuildResources(RectTransform root)
        {
            // Reserve the right shortcut column; resources wrap by measured size.
            _resRow = Ui.Node("Resources", root);
            Ui.Place(_resRow, Ui.TopLeft, new Vector2(104, -Tokens.HudMargin), new Vector2(480, Tokens.TouchMin));
        }

        RectTransform ResourceChip(string id)
        {
            var bg = Ui.Panel(_resRow, "Res_" + id, 18, slot: "frame.chip");
            UxId.Tag(bg.gameObject, "island.hud.res." + id);
            var icon = ResourceIcon.Create(bg.rectTransform, id, 32);
            Ui.Place(icon, Ui.MiddleLeft, new Vector2(4, 0), new Vector2(28, 28));
            var amount = Ui.Text(bg.rectTransform, "Amount", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight, true);
            Ui.Stretch(amount.rectTransform, 34, 6, 4, 4);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => Ctx.Root.Open("resource_ledger"));
            _res[id] = (bg.rectTransform, amount);
            return bg.rectTransform;
        }

        float LayoutResources(float rootWidth, float sideWidth)
        {
            if (_vm == null || _vm.Resources.Count == 0) return 0;
            float left = Tokens.HudMargin + (_avatar.gameObject.activeSelf ? _avatar.sizeDelta.x : 64) + Tokens.Space5;
            float available = Mathf.Max(84, rootWidth - left - Tokens.HudMargin - sideWidth - Tokens.TouchGap);
            float width = 84;
            foreach (var chip in _vm.Resources)
                width = Mathf.Max(width, _res[chip.ResourceId].amount.preferredWidth + 44);
            int count = _vm.Resources.Count;
            float gap = Tokens.Space2;
            int columns = Mathf.Clamp(Mathf.FloorToInt((available + gap) / (width + gap)), 1, count);
            width = Mathf.Min(width, (available - (columns - 1) * gap) / columns);
            float height = Tokens.TouchMin;
            foreach (var chip in _vm.Resources)
                height = Mathf.Max(height, Ui.TextHeight(_res[chip.ResourceId].amount, width - 40) + 8);
            int rows = (count + columns - 1) / columns;
            float totalHeight = rows * height + (rows - 1) * gap;
            Ui.Place(_resRow, Ui.TopLeft, new Vector2(left, -Tokens.HudMargin), new Vector2(available, totalHeight));
            for (int i = 0; i < count; i++)
            {
                var item = _res[_vm.Resources[i].ResourceId].go;
                Ui.Place(item, Ui.TopLeft, new Vector2((i % columns) * (width + gap),
                    -(i / columns) * (height + gap)), new Vector2(width, height));
            }
            return totalHeight;
        }

        void BuildSide(RectTransform root)
        {
            _side = Ui.Node("Side", root);
            Ui.Place(_side, Ui.TopRight, new Vector2(-Tokens.HudMargin, -Tokens.HudMargin), new Vector2(48, 5 * 48 + 4 * Tokens.TouchGap));
            _sideContent = Ui.ScrollV(_side, Tokens.TouchGap, out _);
            // Notification badges extend 6 dp above/right of their button.
            // Keep that decoration inside the scroll viewport's clipping area.
            _sideContent.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 8, 8, 0);
            foreach (var id in new[] { "quest", "mail", "bag", "codex", "settings" })
                AddHudButton(_sideContent, ButtonKind.Icon, "island.side." + id, SideGlyph(id), new Vector2(48, 48));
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
            b.Clicked += () =>
            {
                var vm = Find(uxId);
                if (vm != null && vm.Target != null) Ctx.Root.Open(vm.Target);
            };
        }

        void BuildBuilders(RectTransform root)
        {
            var col = Ui.Node("Builders", _leftContent);
            _buildersCol = col;
            Ui.Size(col, 208, 3 * 64 + 2 * Tokens.Space2);
            var v = Ui.Column(col, Tokens.Space2, TextAnchor.LowerLeft);
            v.childForceExpandHeight = false;
            for (int i = 0; i < 3; i++)
                _builders.Add(BuilderSlotView.Create(col, i, this));
        }

        void BuildMain(RectTransform root)
        {
            // DP: hàng [PvE · Rồng · Việc cần làm] sát góc; nút Xây nằm trên nút Rồng (UX08 B1).
            var row = Ui.Node("Main", root);
            _mainRow = row;
            Ui.Place(row, Ui.BottomRight, new Vector2(-Tokens.HudMargin, Tokens.HudMargin), new Vector2(3 * 64 + 2 * 16, 80));
            Ui.Row(row, 16, TextAnchor.LowerRight).childForceExpandHeight = false;
            AddHudButton(row, ButtonKind.Round, "island.main.pve", null, new Vector2(64, 80));
            AddHudButton(row, ButtonKind.Round, "island.main.dragons", null, new Vector2(64, 80));
            AddHudButton(row, ButtonKind.Round, "island.main.todo", null, new Vector2(64, 80));

            var above = Ui.Node("MainAbove", root);
            _mainAbove = above;
            Ui.Place(above, Ui.BottomRight, new Vector2(-Tokens.HudMargin - 64 - 16, Tokens.HudMargin + 80 + Tokens.Space2), new Vector2(64, 80));
            AddHudButton(above, ButtonKind.Round, "island.main.build", null, new Vector2(64, 80));

            // Quần đảo (bản xem trước, chỉ bản dev): góc phải trên Việc cần làm, như nút "ra thế giới" quen thuộc.
            var corner = Ui.Node("MainCorner", root);
            _mainCorner = corner;
            Ui.Place(corner, Ui.BottomRight, new Vector2(-Tokens.HudMargin, Tokens.HudMargin + 80 + Tokens.Space2), new Vector2(64, 80));
            AddHudButton(corner, ButtonKind.Round, "island.main.world", null, new Vector2(64, 80));
        }

        IslandHudVM _vm;

        HudButtonVM Find(string uxId)
        {
            if (_vm == null) return null;
            foreach (var b in _vm.Side) if (b.UxId == uxId) return b;
            foreach (var b in _vm.Main) if (b.UxId == uxId) return b;
            return null;
        }

        public override void Refresh()
        {
            _vm = IslandPresenter.Hud(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules);
            _level.text = _vm.LevelText;
            _leaderName.text = string.IsNullOrEmpty(_vm.LeaderName) ? "?" : _vm.LeaderName.Substring(0, 1);
            _xpFill.fillAmount = _vm.Xp01;

            _seenResources.Clear();
            bool orderChanged = false;
            foreach (var chip in _vm.Resources)
            {
                _seenResources.Add(chip.ResourceId);
                if (!_res.ContainsKey(chip.ResourceId))
                {
                    ResourceChip(chip.ResourceId);
                    orderChanged = true;
                }
                var (go, amount) = _res[chip.ResourceId];
                bool wasVisible = go.gameObject.activeInHierarchy;
                if (!go.gameObject.activeSelf) go.gameObject.SetActive(true);
                BindBalance(chip, amount, wasVisible);
            }
            foreach (var kv in _res)
                if (!_seenResources.Contains(kv.Key))
                {
                    if (kv.Value.go.gameObject.activeSelf) kv.Value.go.gameObject.SetActive(false);
                    _balances.Remove(kv.Key);
                }
            // Only mutate layout order when a resource chip is newly created.
            if (orderChanged)
            {
                int index = 0;
                foreach (var id in Ctx.Rules.ResourceOrder)
                    if (_res.TryGetValue(id, out var r))
                    {
                        if (r.go.GetSiblingIndex() != index) r.go.SetSiblingIndex(index);
                        index++;
                    }
            }

            foreach (var b in _vm.Side) ApplyButton(b);
            foreach (var b in _vm.Main) ApplyButton(b);
            for (int i = 0; i < _builders.Count && i < _vm.Builders.Count; i++) _builders[i].Bind(_vm.Builders[i]);

            if (Ctx.SessionStart < 0) Ctx.SessionStart = Ctx.Now;
            var set = SettingsStore.Current;
            _reminder.gameObject.SetActive(AccountPresenter.ShowReminder(Ctx.State, Ctx.Now, Ctx.SessionStart, Ctx.Root.CurrentDialog != null,
                set.LinkReminderDay, set.LinkReminderSnoozeUntil));
            // UX01 §5: bước tân thủ chỉ có HUD vàng, thức ăn.
            _avatar.gameObject.SetActive(!_vm.TutorialMode);
            ApplyDetailFocus();
            RefreshJourney(_reminder.gameObject.activeSelf);
            LayoutHud();
        }

        // A bottom context sheet already owns the action area. Keep the avatar,
        // resources, journey and upper shortcuts visible; remove competing
        // bottom controls from drawing AND raycasts, including during refresh.
        public void SetDetailFocus(bool focused)
        {
            _detailFocus = focused;
            ApplyDetailFocus();
            LayoutHud();
        }

        void ApplyDetailFocus()
        {
            _buildersCol.gameObject.SetActive(!_detailFocus && _vm != null && !_vm.TutorialMode);
            _mainRow.gameObject.SetActive(!_detailFocus);
            _mainAbove.gameObject.SetActive(!_detailFocus);
            _mainCorner.gameObject.SetActive(!_detailFocus);
        }

        void LateUpdate()
        {
            var size = ((RectTransform)transform).rect.size;
            if (_vm != null && size != _layoutSize) LayoutHud();
        }

        void LayoutHud()
        {
            if (_vm == null || _leftDock == null) return;
            var root = (RectTransform)transform;
            _layoutSize = root.rect.size;
            float rootWidth = root.rect.width > 0 ? root.rect.width : Tokens.CanvasDp.x;
            float rootHeight = root.rect.height > 0 ? root.rect.height : Tokens.CanvasDp.y;

            float levelWidth = Mathf.Max(44, Mathf.Ceil(_level.preferredWidth) + 8);
            float levelHeight = Mathf.Max(20, Ui.TextHeight(_level, levelWidth - 4) + 4);
            Ui.Place(_levelChip, Ui.BottomCenter, Vector2.zero, new Vector2(levelWidth, levelHeight));
            _avatar.sizeDelta = new Vector2(Mathf.Max(64, levelWidth), 64 + levelHeight - 6);

            float sideWidth = Tokens.TouchMin;
            foreach (var vm in _vm.Side)
                if (_buttons.TryGetValue(vm.UxId, out var entry) && entry.btn.gameObject.activeSelf)
                    sideWidth = Mathf.Max(sideWidth, entry.btn.Label.preferredWidth + 24);
            float resourcesHeight = LayoutResources(rootWidth, sideWidth + 8);

            float dockWidth = 208;
            foreach (var builder in _builders) dockWidth = Mathf.Max(dockWidth, builder.NaturalWidth);
            if (_journey.gameObject.activeSelf || _journeyChip.gameObject.activeSelf || _reminder.gameObject.activeSelf)
                dockWidth = Mathf.Max(dockWidth, JourneyW);
            dockWidth = Mathf.Min(dockWidth, Mathf.Max(208, rootWidth * .42f));
            // Preserve a real gutter to the three minimum-size main controls.
            // Narrower safe areas wrap the left cards and let the column scroll.
            dockWidth = Mathf.Min(dockWidth, Mathf.Max(1, rootWidth - 3 * Tokens.HudMargin - 3 * 64 - 2 * Tokens.Space4));

            float mainWidth = Mathf.Max(3 * 64 + 2 * Tokens.Space4, rootWidth - dockWidth - 3 * Tokens.HudMargin);
            float tileWidth = 64;
            foreach (var vm in _vm.Main)
                if (_buttons.TryGetValue(vm.UxId, out var entry) && entry.btn.Caption != null && entry.btn.gameObject.activeSelf)
                    tileWidth = Mathf.Max(tileWidth, entry.btn.Caption.preferredWidth + 4);
            tileWidth = Mathf.Min(tileWidth, Mathf.Min(144, (mainWidth - 2 * Tokens.Space4) / 3));
            float tileHeight = 80;
            foreach (var vm in _vm.Main)
            {
                if (!_buttons.TryGetValue(vm.UxId, out var entry) || entry.btn.Kind != ButtonKind.Round) continue;
                var rt = (RectTransform)entry.btn.transform;
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, tileWidth);
                tileHeight = Mathf.Max(tileHeight, entry.btn.preferredHeight);
            }
            float rowWidth = 0;
            foreach (var id in new[] { "pve", "dragons", "todo", "build", "world" })
            {
                var button = _buttons["island.main." + id].btn;
                var rt = (RectTransform)button.transform;
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, tileWidth);
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, tileHeight);
                Ui.Size(button, tileWidth, tileHeight);
                button.RefreshLayout();
                if ((id == "pve" || id == "dragons" || id == "todo") && button.gameObject.activeSelf)
                    rowWidth += tileWidth + Tokens.Space4;
            }
            rowWidth = Mathf.Max(0, rowWidth - Tokens.Space4);
            Ui.Place(_mainRow, Ui.BottomRight, new Vector2(-Tokens.HudMargin, Tokens.HudMargin), new Vector2(rowWidth, tileHeight));
            Ui.Place(_mainAbove, Ui.BottomRight, new Vector2(-Tokens.HudMargin - tileWidth - Tokens.Space4,
                Tokens.HudMargin + tileHeight + Tokens.Space2), new Vector2(tileWidth, tileHeight));
            Ui.Place(_mainCorner, Ui.BottomRight, new Vector2(-Tokens.HudMargin,
                Tokens.HudMargin + tileHeight + Tokens.Space2), new Vector2(tileWidth, tileHeight));
            Ui.Place((RectTransform)_buttons["island.main.build"].btn.transform, Ui.BottomRight, Vector2.zero, new Vector2(tileWidth, tileHeight));
            Ui.Place((RectTransform)_buttons["island.main.world"].btn.transform, Ui.BottomRight, Vector2.zero, new Vector2(tileWidth, tileHeight));

            float sideHeight = 0;
            foreach (var vm in _vm.Side)
            {
                if (!_buttons.TryGetValue(vm.UxId, out var entry) || !entry.btn.gameObject.activeSelf) continue;
                var rt = (RectTransform)entry.btn.transform;
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, sideWidth);
                float height = Mathf.Max(Tokens.TouchMin, entry.btn.preferredHeight);
                Ui.Size(entry.btn, sideWidth, height);
                sideHeight += height + Tokens.TouchGap;
            }
            sideHeight = sideHeight > 0 ? sideHeight - Tokens.TouchGap + 8 : 0;
            float sideBottom = !_detailFocus ? tileHeight + Tokens.Space2 : 0;
            if (!_detailFocus && _buttons["island.main.world"].btn.gameObject.activeSelf)
                sideBottom += tileHeight + Tokens.Space2;
            float sideAvailable = Mathf.Max(Tokens.TouchMin, rootHeight - 2 * Tokens.HudMargin - sideBottom);
            Ui.Place(_side, Ui.TopRight, new Vector2(-Tokens.HudMargin, -Tokens.HudMargin),
                new Vector2(sideWidth + 8, Mathf.Min(sideHeight, sideAvailable)));
            _side.gameObject.SetActive(sideHeight > 0);

            float jobsHeight = 0;
            foreach (var builder in _builders) jobsHeight += builder.LayoutForWidth(dockWidth) + Tokens.Space2;
            jobsHeight = Mathf.Max(0, jobsHeight - Tokens.Space2);
            Ui.Size(_buildersCol, dockWidth, jobsHeight);
            float contentHeight = _buildersCol.gameObject.activeSelf ? jobsHeight : 0;
            if (_journey.gameObject.activeSelf) contentHeight += LayoutJourney(dockWidth) + (contentHeight > 0 ? Tokens.Space2 : 0);
            if (_journeyChip.gameObject.activeSelf)
            {
                float chipHeight = Mathf.Max(Tokens.TouchMin, Ui.TextHeight(_journeyChipText, dockWidth - 24) + 12);
                Ui.Size(_journeyChip, dockWidth, chipHeight);
                contentHeight += chipHeight + (contentHeight > 0 ? Tokens.Space2 : 0);
            }
            if (_reminder.gameObject.activeSelf) contentHeight += LayoutReminder(dockWidth) + (contentHeight > 0 ? Tokens.Space2 : 0);
            float top = Tokens.HudMargin + Mathf.Max(_avatar.gameObject.activeSelf ? _avatar.sizeDelta.y : 0, resourcesHeight) + Tokens.Space2;
            float availableHeight = Mathf.Max(Tokens.TouchMin, rootHeight - top - Tokens.HudMargin);
            Ui.Place(_leftDock, Ui.BottomLeft, new Vector2(Tokens.HudMargin, Tokens.HudMargin),
                new Vector2(dockWidth, Mathf.Min(contentHeight, availableHeight)));
            _leftDock.gameObject.SetActive(contentHeight > 0);
        }

        float LayoutJourney(float width)
        {
            float titleWidth = width - 12 - JourneyCollapse - 8;
            float headerHeight = Mathf.Max(JourneyCollapse, Ui.TextHeight(_journeyStep, titleWidth));
            Ui.Place(_journeyStep.rectTransform, Ui.TopLeft, new Vector2(12, -8), new Vector2(titleWidth, headerHeight));
            float rewardHeight = Ui.TextHeight(_journeyReward, width - 24, 16);
            Ui.Place(_journeyReward.rectTransform, Ui.TopLeft, new Vector2(12, -8 - headerHeight - Tokens.Space2),
                new Vector2(width - 24, rewardHeight));
            float height = 8 + headerHeight + Tokens.Space2 + rewardHeight + 8;
            if (_journeyGo.gameObject.activeSelf)
            {
                var rt = (RectTransform)_journeyGo.transform;
                float buttonWidth = Mathf.Min(width - 24, Mathf.Max(JourneyGoW, _journeyGo.Label.preferredWidth + 24));
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, buttonWidth);
                float buttonHeight = _journeyGo.preferredHeight;
                Ui.Place(rt, Ui.BottomRight, new Vector2(-12, 8), new Vector2(buttonWidth, buttonHeight));
                height += Tokens.Space2 + buttonHeight;
            }
            Ui.Size(_journey, width, height);
            return height;
        }

        float LayoutReminder(float width)
        {
            float bodyHeight = Ui.TextHeight(_reminderBody, width - 24);
            float buttonWidth = (width - 24 - Tokens.Space2) * .5f;
            ((RectTransform)_reminderLater.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, buttonWidth);
            ((RectTransform)_reminderLink.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, buttonWidth);
            float buttonHeight = Mathf.Max(_reminderLater.preferredHeight, _reminderLink.preferredHeight);
            float height = 12 + bodyHeight + Tokens.Space2 + buttonHeight + 12;
            Ui.Place(_reminderBody.rectTransform, Ui.TopLeft, new Vector2(12, -12), new Vector2(width - 24, bodyHeight));
            Ui.Place((RectTransform)_reminderLater.transform, Ui.BottomLeft, new Vector2(12, 12), new Vector2(buttonWidth, buttonHeight));
            Ui.Place((RectTransform)_reminderLink.transform, Ui.BottomRight, new Vector2(-12, 12), new Vector2(buttonWidth, buttonHeight));
            Ui.Size(_reminder, width, height);
            return height;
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
            if (balanceChanged) LayoutHud();

            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var flight = _flights[i];
                if (DisplaySettings.ReducedMotion || flight.Destination == null || !flight.Destination.gameObject.activeInHierarchy)
                {
                    RemoveFlight(i);
                    continue;
                }
                flight.Elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(flight.Elapsed / Tokens.MotionHarvest);
                var end = (Vector2)transform.InverseTransformPoint(flight.Destination.TransformPoint(flight.Destination.rect.center));
                // Ease into the resource chip, with a bounded arc that scales
                // to short flights rather than crossing the entire HUD.
                float eased = t * t * (3f - 2f * t);
                float lift = Mathf.Min(40f, Vector2.Distance(flight.Start, end) * 0.20f);
                flight.Node.anchoredPosition = Vector2.Lerp(flight.Start, end, eased) +
                    Vector2.up * (lift * 4f * eased * (1f - eased));
                flight.Node.localScale = Vector3.one * Mathf.Lerp(1f, 0.65f, Mathf.InverseLerp(0.65f, 1f, t));
                flight.Group.alpha = 1f - Mathf.InverseLerp(0.72f, 1f, t);
                if (t >= 1f) RemoveFlight(i);
            }
        }

        /// <summary>C-20: a confirmed positive collection flies to its visible resource chip; never receives input.</summary>
        public void PlayHarvest(Vector2 screenPoint, string resourceId, long amount)
        {
            if (amount <= 0 || !isActiveAndEnabled || DisplaySettings.ReducedMotion || _flights.Count >= MaxFlights) return;
            if (!_res.TryGetValue(resourceId, out var chip) || !chip.go.gameObject.activeInHierarchy) return;
            var root = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var start)) return;
            var node = Ui.Node("HarvestFlight", root);
            Ui.Place(node, Ui.Center, start, new Vector2(112, 32));
            UxId.Tag(node.gameObject, "island.fx.harvest");
            var group = node.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var bg = Ui.Image(node, "GainBackground", Tokens.BgPanelOpaque, 12);
            Ui.Stretch(bg.rectTransform);
            var icon = ResourceIcon.Create(node, resourceId, 26);
            Ui.Place(icon, Ui.MiddleLeft, new Vector2(6, 0), new Vector2(26, 26));
            var label = Ui.Text(node, "Gain", "+" + Fmt.Number(amount, NumberStyle.Full, Loc.Current),
                Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            // Use actual text width for the confirmed amount, within the canvas.
            float width = Mathf.Clamp(label.preferredWidth + 46f, 112f, Mathf.Max(112f, root.rect.width - 16f));
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            float height = Mathf.Max(32, Ui.TextHeight(label, width - 46) + 8);
            node.sizeDelta = new Vector2(width, height);
            Ui.Stretch(label.rectTransform, 38, 8, 4, 4);
            var bounds = root.rect;
            float halfWidth = width * 0.5f;
            start.x = Mathf.Clamp(start.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth);
            start.y = Mathf.Clamp(start.y, bounds.yMin + height * .5f, bounds.yMax - height * .5f);
            node.anchoredPosition = start;
            _flights.Add(new HarvestFlight { Node = node, Destination = chip.go, Group = group, Start = start });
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

        void ApplyButton(HudButtonVM vm)
        {
            if (!_buttons.TryGetValue(vm.UxId, out var pair)) return;
            // Tính năng chưa mở thì ẩn nút, không để nút chết (D21.31).
            pair.btn.gameObject.SetActive(vm.Visible);
            pair.badge.Set(vm.BadgeCount, vm.Dot);
            if (pair.btn.Caption != null) pair.btn.Caption.text = vm.LabelText;
        }

        public void OpenBuilderTarget(JobSlotVM slot)
        {
            if (slot.State == SlotState.Idle) Ctx.Root.Open("build_catalog");
            else if (slot.State == SlotState.Locked) Ctx.Root.Toast(slot.TitleText, ToastKind.Info);
            else Ctx.Root.Open(slot.Target ?? DeepLink.IslandFocus("job", slot.JobId));
        }
    }

    /// <summary>C-12 ô việc: Đang chạy (thanh + giờ) · Rảnh · Xong · Khóa (điều kiện mở).</summary>
    public sealed class BuilderSlotView : MonoBehaviour
    {
        Text _title;
        Text _detail;
        ProgressBar _bar;
        Image _bg;
        JobSlotVM _vm;

        public float NaturalWidth => Mathf.Max(208, Mathf.Max(_title.preferredWidth, _detail.preferredWidth) + 24);

        public static BuilderSlotView Create(RectTransform parent, int index, IslandHud hud)
        {
            var bg = Ui.Panel(parent, "Builder_" + (index + 1), Tokens.RadiusM);
            Ui.Size(bg, 208, 64);
            var v = bg.gameObject.AddComponent<BuilderSlotView>();
            v._bg = bg;
            v._title = Ui.Text(bg.rectTransform, "Title", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Place(v._title.rectTransform, Ui.TopLeft, new Vector2(12, -8), new Vector2(184, 22));
            v._detail = Ui.Text(bg.rectTransform, "Detail", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            Ui.Place(v._detail.rectTransform, Ui.TopLeft, new Vector2(12, -30), new Vector2(184, 16));
            v._bar = Ui.Bar(bg.rectTransform, "Progress", Tokens.BrandPrimary, 6);
            Ui.Place((RectTransform)v._bar.transform, Ui.BottomLeft, new Vector2(12, 8), new Vector2(184, 6));
            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { if (v._vm != null) hud.OpenBuilderTarget(v._vm); });
            return v;
        }

        public void Bind(JobSlotVM vm)
        {
            _vm = vm;
            UxId.Tag(gameObject, vm.UxId);
            _title.text = vm.TitleText;
            _detail.text = vm.DetailText ?? "";
            bool running = vm.State == SlotState.Running || vm.State == SlotState.Done;
            _bar.gameObject.SetActive(running);
            if (running) _bar.Set(vm.Progress01, vm.State == SlotState.Done ? Tokens.SuccessText : Tokens.BrandPrimary);
            _title.color = vm.State == SlotState.Locked ? Tokens.TextDisabled : Tokens.TextPrimary;
            _detail.color = vm.State == SlotState.Done ? Tokens.SuccessText : Tokens.TextSecondary;
        }

        public float LayoutForWidth(float width)
        {
            float textWidth = Mathf.Max(1, width - 24);
            float titleHeight = Ui.TextHeight(_title, textWidth, 22);
            float detailHeight = string.IsNullOrEmpty(_detail.text) ? 0 : Ui.TextHeight(_detail, textWidth, 16);
            float detailTop = 8 + titleHeight + (detailHeight > 0 ? 4 : 0);
            float height = Mathf.Max(64, detailTop + detailHeight + 8 + (_bar.gameObject.activeSelf ? 14 : 0));
            Ui.Place(_title.rectTransform, Ui.TopLeft, new Vector2(12, -8), new Vector2(textWidth, titleHeight));
            Ui.Place(_detail.rectTransform, Ui.TopLeft, new Vector2(12, -detailTop), new Vector2(textWidth, detailHeight));
            Ui.Place((RectTransform)_bar.transform, Ui.BottomLeft, new Vector2(12, 8), new Vector2(textWidth, 6));
            Ui.Size(_bg, width, height);
            return height;
        }
    }
}
