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
            BuildSide(root);
            BuildBuilders(root);
            BuildMain(root);
            BuildReminder(root);
            BuildJourney(root);
        }

        RectTransform _avatar, _buildersCol, _journey, _journeyChip;
        RectTransform _mainRow, _mainAbove, _mainCorner;
        bool _detailFocus;
        Text _journeyStep, _journeyReward, _journeyChipText;
        UiButton _journeyGo;
        bool _journeyCollapsed;
        int _journeyNumber = -1;
        JourneyCardVM _journeyVm;

        /// <summary>
        /// Thẻ "Hành trình đầu tiên" (S04 §5): 320 × 96 góc trái dưới, trên thanh thợ; "Bước n/10 · mục tiêu" + thưởng
        /// + Đi tới; ˅ thu gọn thành chip "Hành trình n/10".
        /// </summary>
        void BuildJourney(RectTransform root)
        {
            float y = Tokens.HudMargin + 3 * 64 + 2 * Tokens.Space2 + Tokens.Space2;
            var card = Ui.Panel(root, "Journey", Tokens.RadiusM);
            _journey = card.rectTransform;
            // Ba vùng không chồng nhau: tiêu đề hai dòng trên trái (chừa chỗ ˅), ˅ góc trên phải, hàng dưới gồm thưởng + Đi tới.
            // Bản cũ 96 dp để ˅ (cao 48) đè lên nút Đi tới và dòng hai của tiêu đề chui dưới nút.
            Ui.Place(_journey, Ui.BottomLeft, new Vector2(Tokens.HudMargin, y), new Vector2(JourneyW, JourneyH));
            UxId.Tag(card.gameObject, "journey.card");
            _journeyStep = Ui.Text(_journey, "Step", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
            Ui.Place(_journeyStep.rectTransform, Ui.TopLeft, new Vector2(12, -8), new Vector2(JourneyW - 12 - JourneyCollapse - 8, 44));
            FitInBox(_journeyStep);
            _journeyReward = Ui.Text(_journey, "Reward", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Place(_journeyReward.rectTransform, Ui.BottomLeft, new Vector2(12, 8), new Vector2(JourneyW - 12 - JourneyGoW - 16, 40));
            FitInBox(_journeyReward);
            _journeyGo = Ui.Button(_journey, ButtonKind.Primary, "", "journey.go");
            Ui.Place((RectTransform)_journeyGo.transform, Ui.BottomRight, new Vector2(-8, 8), new Vector2(JourneyGoW, 40));
            _journeyGo.Clicked += () => { if (_journeyVm?.Go != null) Ctx.Root.Open(_journeyVm.Go.Target); };
            var collapse = Ui.Button(_journey, ButtonKind.Icon, "˅", "journey.collapse", new Vector2(JourneyCollapse, JourneyCollapse));
            Ui.Place((RectTransform)collapse.transform, Ui.TopRight, new Vector2(-4, -4), new Vector2(JourneyCollapse, JourneyCollapse));
            collapse.Clicked += () => { _journeyCollapsed = true; Refresh(); };

            var chip = Ui.Button(root, ButtonKind.Secondary, "", "journey.chip", new Vector2(160, 48));
            _journeyChip = (RectTransform)chip.transform;
            Ui.Place(_journeyChip, Ui.BottomLeft, new Vector2(Tokens.HudMargin, y), new Vector2(160, 48));
            _journeyChipText = chip.Label;
            chip.Clicked += () => { _journeyCollapsed = false; Refresh(); };
            _journey.gameObject.SetActive(false);
            _journeyChip.gameObject.SetActive(false);
        }

        const float JourneyW = 320, JourneyH = 112, JourneyGoW = 104, JourneyCollapse = 40;

        /// <summary>Chữ dài (tiếng Anh, cỡ chữ 200%) thu nhỏ trong khung thay vì tràn sang nút bên cạnh.</summary>
        static void FitInBox(Text t)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Max(9, t.fontSize / 2);
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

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
            // Without a destination action the reward uses the whole bottom row.
            Ui.Place(_journeyReward.rectTransform, Ui.BottomLeft, new Vector2(12, 8),
                new Vector2(_journeyVm.Go == null ? JourneyW - 24 : JourneyW - 12 - JourneyGoW - 16, 40));
            if (_journeyVm.Go != null) _journeyGo.SetLabel(_journeyVm.Go.LabelText);
        }

        RectTransform _reminder;

        /// <summary>link_reminder (S59 §4): thẻ 320 × 120 không chặn, góc trái giữa; Liên kết · Để sau 7 ngày.</summary>
        void BuildReminder(RectTransform root)
        {
            var card = Ui.Panel(root, "LinkReminder", Tokens.RadiusL);
            _reminder = card.rectTransform;
            Ui.Place(_reminder, Ui.MiddleLeft, new Vector2(Tokens.HudMargin, 0), new Vector2(320, 120));
            UxId.Tag(card.gameObject, "link_reminder");
            var body = Ui.Text(_reminder, "Body", Loc.Get("ui.remind.body"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Stretch(body.rectTransform, 12, 12, 10, 64);
            var later = Ui.Button(_reminder, ButtonKind.Flat, Loc.Get("ui.remind.later"), "link_reminder.later");
            Ui.Place((RectTransform)later.transform, Ui.BottomLeft, new Vector2(8, 8), new Vector2(148, Tokens.TouchMin));
            later.Clicked += () =>
            {
                var v = SettingsStore.Current.Clone();
                v.LinkReminderSnoozeUntil = Ctx.Now + AccountPresenter.ReminderSnoozeSeconds;
                SettingsStore.Set(v);
                Refresh();
            };
            var link = Ui.Button(_reminder, ButtonKind.Primary, Loc.Get("ui.remind.link"), "link_reminder.link");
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
            Ui.Stretch(bg.rectTransform, 4, 4, 4, 4);
            _leaderName = Ui.Text(bg.rectTransform, "Initial", "", Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(_leaderName.rectTransform);

            // Vòng XP quanh viền: Image Filled kiểu Radial360.
            var ring = Ui.Image(holder, "XpRing", Tokens.BrandPrimary);
            ring.sprite = SpriteFactory.CircleRing(4);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            Ui.Stretch(ring.rectTransform);
            _xpFill = ring;

            var chip = Ui.Image(holder, "LevelChip", Tokens.BrandPrimary, 10);
            Ui.Place(chip.rectTransform, Ui.BottomRight, new Vector2(10, -6), new Vector2(44, 20));
            _level = Ui.Text(chip.rectTransform, "Level", "", Tokens.TypeCaption, Tokens.TextOnBrand, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(_level.rectTransform, 2, 2, 0, 0);

            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => Ctx.Root.Open("leader_profile"));
        }

        void BuildResources(RectTransform root)
        {
            // S20: hàng tài nguyên 84 × 36 dp; tăng theo chữ, xuống hai hàng khi cần.
            _resRow = Ui.Node("Resources", root);
            _resRow.anchorMin = new Vector2(0, 1);
            _resRow.anchorMax = new Vector2(1, 1);
            _resRow.pivot = new Vector2(1, 1);
            _resRow.offsetMin = new Vector2(104, -Tokens.HudMargin - 80);
            _resRow.offsetMax = new Vector2(-Tokens.HudMargin, -Tokens.HudMargin);
        }

        RectTransform ResourceChip(string id)
        {
            var bg = Ui.Panel(_resRow, "Res_" + id, 18, slot: "frame.chip");
            UxId.Tag(bg.gameObject, "island.hud.res." + id);
            var icon = ResourceIcon.Create(bg.rectTransform, id, 32);
            Ui.Place(icon, Ui.MiddleLeft, new Vector2(4, 0), new Vector2(28, 28));
            var amount = Ui.Text(bg.rectTransform, "Amount", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight);
            Ui.Stretch(amount.rectTransform, 34, 6, 0, 0);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => Ctx.Root.Open("resource_ledger"));
            _res[id] = (bg.rectTransform, amount);
            return bg.rectTransform;
        }

        void LayoutResources()
        {
            if (_vm == null || _vm.Resources.Count == 0) return;
            float available = _resRow.rect.width;
            if (available <= 0) available = Tokens.CanvasDp.x - 104 - Tokens.HudMargin;
            float width = 84;
            foreach (var chip in _vm.Resources)
                width = Mathf.Max(width, _res[chip.ResourceId].amount.preferredWidth + 44);
            int count = _vm.Resources.Count;
            float gap = Tokens.Space2;
            int columns = count;
            // Second row stays clear of the side shortcuts (48 dp + 8 dp gap).
            if (count > 3 && count * width + (count - 1) * gap > available)
            {
                columns = 3;
                available -= Tokens.TouchMin + gap;
            }
            width = Mathf.Max(1, Mathf.Min(width, (available - (columns - 1) * gap) / columns));
            for (int i = 0; i < count; i++)
            {
                var item = _res[_vm.Resources[i].ResourceId].go;
                Ui.Place(item, Ui.TopLeft, new Vector2((i % columns) * (width + gap),
                    -(i / columns) * (36 + gap)), new Vector2(width, 36));
            }
        }

        void BuildSide(RectTransform root)
        {
            var col = Ui.Node("Side", root);
            Ui.Place(col, Ui.TopRight, new Vector2(-Tokens.HudMargin, -64), new Vector2(48, 5 * 48 + 4 * Tokens.TouchGap));
            var v = Ui.Column(col, Tokens.TouchGap, TextAnchor.UpperRight);
            v.childForceExpandWidth = false;
            foreach (var id in new[] { "quest", "mail", "bag", "codex", "settings" })
                AddHudButton(col, ButtonKind.Icon, "island.side." + id, SideGlyph(id), new Vector2(48, 48));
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
            var col = Ui.Node("Builders", root);
            _buildersCol = col;
            Ui.Place(col, Ui.BottomLeft, new Vector2(Tokens.HudMargin, Tokens.HudMargin), new Vector2(208, 3 * 64 + 2 * Tokens.Space2));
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

            LayoutResources();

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
        }

        // A bottom context sheet already owns the action area. Keep the avatar,
        // resources, journey and upper shortcuts visible; remove competing
        // bottom controls from drawing AND raycasts, including during refresh.
        public void SetDetailFocus(bool focused)
        {
            _detailFocus = focused;
            ApplyDetailFocus();
        }

        void ApplyDetailFocus()
        {
            _buildersCol.gameObject.SetActive(!_detailFocus && _vm != null && !_vm.TutorialMode);
            _mainRow.gameObject.SetActive(!_detailFocus);
            _mainAbove.gameObject.SetActive(!_detailFocus);
            _mainCorner.gameObject.SetActive(!_detailFocus);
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
                if (motion.Label.text != text) motion.Label.text = text;
            }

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
            node.sizeDelta = new Vector2(width, 32);
            Ui.Stretch(label.rectTransform, 38, 8, 0, 0);
            FitInBox(label);
            var bounds = root.rect;
            float halfWidth = width * 0.5f;
            start.x = Mathf.Clamp(start.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth);
            start.y = Mathf.Clamp(start.y, bounds.yMin + 16f, bounds.yMax - 16f);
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

        public static BuilderSlotView Create(RectTransform parent, int index, IslandHud hud)
        {
            var bg = Ui.Panel(parent, "Builder_" + (index + 1), Tokens.RadiusM);
            Ui.Size(bg, 208, 64);
            var v = bg.gameObject.AddComponent<BuilderSlotView>();
            v._bg = bg;
            v._title = Ui.Text(bg.rectTransform, "Title", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft);
            Ui.Place(v._title.rectTransform, Ui.TopLeft, new Vector2(12, -8), new Vector2(184, 22));
            v._detail = Ui.Text(bg.rectTransform, "Detail", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft);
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
    }
}
