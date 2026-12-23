using System.Text;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Hành trình đảo, mẫu K3 (S27, H05 §7, UX08 E8, wireframe W70). Thanh trên: ‹ · "Hành trình đảo" · "Chương n/5" · ×.
    /// Trái 240: 5 thẻ chương 88 (✓ xong · đang mở · mờ "Gợi ý Nhà chính n", không khóa cứng). Phải: đầu chương (chân dung
    /// NPC 96 + tên + tóm tắt), 5 dòng nhiệm vụ 72 (khóa "Sau: …" · thanh + Đi tới · Nhận · ✓). Dưới: bong bóng thoại của
    /// nhiệm vụ đang chọn, chạm để qua; nhận xong thì Rồng Mộc nói tiếp sau NPC. Deeplink: <c>story</c>, <c>story?chapter=CHP_x</c>.
    /// </summary>
    public sealed class StoryScreen : ViewBase
    {
        const float LeftW = 240, ChapterH = 62, RowH = 72, BubbleH = 56;

        ScreenChrome _chrome;
        Text _chapterText;
        RectTransform _chapters, _head, _rows, _bubble, _bodyArea;
        Text _bubbleText;
        string _chapter, _quest, _signature, _bubbleKey;
        /// <summary>Chương kế, chỉ mở sau khi đọc hết thoại của nhiệm vụ cuối chương.</summary>
        string _nextChapter;
        int _bubbleIndex;
        bool _bubbleHidden;
        StoryScreenVM _vm;

        protected override void Build()
        {
            _chapter = Link.Arg("chapter");
            _chrome = ScreenChrome.Build((RectTransform)transform, "story", Ctx.Root);
            _chapterText = Ui.Text(_chrome.TopRight, "Chapter", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
            UxId.Tag(_chapterText.gameObject, "story.chapter");
            Ui.Size(_chapterText, 120, 48);

            var left = Ui.Node("Chapters", _chrome.Body);
            left.anchorMin = new Vector2(0, 0);
            left.anchorMax = new Vector2(0, 1);
            left.pivot = new Vector2(0, 0.5f);
            left.sizeDelta = new Vector2(LeftW, 0);
            left.anchoredPosition = Vector2.zero;
            _chapters = Ui.ScrollV(left, Tokens.Space2, out _);

            var right = Ui.Node("Right", _chrome.Body);
            Ui.Stretch(right, LeftW + Tokens.Space3, 0, 0, 0);
            _bodyArea = Ui.Node("ContentArea", right);
            Ui.Stretch(_bodyArea, 0, 0, 0, BubbleH + Tokens.Space2);
            var content = Ui.ScrollV(_bodyArea, Tokens.Space2, out _);
            _head = Ui.Node("Head", content);
            Ui.Row(_head, Tokens.Space3, TextAnchor.UpperLeft);
            Ui.Size(_head, null, 72);
            _rows = Ui.Node("Rows", content);
            Ui.Column(_rows, Tokens.Space2);

            // Bong bóng thoại phủ đáy cột phải; chạm để qua câu kế, câu cuối thì ẩn (S27 §8.3).
            var bubble = Ui.Image(right, "Bubble", Tokens.BgPanelOpaque, Tokens.RadiusL, raycast: true);
            _bubble = bubble.rectTransform;
            _bubble.anchorMin = new Vector2(0, 0);
            _bubble.anchorMax = new Vector2(1, 0);
            _bubble.pivot = new Vector2(0.5f, 0);
            _bubble.sizeDelta = new Vector2(0, BubbleH);
            _bubble.anchoredPosition = Vector2.zero;
            Ui.LiftShadow(bubble);
            UxId.Tag(bubble.gameObject, "story.bubble");
            _bubbleText = Ui.Text(_bubble, "Text", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Stretch(_bubbleText.rectTransform, 12, 12, 4, 4);
            var btn = bubble.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(NextBubble);
        }

        public override void Refresh()
        {
            _vm = StoryPresenter.Screen(Ctx.State, _chapter, _quest, Ctx.Now, Loc.Current, Ctx.Rules);
            _chrome.Title.text = _vm.TitleText;
            _chapterText.text = _vm.ChapterText;
            _chapter = _vm.ChapterId;

            var sb = new StringBuilder(_vm.ChapterId).Append(_vm.SelectedQuestId);
            foreach (var c in _vm.Chapters) sb.Append('|').Append(c.Done).Append(c.Dot).Append(c.Selected);
            foreach (var r in _vm.Rows) sb.Append('|').Append(r.State).Append(r.ProgressText).Append(r.Claim?.Pending);
            sb.Append(string.Join("/", _vm.Bubbles)).Append(string.Join("/", _vm.CompanionBubbles));
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            string bubbleKey = _vm.SelectedQuestId + string.Join("/", _vm.Bubbles) + string.Join("/", _vm.CompanionBubbles);
            if (bubbleKey != _bubbleKey)
            {
                _bubbleKey = bubbleKey;
                _bubbleIndex = 0;
                _bubbleHidden = false;
            }
            BuildChapters();
            BuildHead();
            BuildRows();
            ShowBubble();
        }

        void BuildChapters()
        {
            Pve.Clear(_chapters);
            foreach (var c in _vm.Chapters)
            {
                var card = Ui.Image(_chapters, "Chapter_" + c.ChapterId, c.Selected ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
                Ui.Size(card, null, ChapterH);
                UxId.Tag(card.gameObject, c.Done ? "story.chapter.done" : c.Dim ? "story.chapter.dim" : "story.chapter.card");
                var rt = card.rectTransform;
                if (c.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                var fg = c.Dim ? Tokens.TextTertiary : Tokens.TextPrimary;
                // Cỡ chữ thường: số chương và gợi ý chung một dòng để năm chương vừa một màn.
                bool compact = BottomCard.Beside;
                Ui.Column(rt, compact ? 2 : Tokens.Space1).padding = new RectOffset(12, 12, 8, 8);
                Ui.Text(rt, "Number", c.NumberText + (c.Done ? "  ✓" : "") + (compact && c.SuggestText != null ? " · " + c.SuggestText : ""), Tokens.TypeCaption, c.Done ? Tokens.SuccessText : Tokens.TextSecondary,
                    TextAnchor.MiddleLeft, true, FontStyle.Bold);
                Ui.Text(rt, "Name", c.NameText, Tokens.TypeBody, fg, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                if (c.SuggestText != null && !compact)
                    Ui.Text(rt, "Suggest", c.SuggestText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
                if (c.Dot)
                {
                    var dot = Ui.Image(rt, "Dot", Tokens.BrandPrimary, 5);
                    Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-10, -10), new Vector2(10, 10));
                    Ui.Le(dot).ignoreLayout = true;
                }
                string id = c.ChapterId;
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    _nextChapter = null;
                    if (id == _chapter) return;
                    _chapter = id;
                    _quest = null;
                    Refresh();
                });
            }
        }

        void BuildHead()
        {
            Pve.Clear(_head);
            var portrait = Ui.Image(_head, "Npc", Tokens.Pal("npc", "#4F7C93"), Tokens.RadiusL);
            Ui.Size(portrait, 72, 72);
            UxId.Tag(portrait.gameObject, "story.npc");
            var initial = Ui.Text(portrait.rectTransform, "Initial", _vm.NpcText.Substring(0, 1), Tokens.TypeDisplay, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(initial.rectTransform);
            var info = Ui.Node("Info", _head);
            Ui.Size(info, null, 0, 1);
            var col = Ui.Column(info, 2);
            col.childForceExpandHeight = false;
            Ui.Text(info, "Name", _vm.ChapterNameText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Text(info, "Npc", _vm.NpcText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Text(info, "Summary", _vm.SummaryText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            if (_vm.SuggestText != null) Ui.Text(info, "Suggest", _vm.SuggestText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
        }

        void LateUpdate()
        {
            if (_bubble == null || _bodyArea == null) return;
            float height = Ui.TextHeight(_bubbleText, Mathf.Max(1, _bubble.rect.width - 24), BubbleH - 8) + 8;
            _bubble.sizeDelta = new Vector2(0, height);
            _bodyArea.offsetMin = new Vector2(0, _bubble.gameObject.activeSelf ? height + Tokens.Space2 : 0);
        }

        void BuildRows()
        {
            Pve.Clear(_rows);
            // Một nút vàng mỗi màn: chỉ nhiệm vụ nhận được đầu tiên; các dòng sau là viên kem.
            _primaryUsed = false;
            foreach (var r in _vm.Rows) AddRow(r);
        }

        /// <summary>Danh sách đang dựng đã có nút Nhận màu vàng.</summary>
        bool _primaryUsed;

        void AddRow(QuestRowVM r)
        {
            bool dim = r.State == QuestRowState.Claimed || r.State == QuestRowState.Locked;
            bool selected = r.QuestId == _vm.SelectedQuestId;
            var row = Ui.Image(_rows, "Row_" + r.QuestId, selected ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
            Ui.Size(row, null, RowH);
            UxId.Tag(row.gameObject, "story.row");
            var rt = row.rectTransform;
            if (selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
            string id = r.QuestId;
            var select = row.gameObject.AddComponent<Button>();
            select.transition = Selectable.Transition.None;
            select.onClick.AddListener(() =>
            {
                if (id == _quest) return;
                _nextChapter = null;
                _quest = id;
                Refresh();
            });

            // Một hàng: nội dung + thanh · thưởng · nút hoặc trạng thái (như màn Nhiệm vụ); chữ phóng to thì xếp dọc.
            bool beside = BottomCard.Beside;
            var text = rt;
            if (beside)
            {
                Ui.Row(rt, Tokens.Space3).padding = new RectOffset(12, 12, 6, 6);
                text = Ui.Node("Content", rt);
                Ui.Column(text, 2);
                Ui.Le(text).flexibleWidth = 1;
            }
            else Ui.Column(rt, Tokens.Space1).padding = new RectOffset(12, 12, 8, 8);
            Ui.Text(text, "Name", r.NameText, Tokens.TypeBody, dim ? Tokens.TextSecondary : Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Text(text, "Desc", r.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            var progress = Ui.Node("Progress", text);
            Ui.Row(progress, Tokens.Space2);
            Ui.Size(progress, null, 16);
            var bar = Ui.Bar(progress, "Bar", r.State == QuestRowState.Claimable ? Tokens.SuccessText : Tokens.BrandPrimary, 8);
            Ui.Size(bar, null, 8, 1);
            bar.Set(r.Progress01);
            var pt = Ui.Text(progress, "Value", r.ProgressText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            Ui.Size(pt, Mathf.Max(48, pt.preferredWidth), 16);
            var foot = rt;
            var rewards = Ui.Node("Rewards", foot);
            if (beside) Ui.Row(rewards, 0);
            else Ui.WrapRow(rewards, Tokens.Space2);
            foreach (var reward in r.Rewards) QuestScreen.AddReward(rewards, reward, dim);

            if (r.Claim != null)
            {
                bool primary = !_primaryUsed;
                _primaryUsed = true;
                var claim = Ui.Button(foot, primary ? ButtonKind.Primary : ButtonKind.Secondary, r.Claim.LabelText, "story.row.claim");
                ActionBinder.Apply(claim, r.Claim);
                Ui.Size(claim, beside ? 120 : (float?)null, primary ? Tokens.TouchPrimary : Tokens.TouchMin);
                BottomCard.Slim(claim, primary ? 6 : 3);
                var action = r.Claim;
                claim.Clicked += () => Claim(action, id, claim);
            }
            else if (r.Go != null)
            {
                var go = Ui.Button(foot, ButtonKind.Secondary, r.Go.LabelText, "story.row.go");
                Ui.Size(go, beside ? 120 : (float?)null, Tokens.TouchMin);
                BottomCard.Slim(go, 3);
                string target = r.Go.Target;
                go.Clicked += () => { Ctx.Root.CloseAllScreens(); Ctx.Root.Open(target); };
            }
            else
            {
                string label = r.State == QuestRowState.Claimed ? "✓" : "🔒 " + r.LockText;
                var state = Ui.Text(rt, "State", label, Tokens.TypeCaption,
                    r.State == QuestRowState.Claimed ? Tokens.SuccessText : Tokens.TextTertiary, beside ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true);
                if (beside) Ui.Size(state, 96, 24);
                UxId.Tag(state.gameObject, r.State == QuestRowState.Claimed ? "story.row.done" : "story.row.locked");
            }
        }

        /// <summary>Nhận → NPC đọc thoại kết thúc; nhiệm vụ cuối chương: "Hết chương n", đọc hết thoại rồi sang chương kế (S27 §5).</summary>
        void Claim(ActionVM a, string questId, UiButton source)
        {
            string chapter = _chapter;
            ActionBinder.Run(Ctx, a, _ =>
            {
                _quest = questId;
                var cat = Ctx.Rules.Story;
                var ch = cat.Chapter(chapter);
                if (ch != null && StoryPresenter.ChapterDone(Ctx.State, ch))
                {
                    Ctx.Root.Toast(Loc.Format("ui.story.chapter_done", ("n", ch.Number.ToString())), ToastKind.Success);
                    int i = cat.Chapters.IndexOf(ch);
                    if (i + 1 < cat.Chapters.Count) _nextChapter = cat.Chapters[i + 1].Id;
                }
                Refresh();
            }, source);
        }

        void ShowBubble()
        {
            int npc = _vm.Bubbles.Count;
            bool show = !_bubbleHidden && _bubbleIndex < npc + _vm.CompanionBubbles.Count;
            _bubble.gameObject.SetActive(show);
            if (!show) return;
            _bubbleText.text = _bubbleIndex < npc
                ? _vm.BubbleSpeaker + ": " + _vm.Bubbles[_bubbleIndex]
                : _vm.CompanionSpeaker + ": " + _vm.CompanionBubbles[_bubbleIndex - npc];
        }

        void NextBubble()
        {
            _bubbleIndex++;
            if (_bubbleIndex >= _vm.Bubbles.Count + _vm.CompanionBubbles.Count)
            {
                _bubbleHidden = true;
                if (_nextChapter != null)
                {
                    _chapter = _nextChapter;
                    _nextChapter = null;
                    _quest = null;
                    Refresh();
                    return;
                }
            }
            ShowBubble();
        }
    }
}
