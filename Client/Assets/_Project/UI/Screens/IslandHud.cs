using System;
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
    /// The shared HUD renders the island. The dock adds the journey, builders
    /// and the campaign entry point when a persistent session is active.
    /// </summary>
    public sealed partial class IslandHud : ViewBase
    {
        SharedIslandHud _shared;
        readonly List<BuilderSlotView> _builders = new List<BuilderSlotView>();

        protected override void Build()
        {
            var root = (RectTransform)transform;
            _shared = SharedIslandHud.Create(root, target => Ctx.Root.Open(target));
            BuildLeftDock(root);
            _leftDock.SetSiblingIndex(2);
            BuildBuilders(root);
            BuildReminder(root);
            BuildJourney(root);
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (Ctx.Campaign)
            {
                // Chỉ là trạng thái lưu của bản dev: một dòng chữ 12 sp mờ dưới chân dung, không khung, không nền
                // (vùng chạm vẫn 48, mở màn Đảo của tôi). Bản phát hành không có dòng này.
                _campaign = Ui.Button(root, ButtonKind.Flat, "", "island.campaign");
                // Chữ trắng 70% có bóng: đọc được trên cỏ sáng lẫn tối mà vẫn kín đáo.
                _campaignText = Ui.Text(_campaign.transform, "Status", "", Tokens.TypeCaption, new Color(1, 1, 1, 0.65f), TextAnchor.MiddleLeft, false, FontStyle.Bold);
                _campaignText.fontSize = 12; // dòng dev "Đã lưu · hh:mm": 12 sp, trắng 65% có bóng
                Ui.Stretch(_campaignText.rectTransform, 4, 4, 0, 0);
                _campaignText.raycastTarget = false;
                var shadow = _campaignText.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0, 0, 0, 0.55f);
                shadow.effectDistance = new Vector2(0, -1);
                _core = Ui.Button(_leftContent, ButtonKind.Secondary, "", "island.core");
                _core.transform.SetAsLastSibling();
                _core.Clicked += () =>
                {
                    if (isActiveAndEnabled && _core.isActiveAndEnabled && Ctx.State.Core.Enabled &&
                        Ctx.State.Account.TutorialDone && SharedIslandHud.AllowsNavigation(_core))
                        Ctx.Root.Open("island_core");
                };
                BuildDelivery();
                _campaign.Clicked += () =>
                {
                    if (isActiveAndEnabled && _campaign.isActiveAndEnabled &&
                        SharedIslandHud.AllowsNavigation(_campaign)) Ctx.Root.Open("campaign");
                };
            }
#endif
        }

        RectTransform _buildersCol, _journey, _journeyChip;
        RectTransform _leftDock, _leftContent;
        Vector2 _layoutSize;
        float _hudTopInset;
        bool _detailFocus;
        Text _journeyStep, _journeyReward, _journeyChipText;
        UiButton _journeyGo, _journeyCollapse;
        UiButton _campaign;
        Text _campaignText;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        UiButton _core;
