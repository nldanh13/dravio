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
    /// nhiệm vụ đang chọn, chạm để qua. Deeplink: <c>story</c>, <c>story?chapter=CHP_x</c>.
    /// </summary>
    public sealed class StoryScreen : ViewBase
    {
        const float LeftW = 240, ChapterH = 88, RowH = 72, BubbleH = 56;

        ScreenChrome _chrome;
        Text _chapterText;
        RectTransform _chapters, _head, _rows, _bubble;
        Text _bubbleText;
        string _chapter, _quest, _signature, _bubbleKey;
        int _bubbleIndex;
        bool _bubbleHidden;
        StoryScreenVM _vm;

        protected override void Build()
        {
            _chapter = Link.Arg("chapter");
            _chrome = ScreenChrome.Build((RectTransform)transform, "story", Ctx.Root);
            _chapterText = Ui.Text(_chrome.TopRight, "Chapter", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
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
            _head = Ui.Node("Head", right);
            _head.anchorMin = new Vector2(0, 1);
            _head.anchorMax = new Vector2(1, 1);
            _head.pivot = new Vector2(0.5f, 1);
            _head.sizeDelta = new Vector2(0, 96);
            _head.anchoredPosition = Vector2.zero;
            var area = Ui.Node("Rows", right);
            Ui.Stretch(area, 0, 0, 96 + Tokens.Space2, 0);
            _rows = Ui.ScrollV(area, Tokens.Space2, out _);

            // Bong bóng thoại phủ đáy cột phải; chạm để qua câu kế, câu cuối thì ẩn (S27 §8.3).
            var bubble = Ui.Image(right, "Bubble", Tokens.BgPanelOpaque, Tokens.RadiusL, raycast: true);
            _bubble = bubble.rectTransform;
            _bubble.anchorMin = new Vector2(0, 0);
            _bubble.anchorMax = new Vector2(1, 0);
            _bubble.pivot = new Vector2(0.5f, 0);
            _bubble.sizeDelta = new Vector2(0, BubbleH);
            _bubble.anchoredPosition = Vector2.zero;
            Ui.Ring(_bubble, "Outline", Tokens.BrandPrimary, Tokens.RadiusL, 1);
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
            sb.Append(string.Join("/", _vm.Bubbles));
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            string bubbleKey = _vm.SelectedQuestId + string.Join("/", _vm.Bubbles);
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
                var num = Ui.Text(rt, "Number", c.NumberText + (c.Done ? "  ✓" : ""), Tokens.TypeCaption, c.Done ? Tokens.SuccessText : Tokens.TextSecondary,
                    TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(num.rectTransform, Ui.TopLeft, new Vector2(12, -8), new Vector2(LeftW - 24, 18));
                var name = Ui.Text(rt, "Name", c.NameText, Tokens.TypeBody, fg, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(12, -28), new Vector2(LeftW - 24, 24));
                if (c.SuggestText != null)
                {
                    var hint = Ui.Text(rt, "Suggest", c.SuggestText, Tokens.TypeCaption, Tokens.TextTertiary);
                    Ui.Place(hint.rectTransform, Ui.BottomLeft, new Vector2(12, 8), new Vector2(LeftW - 24, 18));
                }
                if (c.Dot)
                {
                    var dot = Ui.Image(rt, "Dot", Tokens.BrandPrimary, 5);
                    Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-10, -10), new Vector2(10, 10));
                }
                string id = c.ChapterId;
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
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
            Ui.Place(portrait.rectTransform, Ui.MiddleLeft, Vector2.zero, new Vector2(96, 96));
            UxId.Tag(portrait.gameObject, "story.npc");
            var initial = Ui.Text(portrait.rectTransform, "Initial", _vm.NpcText.Substring(0, 1), Tokens.TypeDisplay, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(initial.rectTransform);
            var info = Ui.Node("Info", _head);
            Ui.Stretch(info, 96 + Tokens.Space3, 0, 0, 0);
            var col = Ui.Column(info, 2);
            col.childForceExpandHeight = false;
            Ui.Text(info, "Name", _vm.ChapterNameText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Text(info, "Npc", _vm.NpcText, Tokens.TypeCaption, Tokens.TextSecondary);
            Ui.Text(info, "Summary", _vm.SummaryText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            if (_vm.SuggestText != null) Ui.Text(info, "Suggest", _vm.SuggestText, Tokens.TypeCaption, Tokens.TextTertiary);
        }

        void BuildRows()
        {
            Pve.Clear(_rows);
            foreach (var r in _vm.Rows) AddRow(r);
            // Chừa chỗ để bong bóng không che dòng cuối.
            var pad = Ui.Node("Pad", _rows);
            Ui.Size(pad, null, BubbleH);
        }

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
                _quest = id;
                Refresh();
            });

            float rightW;
            if (r.Claim != null)
            {
                var claim = Ui.Button(rt, ButtonKind.Primary, r.Claim.LabelText, "story.row.claim");
                ActionBinder.Apply(claim, r.Claim);
                Ui.FitWidth(claim, 96);
                var size = ((RectTransform)claim.transform).sizeDelta;
                Ui.Place((RectTransform)claim.transform, Ui.MiddleRight, new Vector2(-4, 0), size);
                rightW = size.x + 8;
                var a = r.Claim;
                claim.Clicked += () => Claim(a, id);
            }
            else if (r.Go != null)
            {
                var go = Ui.Button(rt, ButtonKind.Secondary, r.Go.LabelText, "story.row.go");
                Ui.FitWidth(go, 96);
                var size = ((RectTransform)go.transform).sizeDelta;
                Ui.Place((RectTransform)go.transform, Ui.MiddleRight, new Vector2(-12, 0), size);
                rightW = size.x + 16;
                string target = r.Go.Target;
                go.Clicked += () =>
                {
                    Ctx.Root.CloseAllScreens();
                    Ctx.Root.Open(target);
                };
            }
            else
            {
                string label = r.State == QuestRowState.Claimed ? "✓" : "🔒 " + r.LockText;
                var t = Ui.Text(rt, "State", label, Tokens.TypeCaption, r.State == QuestRowState.Claimed ? Tokens.SuccessText : Tokens.TextTertiary,
                    TextAnchor.MiddleRight, true);
                UxId.Tag(t.gameObject, r.State == QuestRowState.Claimed ? "story.row.done" : "story.row.locked");
                Ui.Place(t.rectTransform, Ui.MiddleRight, new Vector2(-12, 0), new Vector2(128, 48));
                rightW = 144;
            }

            var rewards = Ui.Node("Rewards", rt);
            Ui.Row(rewards, Tokens.Space2, TextAnchor.MiddleRight);
            float rw = r.Rewards.Count * 64;
            Ui.Place(rewards, Ui.MiddleRight, new Vector2(-rightW, 0), new Vector2(rw, 40));
            foreach (var w in r.Rewards) QuestScreen.AddReward(rewards, w, dim);

            var mid = Ui.Node("Text", rt);
            mid.anchorMin = Vector2.zero;
            mid.anchorMax = Vector2.one;
            mid.offsetMin = new Vector2(12, 6);
            mid.offsetMax = new Vector2(-(rightW + rw + 8), -6);
            Ui.Column(mid, 2);
            var name = Ui.Text(mid, "Name", r.NameText, Tokens.TypeBody, dim ? Tokens.TextSecondary : Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Size(name, null, 22);
            var desc = Ui.Text(mid, "Desc", r.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Size(desc, null, 16);
            var progress = Ui.Node("Progress", mid);
            Ui.Row(progress, Tokens.Space2);
            Ui.Size(progress, null, 16);
            var bar = Ui.Bar(progress, "Bar", r.State == QuestRowState.Claimable ? Tokens.SuccessText : Tokens.BrandPrimary, 8);
            Ui.Size(bar, null, 8, 1);
            bar.Set(r.Progress01);
            var pt = Ui.Text(progress, "Value", r.ProgressText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            Ui.Size(pt, 96, 16);
        }

        /// <summary>Nhận → NPC đọc thoại kết thúc; nhiệm vụ cuối chương: "Hết chương n" rồi sang chương kế (S27 §5).</summary>
        void Claim(ActionVM a, string questId)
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
                    if (i + 1 < cat.Chapters.Count)
                    {
                        _chapter = cat.Chapters[i + 1].Id;
                        _quest = null;
                    }
                }
                Refresh();
            });
        }

        void ShowBubble()
        {
            bool show = !_bubbleHidden && _bubbleIndex < _vm.Bubbles.Count;
            _bubble.gameObject.SetActive(show);
            if (show) _bubbleText.text = _vm.BubbleSpeaker + ": " + _vm.Bubbles[_bubbleIndex];
        }

        void NextBubble()
        {
            _bubbleIndex++;
            if (_bubbleIndex >= _vm.Bubbles.Count) _bubbleHidden = true;
            ShowBubble();
        }
    }
}