#endif
        // Mặc định chỉ hiện chip "Hành trình n/10" một dòng; chạm chip mới mở thẻ đầy đủ.
        bool _journeyCollapsed = true;
        int _journeyNumber = -1;
        JourneyCardVM _journeyVm;

        void BuildLeftDock(RectTransform root)
        {
            // Text scaling can make the journey plus three jobs taller than the
            // safe area. Keep complete cards in a bounded scroll column rather
            // than shrinking their text or drawing over the avatar/resources.
            _leftDock = Ui.Node("LeftHud", root);
            Ui.Place(_leftDock, Ui.BottomLeft, new Vector2(SharedIslandHud.Edge, SharedIslandHud.Edge), new Vector2(208, 208));
            _leftContent = Ui.ScrollV(_leftDock, Tokens.Space2, out _);
            // Mỗi phần tử tự đặt bề ngang (nút lưu chỉ rộng theo chữ), không kéo giãn hết cột.
            _leftContent.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
        }

        /// <summary>
        /// Hành trình (S04 §5) nằm trong thẻ mục tiêu góc dưới trái, sau Nhiệm vụ · Việc cần làm: chữ "Hành trình n/10"
        /// trên cùng dải mảnh; chạm mở thẻ đầy đủ ngay trên thẻ mục tiêu, nút "Ẩn" thu lại.
        /// </summary>
        void BuildJourney(RectTransform root)
        {
            var card = Ui.Panel(_leftContent, "Journey", Tokens.RadiusM);
            _journey = card.rectTransform;
            _journey.SetAsLastSibling();
            Ui.Size(card, JourneyW, JourneyH);
            UxId.Tag(card.gameObject, "journey.card");
            _journeyStep = Ui.Text(_journey, "Step", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
            Ui.Place(_journeyStep.rectTransform, Ui.TopLeft, new Vector2(12, -8), new Vector2(JourneyW - 12 - JourneyCollapse - 8, 44));
            _journeyReward = Ui.Text(_journey, "Reward", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Place(_journeyReward.rectTransform, Ui.BottomLeft, new Vector2(12, 8), new Vector2(JourneyW - 12 - JourneyGoW - 16, 40));
            _journeyGo = Ui.Button(_journey, ButtonKind.Primary, "", "journey.go");
            Ui.Place((RectTransform)_journeyGo.transform, Ui.BottomRight, new Vector2(-8, 8), new Vector2(JourneyGoW, 40));
            _journeyGo.Clicked += () =>
            {
                string action = _journeyVm?.Go?.Target;
                if (action == JourneyPresenter.Road || action == JourneyPresenter.Tree)
                    Ctx.Bus.Send(action, null, "journey.starter");
                else if (action != null) Ctx.Root.Open(action);
            };
            // Chữ "Ẩn" thay ký hiệu ˅: font thường vẽ ˅ như chữ "V" nên người chơi không hiểu nút làm gì.
            var collapse = Ui.Button(_journey, ButtonKind.Flat, Loc.Get("ui.journey.collapse"), "journey.collapse", new Vector2(JourneyCollapse, JourneyCollapse));
            _journeyCollapse = collapse;
            Ui.Place((RectTransform)collapse.transform, Ui.TopRight, new Vector2(-4, -4), new Vector2(JourneyCollapse, JourneyCollapse));
            collapse.Clicked += () => { _journeyCollapsed = true; Refresh(); };

            // Chỉ là chữ trên dải của thẻ mục tiêu: không hộp, không khối xanh, không ô vuông biểu tượng.
            var chip = Ui.Button(_shared.GoalSlot, ButtonKind.Flat, "", "journey.chip");
            Ui.Bold(chip.Label, Tokens.TypeBody);
            chip.Label.fontSize = Tokens.TypeBody;
            Ui.Stretch(chip.Label.rectTransform, 4, 8, 0, 0);
            _journeyChip = (RectTransform)chip.transform;
            Ui.Size(chip, 160, Tokens.TouchMin);
            _journeyChipText = chip.Label;
            chip.Clicked += () => { _journeyCollapsed = false; Refresh(); };
            _journey.gameObject.SetActive(false);
            _journeyChip.gameObject.SetActive(false);
        }

        const float JourneyW = 272, JourneyH = 112, JourneyGoW = 104, JourneyCollapse = Tokens.TouchMin;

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

        void BuildBuilders(RectTransform root)
        {
            var col = Ui.Node("Builders", _leftContent);
            _buildersCol = col;
            Ui.Size(col, 208, 3 * 64 + 2 * Tokens.Space2);
            var v = Ui.Column(col, Tokens.Space2, TextAnchor.LowerLeft);
            v.childForceExpandHeight = false;
            for (int i = 0; i < 3; i++)
                _builders.Add(BuilderSlotView.Create(col, i, this));
            // Thợ rảnh/khóa là trạng thái, không phải nút điều hướng: một viên "Thợ ● ● ○" cạnh thanh tài nguyên
            // (vùng trạng thái trên cùng), khác hẳn khung vuông của nút và không dùng biểu tượng búa của nút Xây.
            var pill = SharedIslandHud.Strip(root, "BuilderStatus", SharedIslandHud.StripHeight);
            pill.raycastTarget = true;
            _builderPill = pill.rectTransform;
            UxId.Tag(pill.gameObject, "island.hud.builders");
            _builderLabel = Ui.Text(_builderPill, "Label", Loc.Get("ui.hud.builders"), Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            _compactBuilders = Ui.Node("Dots", _builderPill);
            Ui.Row(_compactBuilders, 0, TextAnchor.MiddleLeft);
            var tap = pill.gameObject.AddComponent<Button>();
            tap.targetGraphic = pill;
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() =>
            {
                if (!isActiveAndEnabled || !SharedIslandHud.AllowsNavigation(tap)) return;
                foreach (var b in _builders)
                    if (b.gameObject.activeSelf && b.Compact && !b.Locked) { OpenBuilderTarget(b.Slot); return; }
                foreach (var b in _builders)
                    if (b.gameObject.activeSelf && b.Compact) { OpenBuilderTarget(b.Slot); return; }
            });
            pill.gameObject.SetActive(false);
        }

        RectTransform _compactBuilders, _builderPill;
        Text _builderLabel;
        const float BuilderDot = 20;

        float BuilderPillWidth(int dots) => dots <= 0 ? 0 : 12 + Mathf.Ceil(_builderLabel.preferredWidth) + 4 + dots * BuilderDot + 8;

        float LayoutBuilders(float dockWidth)
        {
            // Việc đang chạy hoặc xong là thẻ có chữ + thanh tiến độ ở cột trái; ô rảnh/khóa thành chấm trong viên trạng thái.
            int compact = 0;
            float height = 0;
            int index = 0;
            foreach (var builder in _builders)
            {
                if (!builder.gameObject.activeSelf) continue;
                var rt = (RectTransform)builder.transform;
                if (builder.Compact)
                {
                    if (rt.parent != _compactBuilders) rt.SetParent(_compactBuilders, false);
                    rt.SetAsLastSibling();
                    builder.LayoutCompact(BuilderDot);
                    compact++;
                }
                else
                {
                    if (rt.parent != _buildersCol) rt.SetParent(_buildersCol, false);
                    rt.SetSiblingIndex(index++);
                    height += builder.LayoutForWidth(dockWidth) + Tokens.Space2;
                }
            }
            _compactCount = compact;
            return Mathf.Max(0, height - Tokens.Space2);
        }

        int _compactCount;

        void PlaceBuilderPill()
        {
            bool show = _compactCount > 0 && _buildersCol.gameObject.activeSelf;
            _builderPill.gameObject.SetActive(show);
            if (!show) return;
            float h = SharedIslandHud.StripHeight;
            float width = BuilderPillWidth(_compactCount);
            float labelWidth = Mathf.Ceil(_builderLabel.preferredWidth) + 2;
            // Cùng dải mảnh 30 dp với thanh tài nguyên, sát mép trên, nằm ngay sau nó.
            Ui.Place(_builderPill, Ui.TopLeft, new Vector2(_shared.ResourcesRight, -SharedIslandHud.StripTop), new Vector2(width, h));
            Ui.Place(_builderLabel.rectTransform, Ui.MiddleLeft, new Vector2(12, 0), new Vector2(labelWidth, h));
            Ui.Place(_compactBuilders, Ui.MiddleLeft, new Vector2(12 + labelWidth + 2, 0), new Vector2(_compactCount * BuilderDot, h));
        }

        IslandHudVM _vm;

        public override void Refresh()
        {
            _vm = IslandPresenter.Hud(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules);
            _shared.Bind(_vm);
            for (int i = 0; i < _builders.Count; i++)
                _builders[i].Bind(i < _vm.Builders.Count ? _vm.Builders[i] : null);

            if (Ctx.SessionStart < 0) Ctx.SessionStart = Ctx.Now;
            var set = SettingsStore.Current;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_campaign != null)
            {
                _campaign.gameObject.SetActive(!_vm.TutorialMode && _trip == null);
                // Chỉ trạng thái lưu; chạm vẫn mở màn Đảo của tôi (bản dev).
                _campaignText.text = CampaignScreen.SaveStatus(Ctx, true);
                var c = Ctx.State.Core;
                bool show = c.Enabled && Ctx.State.Account.TutorialDone && _campaign.gameObject.activeSelf;
                _core.gameObject.SetActive(show);
                if (show)
                {
                    var phase = c.Phase(Ctx.State, Ctx.Now);
                    long seconds = IslandCorePresenter.Remaining(c, phase, Ctx.Now);
                    string label = IslandCorePresenter.Title(Loc.Current);
                    if (seconds > 0)
                        label += "\n" + IslandCorePresenter.PhaseText(phase, Loc.Current) + " · " + seconds + "s";
                    _core.SetLabel(label);
                    _core.SetSelected(phase == CorePhase.Warning || phase == CorePhase.Storm);
                }
            }
#endif
            _reminder.gameObject.SetActive(_campaign == null && AccountPresenter.ShowReminder(Ctx.State, Ctx.Now, Ctx.SessionStart, Ctx.Root.CurrentDialog != null,
                set.LinkReminderDay, set.LinkReminderSnoozeUntil));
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
            _shared.SetDetailFocus(focused);
            ApplyDetailFocus();
            LayoutHud();
        }

        void ApplyDetailFocus()
        {
            _buildersCol.gameObject.SetActive(!_detailFocus && _vm != null && !_vm.TutorialMode);
            if (!_buildersCol.gameObject.activeSelf) _builderPill.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            var size = ((RectTransform)transform).rect.size;
            if (_vm != null && (size != _layoutSize || _shared.TopInset != _hudTopInset)) LayoutHud();
        }

        void LayoutHud()
        {
            if (_vm == null || _leftDock == null) return;
            var root = (RectTransform)transform;
            _layoutSize = root.rect.size;
            float rootWidth = root.rect.width > 0 ? root.rect.width : Tokens.CanvasDp.x;
            float rootHeight = root.rect.height > 0 ? root.rect.height : Tokens.CanvasDp.y;

            float dockWidth = 208;
            foreach (var builder in _builders)
                if (builder.gameObject.activeSelf && !builder.Compact) dockWidth = Mathf.Max(dockWidth, builder.NaturalWidth);
            if (_journey.gameObject.activeSelf || _reminder.gameObject.activeSelf) dockWidth = Mathf.Max(dockWidth, JourneyW);
            dockWidth = Mathf.Min(dockWidth, Mathf.Max(208, rootWidth * .42f));
            // Preserve a real gutter to the minimum-size main controls.
            // Narrower safe areas wrap the left cards and let the column scroll.
            dockWidth = Mathf.Min(dockWidth, Mathf.Max(1, rootWidth - 3 * SharedIslandHud.Edge - 4 * 48 - 3 * Tokens.Space3));

            float jobsHeight = LayoutBuilders(dockWidth);
            if (_journeyChip.gameObject.activeSelf)
                Ui.Size(_journeyChip, Mathf.Min(rootWidth * .4f, Mathf.Ceil(_journeyChipText.preferredWidth) + 12), Tokens.TouchMin);
            _shared.TopReserve = _buildersCol.gameObject.activeSelf && _compactCount > 0 ? BuilderPillWidth(_compactCount) + Tokens.Space2 : 0;
            _shared.Reflow(dockWidth);
            _hudTopInset = _shared.TopInset;
            PlaceBuilderPill();

            Ui.Size(_buildersCol, dockWidth, jobsHeight);
            float contentHeight = _buildersCol.gameObject.activeSelf ? jobsHeight : 0;
            if (_journey.gameObject.activeSelf) contentHeight += LayoutJourney(dockWidth) + (contentHeight > 0 ? Tokens.Space2 : 0);
            if (_reminder.gameObject.activeSelf) contentHeight += LayoutReminder(dockWidth) + (contentHeight > 0 ? Tokens.Space2 : 0);
            if (_campaign != null && _campaign.gameObject.activeSelf)
                Ui.Place((RectTransform)_campaign.transform, Ui.TopLeft, new Vector2(SharedIslandHud.Edge, -(_hudTopInset - 8)),
                    new Vector2(Mathf.Ceil(_campaignText.preferredWidth) + 8, Tokens.TouchMin));
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_core != null && _core.gameObject.activeSelf)
            {
                float height = Mathf.Max(Tokens.TouchPrimary, Ui.TextHeight(_core.Label, dockWidth - 32) + 20);
                Ui.Size(_core, dockWidth, height);
                contentHeight += height + (contentHeight > 0 ? Tokens.Space2 : 0);
            }
            if (_trip != null)
            {
                float height = Mathf.Max(Tokens.TouchPrimary, Ui.TextHeight(_tripButton.Label, dockWidth - 32) + 20);
                Ui.Size(_tripButton, dockWidth, height);
                contentHeight += height + Tokens.Space2;
                if (_cheer.gameObject.activeSelf)
                {
                    height = Mathf.Max(Tokens.TouchMin, Ui.TextHeight(_cheer.Label, dockWidth - 32) + 16);
                    Ui.Size(_cheer, dockWidth, height);
                    contentHeight += height + Tokens.Space2;
                }
            }
#endif
            float top = _hudTopInset + (_campaign != null && _campaign.gameObject.activeSelf ? 32 : 0);
            float bottom = SharedIslandHud.EdgeBottom + _shared.BottomLeftInset;
            float availableHeight = Mathf.Max(Tokens.TouchMin, rootHeight - top - bottom);
            Ui.Place(_leftDock, Ui.BottomLeft, new Vector2(SharedIslandHud.Edge, bottom),
                new Vector2(dockWidth, Mathf.Min(contentHeight, availableHeight)));
            _leftDock.gameObject.SetActive(contentHeight > 0);
        }

        float LayoutJourney(float width)
        {
            float collapseWidth = Mathf.Max(JourneyCollapse, _journeyCollapse.Label.preferredWidth + 24);
            Ui.Place((RectTransform)_journeyCollapse.transform, Ui.TopRight, new Vector2(-4, -4), new Vector2(collapseWidth, JourneyCollapse));
            float titleWidth = width - 12 - collapseWidth - 8;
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

        /// <summary>A confirmed collection uses the same visual feedback as the authoritative HUD.</summary>
        public void PulseResource(string resourceId)
        {
            if (_shared != null) _shared.PulseResource(resourceId);
        }

        public void PlayHarvest(Vector2 screenPoint, string resourceId, long amount)
        {
            if (_shared != null) _shared.PlayHarvest(screenPoint, resourceId, amount);
        }

        public void OpenBuilderTarget(JobSlotVM slot)
        {
            if (slot == null || !isActiveAndEnabled) return;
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
        Image _ready;
        Color _bgColor;
        ProgressBar _bar;
        Image _bg;
        Button _button;
        JobSlotVM _vm;
        Action<JobSlotVM> _open;

        public float NaturalWidth => Mathf.Max(208, Mathf.Max(_title.preferredWidth, _detail.preferredWidth) + 24);

        public static BuilderSlotView Create(RectTransform parent, int index, IslandHud hud)
            => Create(parent, index, slot => { if (hud != null) hud.OpenBuilderTarget(slot); });

        /// <summary>Render a job card without depending on demo state or navigation.</summary>
        public static BuilderSlotView Create(RectTransform parent, int index, Action<JobSlotVM> open)
        {
            var bg = Ui.Panel(parent, "Builder_" + (index + 1), Tokens.RadiusM);
            bg.pixelsPerUnitMultiplier = 1.5f;
            Ui.Size(bg, 208, 64);
            var v = bg.gameObject.AddComponent<BuilderSlotView>();
            v._bg = bg;
            v._open = open;
            v._title = Ui.Text(bg.rectTransform, "Title", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Place(v._title.rectTransform, Ui.TopLeft, new Vector2(12, -8), new Vector2(184, 22));
            v._detail = Ui.Text(bg.rectTransform, "Detail", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            Ui.Place(v._detail.rectTransform, Ui.TopLeft, new Vector2(12, -30), new Vector2(184, 16));
            v._bgColor = bg.color;
            // Chấm trạng thái khi ô thu vào viên "Thợ": xanh = rảnh, vòng mờ = khóa.
            v._ready = Ui.Image(bg.rectTransform, "Dot", Tokens.SuccessText, 6);
            Ui.Place(v._ready.rectTransform, Ui.Center, Vector2.zero, new Vector2(12, 12));
            v._ready.raycastTarget = false;
            v._ready.gameObject.SetActive(false);
            v._bar = Ui.Bar(bg.rectTransform, "Progress", Tokens.BrandPrimary, 6);
            Ui.Place((RectTransform)v._bar.transform, Ui.BottomLeft, new Vector2(12, 8), new Vector2(184, 6));
            var btn = bg.gameObject.AddComponent<Button>();
            v._button = btn;
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(v.OpenCurrent);
            return v;
        }

        void OpenCurrent()
        {
            if (isActiveAndEnabled && _vm != null && _open != null && _button.IsInteractable() && SharedIslandHud.AllowsNavigation(_button))
                _open(_vm);
        }

        public void Bind(JobSlotVM vm)
        {
            _vm = vm;
            gameObject.SetActive(vm != null);
            _button.interactable = vm != null && _open != null;
            if (vm == null) return;
            UxId.Tag(gameObject, vm.UxId);
            _title.text = vm.TitleText;
            _detail.text = vm.DetailText ?? "";
            bool hasProgress = vm.HasProgress && (vm.State == SlotState.Running || vm.State == SlotState.Done);
            _bar.gameObject.SetActive(hasProgress);
            if (hasProgress) _bar.Set(vm.Progress01, vm.State == SlotState.Done ? Tokens.SuccessText : Tokens.BrandPrimary);
            _title.color = vm.State == SlotState.Locked ? Tokens.TextDisabled : Tokens.TextPrimary;
            _detail.color = vm.State == SlotState.Done ? Tokens.SuccessText : Tokens.TextSecondary;
        }

        public JobSlotVM Slot => _vm;
        public bool Locked => _vm != null && _vm.State == SlotState.Locked;

        /// <summary>Ô rảnh hoặc khóa, không có tiến độ hay dòng phụ: vẽ thành một chấm trong viên trạng thái "Thợ".</summary>
        public bool Compact => _vm != null && (_vm.State == SlotState.Idle || _vm.State == SlotState.Locked) &&
            string.IsNullOrEmpty(_vm.DetailText) && !_bar.gameObject.activeSelf;

        /// <summary>Ô thu gọn: chấm 12 dp trong ô rộng <paramref name="width"/>, không khung, không chữ. Chạm ô khóa vẫn báo điều kiện mở.</summary>
        public void LayoutCompact(float width)
        {
            _title.gameObject.SetActive(false);
            _detail.gameObject.SetActive(false);
            _ready.gameObject.SetActive(true);
            bool locked = Locked;
            _ready.color = locked ? new Color(Tokens.TextDisabled.r, Tokens.TextDisabled.g, Tokens.TextDisabled.b, 0.55f) : Tokens.SuccessText;
            _ready.rectTransform.sizeDelta = locked ? new Vector2(10, 10) : new Vector2(12, 12);
            _bg.color = new Color(0, 0, 0, 0);
            SetFrame(false);
            Ui.Size(_bg, width, 32);
        }

        void SetFrame(bool shown)
        {
            var ring = _bg.transform.Find("NightBorder");
            if (ring != null && ring.gameObject.activeSelf != shown) ring.gameObject.SetActive(shown);
        }

        public float LayoutForWidth(float width)
        {
            _title.gameObject.SetActive(true);
            _detail.gameObject.SetActive(true);
            _ready.gameObject.SetActive(false);
            _bg.color = _bgColor;
            SetFrame(true);
            float textWidth = Mathf.Max(1, width - 24);
            float titleHeight = Ui.TextHeight(_title, textWidth, 22);
            float detailHeight = string.IsNullOrEmpty(_detail.text) ? 0 : Ui.TextHeight(_detail, textWidth, 16);
            float detailTop = 8 + titleHeight + (detailHeight > 0 ? 4 : 0);
            // Ô rảnh hoặc khóa chỉ có một dòng: thấp hơn và canh giữa.
            bool single = detailHeight <= 0 && !_bar.gameObject.activeSelf;
            float height = Mathf.Max(single ? Tokens.TouchMin : 64, detailTop + detailHeight + 8 + (_bar.gameObject.activeSelf ? 14 : 0));
            Ui.Place(_title.rectTransform, Ui.TopLeft, new Vector2(12, single ? -(height - titleHeight) / 2 : -8), new Vector2(textWidth, titleHeight));
            Ui.Place(_detail.rectTransform, Ui.TopLeft, new Vector2(12, -detailTop), new Vector2(textWidth, detailHeight));
            Ui.Place((RectTransform)_bar.transform, Ui.BottomLeft, new Vector2(12, 8), new Vector2(textWidth, 6));
            Ui.Size(_bg, width, height);
            return height;
        }
    }
}
