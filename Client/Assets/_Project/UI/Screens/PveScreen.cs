using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Bản đồ màn PvE, mẫu K3 (S40, UX08 D1). Trái: bản đồ đảo vẽ tay, 20 nút màn 56 dp theo đường rắn 5 × 4, nối bằng nét đứt cong.
    /// Bản đồ và thẻ màn cuộn độc lập, nhãn trạng thái và nội dung thẻ tăng chiều cao theo chữ.
    /// Ghim dưới thẻ: Đánh nhanh (viên kem) và Chuẩn bị (nút vàng mật ong duy nhất của màn, đặc tả đợt 6). Deeplink: <c>pve?stage=PVE_00n</c>.
    /// </summary>
    public sealed class PveScreen : ViewBase
    {
        const int Cols = 5, Rows = 4;
        const float NodeSize = 56, MarkSize = 20, PrepareH = 52, LinkBend = 14, LinkStroke = 4;

        ScreenChrome _chrome;
        RectTransform _map, _mapArea, _card, _cardList;
        float _mapFloor, _mapHeight;
        ScrollRect _mapScroll;
        UiButton _quick, _prepare;
        string _selected, _signature;
        PveMapVM _vm;
        bool _focusPending;
        Coroutine _focusRoutine;

        protected override void Build()
        {
            _selected = Link.Arg("stage");
            _chrome = ScreenChrome.Build((RectTransform)transform, "pve", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.pve.title");
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (Ctx.Campaign && Ctx.GameState == null && Ctx.State.Account.TutorialDone)
            {
                var history = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, Loc.Get("ui.pve.history"), "pve.history");
                Ui.FitWidth(history, 120);
                history.Clicked += () => Ctx.Root.Open("battle_history");
            }
#endif

            var mapArea = Ui.Node("MapArea", _chrome.Body);
            mapArea.anchorMin = Vector2.zero;
            mapArea.anchorMax = new Vector2(0.60f, 1);
            mapArea.offsetMin = Vector2.zero;
            mapArea.offsetMax = new Vector2(-Tokens.Space2, 0);
            _mapArea = mapArea;
            var mapContent = Ui.ScrollV(mapArea, 0, out _mapScroll);
            // Tranh bản đồ cắt gọn trong khung gỗ, không mờ mép như danh sách chữ.
            var clip = _mapScroll.viewport.GetComponent<RectMask2D>();
            clip.padding = Vector4.zero;
            clip.softness = Vector2Int.zero;
            _map = Ui.Node("Map", mapContent);
            var island = Ui.Image(_map, "Island", Color.white);
            island.sprite = SpriteFactory.IslandMap();
            Ui.Stretch(island.rectTransform);
            Ui.Ring(mapArea, "MapFrame", Tokens.FrameWood, Tokens.RadiusS, 3);
            UxId.Tag(_map.gameObject, "pve.map");

            var card = Ui.Panel(_chrome.Body, "Card", Tokens.RadiusL);
            _card = card.rectTransform;
            _card.anchorMin = new Vector2(0.60f, 0);
            _card.anchorMax = Vector2.one;
            _card.offsetMin = new Vector2(Tokens.Space2, 0);
            _card.offsetMax = Vector2.zero;
            UxId.Tag(card.gameObject, "pve.card");
            var area = Ui.Node("List", _card);
            Ui.Stretch(area, 12, 12, 12, 8);
            Ui.Column(area, Tokens.Space1);
            // Chỉ phần thông tin và thưởng cuộn; chân thẻ là khối riêng nên hai nút luôn đứng yên ở đáy.
            var details = Ui.Node("Details", area);
            Ui.Le(details).flexibleHeight = 1;
            var cardContent = Ui.ScrollV(details, Tokens.Space2, out _);
            _cardList = Ui.Node("Values", cardContent);
            Ui.Column(_cardList, Tokens.Space2);
            var footer = Ui.Node("Footer", area);
            Ui.Column(footer, Tokens.Space1);
            Ui.Le(footer).flexibleHeight = 0;
            UxId.Tag(footer.gameObject, "pve.card.footer");
            var rule = Ui.Image(footer, "Rule", Ui.SoftStroke);
            Ui.Size(rule, null, 1);
            Ui.Le(rule).preferredHeight = 1;
            _quick = Ui.Button(footer, ButtonKind.Secondary, "", "pve.quick");
            Ui.Size(_quick, null, Tokens.TouchMin);
            _quick.Clicked += Quick;
            _prepare = Ui.Button(footer, ButtonKind.Primary, "", "pve.prepare", new Vector2(176, PrepareH));
            Ui.Size(_prepare, null, PrepareH);
            _prepare.Clicked += () => ActionBinder.Run(Ctx, _vm?.Card?.Prepare);
        }

        void OnEnable()
        {
            // AddComponent enables the view before ViewBase.Init builds it.
            if (_map == null) return;
            Refresh();
            ScheduleFocus();
        }

        void OnDisable()
        {
            if (_focusRoutine == null) return;
            StopCoroutine(_focusRoutine);
            _focusRoutine = null;
        }

        public override void Refresh()
        {
            // UiRoot broadcasts receipt/time updates to all stacked screens,
            // including the inactive map beneath a battle replay.
            if (!isActiveAndEnabled || _map == null) return;
            _vm = PvePresenter.Map(Ctx.State, _selected, Ctx.Now, Loc.Current, Ctx.Rules);
            var c = _vm.Card;
            ActionBinder.Apply(_prepare, c.Prepare);
            _quick.gameObject.SetActive(c.Quick != null);
            if (c.Quick != null) ActionBinder.Apply(_quick, c.Quick);

            string sig = Signature(_vm);
            if (sig == _signature) return;
            _signature = sig;
            BuildMap();
            BuildCard(c);
        }

        static string Signature(PveMapVM vm)
        {
            var sb = new StringBuilder();
            foreach (var n in vm.Nodes) sb.Append(n.StageId).Append(n.State).Append(n.Selected).Append('|');
            var c = vm.Card;
            sb.Append(c.StageId).Append(c.FirstWinClaimed).Append(c.RepeatLeftText).Append(c.LockText);
            return sb.ToString();
        }

        static Vector2 Cell(int index)
        {
            // Đường rắn: hàng chẵn trái → phải, hàng lẻ phải → trái; màn 1 ở góc dưới trái, đi lên.
            int row = index / Cols, col = index % Cols;
            if (row % 2 == 1) col = Cols - 1 - col;
            return new Vector2((col + 0.5f) / Cols, (row + 0.5f) / Rows);
        }

        /// <summary>
        /// Nút đầu mỗi hàng (6, 11, 16) có vạch dọc đi vào từ dưới. Trả về phía trong bản đồ (−1 trái, 1 phải) để nhãn khóa
        /// đứng lệch khỏi vạch; 0 = nút thường, nhãn ở giữa.
        /// </summary>
        static int TurnSide(int index) => index == 0 || index % Cols != 0 ? 0 : index / Cols % 2 == 1 ? -1 : 1;

        /// <summary>Kem ngả xám cho phần chưa mở của bản đồ; số lớn hơn thì đậm hơn.</summary>
        static Color LockedTone(float strength) => Color.Lerp(Tokens.BgPanelOpaque, Tokens.TextTertiary, strength);

        void BuildMap()
        {
            // Giữ tranh nền, chỉ dựng lại mốc và đường nối.
            for (int i = _map.childCount - 1; i > 0; i--)
            {
                var old = _map.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
            float captionHeight = 0;
            for (int i = 0; i < _vm.Nodes.Count; i++)
                captionHeight = Mathf.Max(captionHeight, AddNode(_vm.Nodes[i], Cell(i), TurnSide(i)));
            // Every row holds a node plus its complete lock caption. Nodes sit above the
            // row centre by half a caption, so four rows fit a 16:9 screen; long
            // captions make the diagram scroll rather than clip.
            float lift = captionHeight / 2f;
            _mapFloor = Rows * (NodeSize + captionHeight + Tokens.Space2);
            FitMap();
            foreach (Transform node in _map)
                if (node.gameObject.activeSelf && node.name != "Island") ((RectTransform)node).anchoredPosition = new Vector2(0, lift);
            for (int i = 1; i < _vm.Nodes.Count; i++) AddLink(i, lift);
            _focusPending = true;
            ScheduleFocus();
        }

        /// <summary>Bản đồ cao ít nhất bằng khung: màn cao không để hở một dải trống dưới tranh.</summary>
        void FitMap()
        {
            _mapHeight = _mapArea.rect.height;
            Ui.Size(_map, null, Mathf.Max(_mapFloor, _mapHeight));
        }

        void LateUpdate()
        {
            if (_mapArea != null && _mapFloor > 0 && !Mathf.Approximately(_mapArea.rect.height, _mapHeight)) FitMap();
        }

        /// <summary>
        /// Đường mòn nét đứt từ mốc trước tới mốc này. Khung của đường chỉ nằm giữa hai mép mốc; đoạn ngang uốn lên xuống luân phiên,
        /// đoạn dọc uốn ra phía mép bản đồ nên không chạm nhãn khóa (nhãn đứng lệch vào trong).
        /// </summary>
        void AddLink(int index, float lift)
        {
            Vector2 a = Cell(index - 1), b = Cell(index);
            Color ink = _vm.Nodes[index - 1].State == PveNodeState.Won ? Tokens.BrandPrimary : Tokens.FrameWoodDark;
            if (_vm.Nodes[index - 1].State != PveNodeState.Won) ink.a = 0.55f;
            const float trim = NodeSize - 2;
            bool flat = Mathf.Approximately(a.y, b.y);
            // Điểm uốn ở 2 lần độ cong: đỉnh của đường cong bậc hai nằm giữa hai đầu và điểm uốn.
            DashedPath path;
            if (flat)
            {
                bool up = index % 2 == 1;
                float from = b.x > a.x ? 0 : 1, rest = up ? 0 : 1;
                path = DashedPath.Create(_map, "Link", ink, LinkStroke, new Vector2(from, rest), new Vector2(0.5f, up ? 1.6f : -0.6f), new Vector2(1 - from, rest));
            }
            else
            {
                float rest = TurnSide(index) > 0 ? 1 : 0;
                path = DashedPath.Create(_map, "Link", ink, LinkStroke, new Vector2(rest, 0), new Vector2(rest > 0 ? -0.6f : 1.6f, 0.5f), new Vector2(rest, 1));
            }
            var rt = path.rectTransform;
            rt.anchorMin = Vector2.Min(a, b);
            rt.anchorMax = Vector2.Max(a, b);
            rt.pivot = Ui.Center;
            rt.sizeDelta = flat ? new Vector2(-trim, LinkBend) : new Vector2(LinkBend, -trim);
            float side = LinkBend / 2f;
            rt.anchoredPosition = flat ? new Vector2(0, lift + (index % 2 == 1 ? side : -side))
                : new Vector2(-TurnSide(index) * side, lift);
            rt.SetSiblingIndex(1);
        }

        void ScheduleFocus()
        {
            if (_focusPending && _focusRoutine == null && isActiveAndEnabled)
                _focusRoutine = StartCoroutine(FocusSelectedNode());
        }

        IEnumerator FocusSelectedNode()
        {
            // The route opens at the selected stage even when large text makes
            // the bottom-up map taller than its viewport. Wait for its layout.
            yield return null;
            _focusRoutine = null;
            if (!isActiveAndEnabled) yield break;
            _focusPending = false;
            if (_map == null || _mapScroll == null) yield break;
            int index = _vm.Nodes.FindIndex(n => n.Selected);
            if (index < 0) yield break;
            float viewportHeight = _mapScroll.viewport.rect.height;
            float travel = _mapScroll.content.rect.height - viewportHeight;
            if (travel <= 0) yield break;
            _mapScroll.verticalNormalizedPosition = Mathf.Clamp01(
                (_map.rect.height * Cell(index).y - viewportHeight / 2f) / travel);
        }

        float AddNode(PveNodeVM n, Vector2 at, int captionSide)
        {
            Color fill = n.State == PveNodeState.Won ? Tokens.SuccessBg
                : n.State == PveNodeState.Next ? Tokens.BrandPrimary
                : n.State == PveNodeState.Open ? Tokens.BgRaised : LockedTone(0.16f);
            var node = Ui.Image(_map, "Node_" + n.StageId, fill, NodeSize / 2, raycast: true);
            var rt = node.rectTransform;
            rt.anchorMin = rt.anchorMax = at;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(NodeSize, NodeSize);
            rt.anchoredPosition = Vector2.zero;
            UxId.Tag(node.gameObject, "pve.node." + n.StageId);
            Ui.Bevel(node, Color.Lerp(fill, Tokens.FrameWoodDark, 0.6f));
            if (n.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, NodeSize / 2, 3);
            else if (n.State == PveNodeState.Locked) Ui.Ring(rt, "LockedRim", LockedTone(0.3f), NodeSize / 2, 1.5f);

            var num = Ui.Text(rt, "Number", n.NumberText, Tokens.TypeHeading,
                n.State == PveNodeState.Locked ? Tokens.TextDisabled : Tokens.On(fill, n.State == PveNodeState.Next ? Tokens.TextOnBrand : Tokens.TextPrimary),
                TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(num.rectTransform);
            var notes = Ui.Node("Notes", rt);
            // Nhãn lệch: mép gần của nhãn cách trục vạch dọc 6 dp.
            Ui.Place(notes, Ui.TopCenter, new Vector2(captionSide * (NodeSize / 2 + 6), -(NodeSize + 4)), new Vector2(NodeSize, 0));
            Ui.Column(notes, Tokens.Space1, TextAnchor.UpperCenter);
            notes.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            float captionHeight = 0;
            // Đã thắng và trùm là dấu nhỏ ở góc nút, không chiếm dòng dưới nút.
            if (n.State == PveNodeState.Won) Mark(rt, "Won", "✓", Tokens.SuccessText, Tokens.BgPanelOpaque, Ui.BottomRight);
            if (n.Boss) Mark(rt, "Boss", "★", Tokens.DangerBg, Tokens.On(Tokens.DangerBg, Tokens.TextPrimary), Ui.TopRight);
            if (n.LockText != null)
            {
                // Nhãn có nền kem: đọc rõ dù nằm trên cỏ, cát hay biển.
                var tag = Ui.Image(notes, "Lock", Tokens.BgPanelOpaque, 8);
                Ui.Column(tag.rectTransform, 0).padding = new RectOffset(4, 4, 1, 1);
                var text = Ui.Text(tag.rectTransform, "Text", n.LockText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                captionHeight += Ui.TextHeight(text, NodeSize - 8) + 2 + Tokens.Space1;
            }
            var btn = node.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            string id = n.StageId;
            btn.onClick.AddListener(() =>
            {
                if (_selected == id) return;
                _selected = id;
                Refresh();
            });
            return captionHeight;
        }

        static void Mark(RectTransform node, string name, string glyph, Color fill, Color ink, Vector2 corner)
        {
            float size = MarkSize * Mathf.Max(1f, DisplaySettings.TextScale);
            var mark = Ui.Image(node, name, fill);
            mark.sprite = SpriteFactory.Circle();
            mark.type = Image.Type.Simple;
            Ui.Place(mark.rectTransform, corner, new Vector2(4, corner.y > 0.5f ? 4 : -4), new Vector2(size, size));
            var text = Ui.Text(mark.rectTransform, "Glyph", glyph, Tokens.TypeCaption, ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(text.rectTransform);
        }

        void BuildCard(PveCardVM c)
        {
            Pve.Clear(_cardList);
            var title = Ui.Text(_cardList, "Title", c.TitleText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(title.gameObject, "pve.card.title");
            if (!string.IsNullOrEmpty(c.DescText)) Ui.Text(_cardList, "Desc", c.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            if (c.LockText != null) Ui.Text(_cardList, "Lock", c.LockText, Tokens.TypeBody, Tokens.Warning, TextAnchor.MiddleLeft, true);

            Pve.Enemies(_cardList, c.Enemies, c.BossText, 48);
            var suggest = Ui.Text(_cardList, "Suggest", c.SuggestText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            UxId.Tag(suggest.gameObject, "pve.card.suggest");
            Ui.Text(_cardList, "Win", c.WinText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);

            Pve.Header(_cardList, Loc.Get("ui.pve.first_win"), c.FirstWinClaimed ? Loc.Get("ui.pve.first_claimed") : null);
            Pve.Rewards(_cardList, c.FirstWin, c.FirstWinClaimed, "pve.card.first_win");
            Pve.Header(_cardList, c.RepeatLeftText, null);
            Pve.Rewards(_cardList, c.Repeat, false, "pve.card.repeat");
        }

        void Quick()
        {
            var a = _vm?.Card?.Quick;
            if (a == null) return;
            if (a.Endpoint == null) { ActionBinder.Run(Ctx, a); return; }
            Pve.Fight(Ctx, a, null);
        }
    }

    /// <summary>
    /// Chuẩn bị trận, mẫu K3 (S41, UX08 D2). Trái: 5 ô đội (Trước 3 · Sau 2), hàng chọn rồng theo cấp; rồng không dùng được
    /// mờ kèm một lý do. Phải: kẻ địch, phản ứng, đề xuất, chiến thuật (chạm đổi vòng), cảnh báo ít rồng, Điền đội lần trước, luyện kỹ năng;
    /// nút vàng duy nhất Bắt đầu trận (64) ghim dưới khung.
    /// <c>pve_prep?stage=PVE_001&amp;dragon=…&amp;parent=…</c> opens the family chosen on the growth screen.
    /// </summary>
    public sealed class PvePrepScreen : ViewBase
    {
        const float SlotH = 112, RowH = 56, SlotArt = 48, RowArt = 48;
        /// <summary>Bề ngang chữ trong một thẻ ô ở màn 16:9 (thẻ ~80 dp trừ lề).</summary>
        const float SlotTextWidth = 68;
        /// <summary>Dải dưới hàng ô cho tối đa 2 đường nối phản ứng (EMOTIONAL_REWARD_V1 §3).</summary>
        const float LinkH = 20, LinkStep = 8, LinkThick = 3;
        /// <summary>Dải sáng chạy từ ô này sang ô kia khi vừa mở phản ứng mới.</summary>
        const float LinkRunSeconds = 0.3f;

        ScreenChrome _chrome;
        RectTransform _slots, _links, _roster, _side;
        GameObject _guide;
        readonly RectTransform[] _slotCards = new RectTransform[PveCatalog.TeamMax];
        readonly List<LinkView> _linkViews = new List<LinkView>();
        sealed class LinkView
        {
            public int From, To, Lane;
            public RectTransform TickA, TickB, Bar;
        }
        /// <summary>Phản ứng đã thấy ở lần dựng trước: chỉ phản ứng vừa mở mới chạy hiệu ứng. Null = lần dựng đầu.</summary>
        HashSet<string> _seenReactions;
        readonly HashSet<string> _freshReactions = new HashSet<string>();
        UiButton _fight;
        string _signature;
        PveSquadDraft _draft;
        RectTransform _family;
        IslandPairStage _portrait;
        string _familyKey;
        float _started;
        PrepScreenVM _vm;
        string[] _suggested;

        public override DeepLink RebuildLink => _draft?.RebuildLink() ?? Link;

        protected override void Build()
        {
            _draft = new PveSquadDraft(Ctx.State, Link, Ctx.Now, Ctx.Rules);

            _chrome = ScreenChrome.Build((RectTransform)transform, "pve_prep", Ctx.Root);

            var left = Ui.Node("Left", _chrome.Body);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(0.60f, 1);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-Tokens.Space2, 0);
            var leftContent = Ui.ScrollV(left, Tokens.Space1, out _);
            _family = Ui.Node("Together", leftContent);
            Ui.Column(_family, Tokens.Space1);
            _slots = Ui.Node("Slots", leftContent);
            UxId.Tag(_slots.gameObject, "prep.slots");
            // Năm thẻ cao bằng thẻ dài nhất: tên hay lý do xuống dòng thì cả hàng cùng cao thêm.
            Ui.Row(_slots, Tokens.Space2, TextAnchor.LowerLeft).childForceExpandHeight = true;
            _links = Ui.Node("Links", leftContent);
            Ui.Size(_links, null, LinkH);
            UxId.Tag(_links.gameObject, "prep.reaction_links");
            _guide = Ui.Text(leftContent, "Guide", Loc.Get("ui.prep.field_guide"), Tokens.TypeCaption, Tokens.TextSecondary,
                TextAnchor.UpperLeft, true).gameObject;
            _roster = Ui.Node("Roster", leftContent);
            Ui.Column(_roster, Tokens.Space1);
            UxId.Tag(_roster.gameObject, "prep.roster");

            var side = Ui.Panel(_chrome.Body, "Side", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(0.60f, 0);
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(Tokens.Space2, 0);
            srt.offsetMax = Vector2.zero;
            var controls = Ui.Stretch(Ui.Node("Controls", srt), 12, 12, 12, 12);
            Ui.Column(controls, Tokens.Space2);
            var sideArea = Ui.Node("List", controls);
            Ui.Le(sideArea).flexibleHeight = 1;
            var sideContent = Ui.ScrollV(sideArea, Tokens.Space2, out _);
            _side = Ui.Node("Values", sideContent);
            Ui.Column(_side, Tokens.Space2);
            _fight = Ui.Button(controls, ButtonKind.Primary, "", "prep.fight");
            Ui.Size(_fight, null, Tokens.TouchPrimary);
            _fight.Clicked += Fight;
        }

        void Fight()
        {
            if (!isActiveAndEnabled || !_fight.Interactable) return;
            string shown = _vm?.Fight.Payload;
            Refresh();
            // A roster transfer between the last frame and the tap can remove
            // a member. Let the player review the updated team before sending.
            if (shown != _vm.Fight.Payload)
            {
                Ctx.Root.Toast(Loc.Get("error.LINEUP_INVALID"), ToastKind.Info);
                return;
            }
            Pve.Fight(Ctx, _vm.Fight, OnResultTarget);
        }

        public override void Refresh()
        {
            _vm = _draft.Preview(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules);
            _chrome.Title.text = _vm.TitleText;
            // Đã đánh ít nhất một trận thì đã biết xếp đội: bỏ dòng nhắc.
            _guide.SetActive(Ctx.State.Pve.LastStage == null);
            ActionBinder.Apply(_fight, _vm.Fight);

            var sb = new StringBuilder(_vm.TacticsText);
            sb.Append('|').Append(_draft.RecordNoticeKey).Append(_draft.MissingDragons);
            foreach (var d in _vm.Slots) sb.Append('|').Append(d?.DragonId).Append(d?.ReasonText);
            foreach (var d in _vm.Roster)
            {
                var dragon = Ctx.State.Dragon(d.DragonId);
                sb.Append('|').Append(d.DragonId).Append(d.Eligible).Append(d.ReasonText)
                    .Append(d.NameText).Append(d.LevelText).Append(d.HpText).Append(dragon.Age);
                foreach (var skill in dragon.Skills)
                    if (skill.Slot > 0) sb.Append('|').Append(skill.Id).Append(':').Append(skill.Slot).Append(':').Append(skill.Level);
            }
            _suggested = _draft.SuggestedAdditions(Ctx.State, Ctx.Now, Ctx.Rules);
            foreach (string id in _suggested) sb.Append('|').Append(id);
            sb.Append(_vm.AutoFill != null).Append(_vm.FewerText).Append(_vm.Fight.Pending)
                .Append(Ctx.State.Pending.Count).Append(Ctx.State.Account.TutorialDone);
            foreach (var h in _vm.Reactions) sb.Append('|').Append(h.ReactionId).Append(h.FromSlot).Append(h.ToSlot);
            sb.Append(_vm.MoreReactionsText);
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            TrackReactions();
            BuildFamily();
            BuildSlots();
            BuildLinks();
            BuildRoster();
            BuildSide();
        }

        void BuildFamily()
        {
            var parent = _draft.SelectedParent(Ctx.State);
            var child = parent != null ? Ctx.State.Dragon(_draft.FocusId) : null;
            string key = parent == null ? null : $"{parent.Id}/{parent.Age}/{child.Id}/{child.Age}";
            if (_portrait != null && key == _familyKey) return;
            ReleaseFamily();
            Pve.Clear(_family);
            _family.gameObject.SetActive(parent != null);
            if (parent == null || !isActiveAndEnabled) return;
            _familyKey = key;
            var host = Ui.Node("Family", _family);
            Ui.Size(host, null, 140);
            string Age(DragonState d) => d.Age == AgeStage.Adult ? "adult" : "juvenile";
            _portrait = new IslandPairStage(host, parent.SpeciesId, child.SpeciesId,
                parent.ElementPrimary, child.ElementPrimary, Age(parent), Age(child),
                parent.KnownGenes, child.KnownGenes);
            _started = Time.unscaledTime;
            string caption = Loc.Format("ui.prep.family", ("parent", DragonPresenter.DisplayName(parent, Loc.Current)),
                ("child", DragonPresenter.DisplayName(child, Loc.Current)));
            var label = Ui.Text(_family, "Family", caption, Tokens.TypeBody, Tokens.TextPrimary,
                TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UxId.Tag(label.gameObject, "prep.family");
        }

        void ReleaseFamily()
        {
            _portrait?.Dispose();
            _portrait = null;
        }

        void OnDisable() { ReleaseFamily(); _signature = null; }
        void OnEnable() => _signature = null;

        /// <summary>Đánh dấu phản ứng vừa mở so với lần dựng trước. Lần dựng đầu (đội lần trước) không chạy hiệu ứng.</summary>
        void TrackReactions()
        {
            _freshReactions.Clear();
            var now = new HashSet<string>();
            foreach (var h in _vm.Reactions)
            {
                now.Add(h.ReactionId);
                if (_seenReactions != null && !_seenReactions.Contains(h.ReactionId)) _freshReactions.Add(h.ReactionId);
            }
            _seenReactions = now;
        }

        Vector2 SlotBase(int slot)
        {
            var card = _slotCards[slot];
            var at = _links.InverseTransformPoint(card.TransformPoint(new Vector3(card.rect.center.x, card.rect.yMin, 0)));
            return new Vector2(at.x - _links.rect.xMin, at.y - _links.rect.yMax);
        }

        void LateUpdate()
        {
            _portrait?.Render(Time.unscaledTime - _started);
            // Use the laid-out card rectangles, not the old fixed 80dp stride.
            // This also keeps links attached after a viewport or text-scale change.
            if (_links == null) return;
            foreach (var link in _linkViews)
            {
                if (link.Bar == null || _slotCards[link.From] == null || _slotCards[link.To] == null) continue;
                Vector2 a = SlotBase(link.From), b = SlotBase(link.To);
                float y = -(4 + link.Lane * LinkStep);
                Ui.Place(link.TickA, Ui.TopLeft, new Vector2(a.x - LinkThick / 2f, a.y),
                    new Vector2(LinkThick, Mathf.Max(LinkThick, a.y - y + LinkThick)));
                Ui.Place(link.TickB, Ui.TopLeft, new Vector2(b.x - LinkThick / 2f, b.y),
                    new Vector2(LinkThick, Mathf.Max(LinkThick, b.y - y + LinkThick)));
                link.Bar.pivot = new Vector2(b.x >= a.x ? 0f : 1f, 1f);
                link.Bar.sizeDelta = new Vector2(Mathf.Abs(b.x - a.x), LinkThick);
                link.Bar.anchoredPosition = new Vector2(a.x, y);
            }
        }

        /// <summary>
        /// Mỗi gợi ý là một dải mảnh dưới hai ô, nửa đầu màu nguyên tố gây trạng thái, nửa sau màu nguyên tố kích hoạt,
        /// có vạch đứng chạm đáy hai ô và chấm giữa. Gợi ý thứ hai thấp hơn một bậc để hai dải không chồng nhau.
        /// </summary>
        void BuildLinks()
        {
            Pve.Clear(_links);
            _linkViews.Clear();
            for (int k = 0; k < _vm.Reactions.Count; k++)
            {
                var h = _vm.Reactions[k];
                bool rightward = h.ToSlot >= h.FromSlot;
                Color ca = Tokens.Element(h.FromElementId), cb = Tokens.Element(h.ToElementId);

                var tickA = Ui.Image(_links, "TickA_" + h.ReactionId, ca);
                Ui.Place(tickA.rectTransform, Ui.TopLeft, Vector2.zero, new Vector2(LinkThick, LinkThick));
                var tickB = Ui.Image(_links, "TickB_" + h.ReactionId, cb);
                Ui.Place(tickB.rectTransform, Ui.TopLeft, Vector2.zero, new Vector2(LinkThick, LinkThick));

                // Thân dải: pivot ở phía ô gây trạng thái để hiệu ứng chạy từ ô đó sang ô kia.
                var bar = Ui.Node("Link_" + h.ReactionId, _links);
                bar.anchorMin = bar.anchorMax = Ui.TopLeft;
                bar.pivot = new Vector2(rightward ? 0f : 1f, 1f);
                bar.sizeDelta = new Vector2(0, LinkThick);
                bar.anchoredPosition = Vector2.zero;
                _linkViews.Add(new LinkView { From = h.FromSlot, To = h.ToSlot, Lane = k,
                    TickA = tickA.rectTransform, TickB = tickB.rectTransform, Bar = bar });
                UxId.Tag(bar.gameObject, "prep.reaction_link." + k);
                var first = Ui.Image(bar, "From", ca);
                first.rectTransform.anchorMin = new Vector2(rightward ? 0f : 0.5f, 0);
                first.rectTransform.anchorMax = new Vector2(rightward ? 0.5f : 1f, 1);
                first.rectTransform.offsetMin = first.rectTransform.offsetMax = Vector2.zero;
                var second = Ui.Image(bar, "To", cb);
                second.rectTransform.anchorMin = new Vector2(rightward ? 0.5f : 0f, 0);
                second.rectTransform.anchorMax = new Vector2(rightward ? 1f : 0.5f, 1);
                second.rectTransform.offsetMin = second.rectTransform.offsetMax = Vector2.zero;
                var dot = Ui.Image(bar, "Dot", Tokens.TextPrimary, 5);
                Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
                dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                dot.rectTransform.anchoredPosition = Vector2.zero;

                if (_freshReactions.Contains(h.ReactionId) && !DisplaySettings.ReducedMotion)
                    StartCoroutine(RunLink(bar));
            }
        }

        /// <summary>300 ms, ease-out: dải kéo dài từ ô gây trạng thái tới ô kích hoạt, chấm giữa nảy nhẹ khi tới nơi.</summary>
        IEnumerator RunLink(RectTransform bar)
        {
            var dot = bar.Find("Dot");
            bar.localScale = new Vector3(0f, 1f, 1f);
            float t = 0f;
            while (bar != null && t < LinkRunSeconds)
            {
                yield return null;
                if (bar == null) yield break;
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / LinkRunSeconds);
                bar.localScale = new Vector3(k * (2f - k), 1f, 1f);
            }
            if (bar == null) yield break;
            bar.localScale = Vector3.one;
            if (dot == null) yield break;
            float p = 0f;
            const float pulse = 0.16f;
            while (dot != null && p < pulse)
            {
                yield return null;
                if (dot == null) yield break;
                p += Time.unscaledDeltaTime;
                float s = 1f + 0.5f * Mathf.Sin(Mathf.Clamp01(p / pulse) * Mathf.PI);
                dot.localScale = new Vector3(s, s, 1f);
            }
            if (dot != null) dot.localScale = Vector3.one;
        }

        void BuildSlots()
        {
            Pve.Clear(_slots);
            // Nhãn Trước/Sau chỉ có ở hai cột; ba cột kia chừa đúng chiều cao đó để năm thẻ thẳng hàng.
            float rowLabelHeight = 0;
            var labels = new List<LayoutElement>();
            for (int i = 0; i < PveCatalog.TeamMax; i++)
            {
                var col = Ui.Node("Slot" + i, _slots);
                Ui.Size(col, Tokens.TouchMin, null, 1);
                Ui.Column(col, Tokens.Space1);
                // S41 uses three front slots and two rear slots.
                if (i == 0 || i == 3)
                {
                    var rowLabel = Ui.Text(col, "Row", Loc.Get(i == 0 ? "ui.prep.front" : "ui.prep.back"), Tokens.TypeCaption,
                        Tokens.TextSecondary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    rowLabelHeight = Mathf.Max(rowLabelHeight, Ui.TextHeight(rowLabel, SlotTextWidth));
                    labels.Add(Ui.Size(rowLabel, null, rowLabelHeight));
                }
                else labels.Add(Ui.Size(Ui.Node("RowSpace", col), null, rowLabelHeight));
                var d = _vm.Slots[i];
                var box = Ui.Image(col, "Box", d == null ? Ui.Lifted : Ui.CellFill(false), Tokens.RadiusM, raycast: true);
                Ui.Size(box, null, SlotH).flexibleHeight = 1;
                _slotCards[i] = box.rectTransform;
                var layout = Ui.Column(box.rectTransform, 2, TextAnchor.UpperCenter);
                layout.padding = new RectOffset(4, 4, 6, 6);
                UxId.Tag(box.gameObject, "prep.slot." + i);
                int slot = i;
                var drag = box.gameObject.AddComponent<PveSlotDrag>();
                if (d == null)
                {
                    drag.Bind(slot, null, _slots, _roster);
                    // Thẻ kem sáng viền nét đứt: đọc ra ngay là chỗ thả rồng, khác thẻ đã có rồng.
                    layout.childAlignment = TextAnchor.MiddleCenter;
                    DashedBorder.Attach(box.rectTransform, Ui.SoftStroke, Tokens.RadiusM);
                    Ui.Text(box.rectTransform, "Empty", Loc.Format("ui.prep.empty_slot", ("n", (i + 1).ToString())),
                        Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                    continue;
                }
                // Nguyên tố và cấp đứng đầu thẻ: hai thứ người chơi so khi xếp đội.
                var chipRow = Ui.Node("ElementRow", box.rectTransform);
                Ui.Row(chipRow, Tokens.Space1, TextAnchor.MiddleCenter);
                var chip = Ui.Image(chipRow, "Element", Tokens.Element(d.ElementId), 10);
                Ui.Size(chip, 20, 20);
                Ui.ElementGlyph(chip.rectTransform, d.ElementId, 14);
                var level = Ui.Text(chipRow, "Level", d.LevelText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UxId.Tag(level.gameObject, "prep.slot.level." + i);
                var art = Ui.Node("Art", box.rectTransform);
                Ui.Size(art, null, SlotArt);
                UxId.Tag(Pve.Dragon(Ctx, art, d.DragonId, SlotArt).gameObject, "prep.slot.portrait." + i);
                var name = Ui.Text(box.rectTransform, "Name", d.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, true);
                Ui.BalanceLines(name, SlotTextWidth);
                Ui.Text(box.rectTransform, "Hp", d.HpText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                Ui.Text(box.rectTransform, "Match", d.MatchText, Tokens.TypeCaption,
                    d.Match > 0 ? Tokens.SuccessText : d.Match < 0 ? Tokens.DangerText : Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                if (!d.Eligible && d.ReasonText != null)
                {
                    Ui.Ring(box.rectTransform, "Invalid", Tokens.DangerText, Tokens.RadiusM, 2);
                    Ui.Text(box.rectTransform, "Reason", d.ReasonText, Tokens.TypeCaption, Tokens.DangerText,
                        TextAnchor.MiddleCenter, true);
                }
                drag.Bind(slot, target =>
                {
                    if (!box.gameObject.activeInHierarchy || _vm.Fight.Pending) return;
                    if (target < 0) _draft.Remove(slot, d.DragonId);
                    else _draft.Swap(slot, d.DragonId, target);
                    Refresh();
                }, _slots, _roster);
                var btn = box.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    if (!box.gameObject.activeInHierarchy || _vm.Fight.Pending) return;
                    _draft.Remove(slot, d.DragonId);
                    Refresh();
                });
            }
            foreach (var label in labels) label.minHeight = rowLabelHeight;
        }

        void BuildRoster()
        {
            Pve.Clear(_roster);
            foreach (var d in _vm.Roster)
            {
                var row = Ui.Image(_roster, "Dragon_" + d.DragonId, Ui.CellFill(d.InTeam), Tokens.RadiusM, raycast: true);
                Ui.Size(row, null, RowH);
                UxId.Tag(row.gameObject, "prep.roster.row");
                var rt = row.rectTransform;
                var cg = row.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = d.Eligible || d.InTeam ? 1f : 0.5f;
                var layout = Ui.Row(rt, Tokens.Space2, TextAnchor.UpperLeft);
                layout.padding = new RectOffset(12, 12, 8, 8);
                var art = Ui.Node("Art", rt);
                Ui.Size(art, RowArt, RowArt);
                Pve.Dragon(Ctx, art, d.DragonId, RowArt);
                var chip = Ui.Image(art, "Element", Tokens.Element(d.ElementId), 10);
                Ui.Place(chip.rectTransform, Ui.BottomRight, new Vector2(2, -2), new Vector2(20, 20));
                Ui.ElementGlyph(chip.rectTransform, d.ElementId, 14);
                var info = Ui.Node("Info", rt);
                Ui.Size(info, 0, null, 1);
                Ui.Column(info, Tokens.Space1);
                Ui.Text(info, "Name", d.NameText + " · " + d.LevelText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                var dragon = Ctx.State.Dragon(d.DragonId);
                string age = Loc.Get(DragonPresenter.AgeKey(dragon.Age));
                Ui.Text(info, "Info", age + " · " + d.ElementText + " · " + d.HpText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                var skills = Ui.Text(info, "Skills", PveSquadDraft.Skills(dragon, Loc.Current, Ctx.Rules),
                    Tokens.TypeCaption, d.InTeam ? Tokens.BrandPrimary : Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                UxId.Tag(skills.gameObject, "prep.skills:" + dragon.Id);
                Ui.Text(info, "State", d.ReasonText ?? d.MatchText, Tokens.TypeCaption,
                    d.ReasonText != null ? Tokens.TextSecondary : d.Match > 0 ? Tokens.SuccessText : d.Match < 0 ? Tokens.DangerText : Tokens.TextSecondary,
                    TextAnchor.MiddleLeft, true);

                var vm = d;
                var btn = row.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { if (row.gameObject.activeInHierarchy) Pick(vm); });
            }
        }

        void Pick(PrepDragonVM d)
        {
            if (_vm.Fight.Pending) return;
            string reason = _draft.Toggle(Ctx.State, Ctx.Now, d.DragonId);
            if (reason != null) Ctx.Root.Toast(Loc.Get(reason), ToastKind.Info);
            Refresh();
        }

        void BuildSide()
        {
            Pve.Clear(_side);
            if (_draft.RecordNoticeKey is string key)
            {
                var notice = Ui.Text(_side, "Record", Loc.Get(key) + _draft.MissingDragons, Tokens.TypeCaption,
                    key == "ui.prep.record" ? Tokens.Info : Tokens.Warning, TextAnchor.UpperLeft, true, FontStyle.Bold);
                UxId.Tag(notice.gameObject, "prep.record");
            }
            BuildVersus();
            Pve.Header(_side, Loc.Get("ui.prep.enemies"), null);
            // Một kẻ địch thì hình lớn đã ở dải đối đầu ngay trên.
            Pve.Enemies(_side, _vm.Enemies, null, _vm.Enemies.Count > 1 ? 36 : 0);
            BuildReactionCards();
            BuildSuggestedAdditions();

            var tactics = Ui.Button(_side, ButtonKind.Secondary, _vm.TacticsText, "prep.tactics");
            Ui.Size(tactics, null, Tokens.TouchMin);
            tactics.Clicked += () =>
            {
                if (!tactics.gameObject.activeInHierarchy || _vm.Fight.Pending) return;
                _draft.CycleTactics();
                Refresh();
            };
            Ui.Text(_side, "TacticsDesc", _vm.TacticsDesc, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);

            if (_vm.FewerText != null)
            {
                var warn = Ui.Text(_side, "Fewer", _vm.FewerText, Tokens.TypeCaption, Tokens.Warning, TextAnchor.UpperLeft, true);
                UxId.Tag(warn.gameObject, "prep.fewer");
            }
            if (_vm.AutoFill != null)
            {
                var fill = Ui.Button(_side, ButtonKind.Secondary, _vm.AutoFill.LabelText, _vm.AutoFill.UxId);
                Ui.Size(fill, null, Tokens.TouchMin);
                fill.Clicked += () =>
                {
                    if (!fill.gameObject.activeInHierarchy || _vm.Fight.Pending) return;
                    _draft.FillLast(Ctx.State, Ctx.Now);
                    Refresh();
                };
            }
            BuildTrainingLinks();
        }

        /// <summary>Dải đối đầu: rồng đứng đầu đội bên trái, kẻ địch chính bên phải, kiếm ở giữa.</summary>
        void BuildVersus()
        {
            if (_vm.Enemies.Count == 0) return;
            const float height = 88, size = 80;
            var band = Ui.Image(_side, "Versus", Tokens.Pal("battle.bg", "#DDEBC8"), Tokens.RadiusM);
            Ui.Size(band, null, height);
            UxId.Tag(band.gameObject, "prep.versus");
            var rt = band.rectTransform;
            var left = Ui.Place(Ui.Node("Ours", rt), Ui.MiddleLeft, new Vector2(8, 0), new Vector2(size, size));
            var lead = Array.Find(_vm.Slots, d => d != null);
            if (lead != null) UxId.Tag(Pve.Dragon(Ctx, left, lead.DragonId, size).gameObject, "prep.versus.dragon");
            else DashedBorder.Attach(left, Ui.SoftStroke, Tokens.RadiusM);
            var swords = Ui.Image(rt, "Swords", Tokens.DangerText);
            swords.sprite = SpriteFactory.HudIcon("pve");
            swords.preserveAspect = true;
            Ui.Place(swords.rectTransform, Ui.Center, Vector2.zero, new Vector2(28, 28));
            var foe = _vm.Enemies.Find(e => e.Boss) ?? _vm.Enemies[0];
            var right = Ui.Place(Ui.Node("Foe", rt), Ui.MiddleRight, new Vector2(-8, 0), new Vector2(size, size));
            UxId.Tag(Pve.Foe(right, foe, size).gameObject, "prep.versus.enemy");
        }

        void BuildTrainingLinks()
        {
            // The authoritative vertical-slice surface has its own restricted routes.
            // Only the existing campaign/fixture skill screen supports these mutations.
            if (Ctx.GameState != null || Ctx.State.Account.TutorialDone != true) return;
            bool heading = false;
            for (int i = 0; i < _vm.Slots.Length; i++)
            {
                var picked = _vm.Slots[i];
                if (picked == null) continue;
                var dragon = Ctx.State.Dragon(picked.DragonId);
                if (dragon == null) continue;
                if (!heading)
                {
                    Pve.Header(_side, Loc.Get("ui.prep.training"), null);
                    heading = true;
                }
                int slot = i;
                string id = dragon.Id;
                var counts = PveSquadDraft.Loadout(dragon, Ctx.Rules);
                // Một thẻ cho mỗi rồng: tên và số ô bên trái, viên kem bên phải; chữ phóng to thì nút xuống dưới.
                var member = Ui.Image(_side, "Training" + slot, Ui.CellFill(false), Tokens.RadiusM).rectTransform;
                var padding = new RectOffset(10, 6, 4, 4);
                if (BottomCard.Beside) Ui.Row(member, Tokens.Space2).padding = padding;
                else Ui.Column(member, Tokens.Space1).padding = padding;
                var facts = Ui.Node("Facts", member);
                Ui.Column(facts, 0);
                Ui.Size(facts, BottomCard.Beside ? 0 : (float?)null, null, 1);
                var name = Ui.Text(facts, "Member", picked.NameText, Tokens.TypeCaption,
                    Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                name.supportRichText = false;
                var info = Ui.Text(facts, "Loadout", Loc.Format("ui.prep.training_slots",
                    ("combat", counts.combat.ToString()), ("work", counts.work.ToString()), ("empty", counts.empty.ToString())),
                    Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                UxId.Tag(info.gameObject, "prep.training.loadout." + slot);
                if (counts.unknown > 0)
                    Ui.Text(facts, "Unknown", Loc.Get("ui.prep.training_unknown"), Tokens.TypeCaption,
                        Tokens.Warning, TextAnchor.MiddleLeft, true);
                var review = Ui.Button(member, ButtonKind.Secondary, Loc.Get("ui.prep.training_open"), "prep.training.open." + slot);
                if (BottomCard.Beside) Ui.FitWidth(review, 96);
                else Ui.Size(review, null, Tokens.TouchMin);
                review.SetEnabled(_draft.TrainingLink(Ctx.State, slot, id) != null, Loc.Get("ui.toast.wait_previous"));
                review.Clicked += () =>
                {
                    if (!review.gameObject.activeInHierarchy || !review.Interactable || Ctx.GameState != null) return;
                    var target = _draft.TrainingLink(Ctx.State, slot, id);
                    if (target != null) Ctx.Root.Open(target);
                    else Refresh();
                };
            }
        }

        void BuildSuggestedAdditions()
        {
            var shown = _suggested;
            if (shown == null || !Array.Exists(shown, id => id != null)) return;
            var names = new List<string>();
            for (int i = 0; i < shown.Length; i++)
            {
                if (shown[i] == null) continue;
                var dragon = Ctx.State.Dragon(shown[i]);
                var row = _vm.Roster.Find(d => d.DragonId == shown[i]);
                if (dragon == null || row == null) return;
                names.Add(Loc.Format("ui.prep.suggest_member", ("slot", (i + 1).ToString()),
                    ("name", row.NameText), ("lv", row.LevelText), ("match", row.MatchText)));
            }
            Pve.Header(_side, Loc.Get("ui.prep.suggest_title"), null);
            var preview = Ui.Text(_side, "Suggestion", string.Join("\n", names), Tokens.TypeCaption,
                Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            preview.supportRichText = false;
            UxId.Tag(preview.gameObject, "prep.suggest.preview");
            var add = Ui.Button(_side, ButtonKind.Secondary,
                Loc.Format("ui.prep.suggest_add", ("n", names.Count.ToString())), "prep.suggest.add");
            Ui.Size(add, null, Tokens.TouchMin);
            add.Clicked += () =>
            {
                if (!add.gameObject.activeInHierarchy || _vm.Fight.Pending) return;
                if (!_draft.ApplySuggestedAdditions(Ctx.State, Ctx.Now, Ctx.Rules, shown))
                    Ctx.Root.Toast(Loc.Get("ui.prep.suggest_changed"), ToastKind.Info);
                Refresh();
            };
            Ui.Text(_side, "SuggestionNote", Loc.Get("ui.prep.suggest_note"), Tokens.TypeCaption,
                Tokens.TextSecondary, TextAnchor.UpperLeft, true);
        }

        /// <summary>
        /// Thẻ gợi ý (tối đa 2): tên phản ứng · nhãn "Có thể", tác dụng một dòng, điều kiện. Dưới thẻ: câu "không bảo đảm"
        /// và, khi engine chưa áp phản ứng, câu "Bản thử nghiệm chưa hỗ trợ". Không ghi tỉ lệ thắng.
        /// </summary>
        void BuildReactionCards()
        {
            if (_vm.Reactions.Count == 0) return;
            Pve.Header(_side, _vm.ReactionsHeader, null);
            for (int k = 0; k < _vm.Reactions.Count; k++)
            {
                var h = _vm.Reactions[k];
                var card = Ui.Image(_side, "Reaction_" + h.ReactionId, Tokens.BgRaised, Tokens.RadiusM);
                UxId.Tag(card.gameObject, "prep.reaction." + k);
                var col = Ui.Column(card.rectTransform, 2);
                col.padding = new RectOffset(10, 10, 8, 8);

                var head = Ui.Node("Head", card.rectTransform);
                Ui.Column(head, Tokens.Space1);
                var elements = Ui.Node("Elements", head);
                Ui.Row(elements, Tokens.Space1);
                var a = Ui.Image(elements, "From", Tokens.Element(h.FromElementId), 8);
                Ui.Size(a, 16, 16);
                Ui.ElementGlyph(a.rectTransform, h.FromElementId, 12);
                var b = Ui.Image(elements, "To", Tokens.Element(h.ToElementId), 8);
                Ui.Size(b, 16, 16);
                Ui.ElementGlyph(b.rectTransform, h.ToElementId, 12);
                Ui.Text(head, "Title", h.TitleText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                var tag = Ui.Image(head, "Tag", Tokens.BgPanelOpaque, Tokens.RadiusPill);
                var tagLayout = Ui.Column(tag.rectTransform, 0);
                tagLayout.padding = new RectOffset(6, 6, 4, 4);
                Ui.Text(tag.rectTransform, "Text", h.TagText, Tokens.TypeCaption, Tokens.BrandPrimary, TextAnchor.MiddleCenter, true);

                Ui.Text(card.rectTransform, "Effect", h.EffectText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                Ui.Text(card.rectTransform, "Condition", h.ConditionText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);

                if (_freshReactions.Contains(h.ReactionId) && !DisplaySettings.ReducedMotion)
                    StartCoroutine(FadeCard(card.gameObject.AddComponent<CanvasGroup>()));
            }
            if (_vm.MoreReactionsText != null)
                Ui.Text(_side, "MoreReactions", _vm.MoreReactionsText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            Ui.Text(_side, "ReactionNote", _vm.ReactionsNote, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.UpperLeft, true);
            if (_vm.ReactionsUnsupportedText != null)
            {
                var unsupported = Ui.Text(_side, "ReactionUnsupported", _vm.ReactionsUnsupportedText, Tokens.TypeCaption, Tokens.Warning, TextAnchor.UpperLeft, true);
                UxId.Tag(unsupported.gameObject, "prep.reaction_unsupported");
            }
        }

        IEnumerator FadeCard(CanvasGroup group)
        {
            float t = 0f;
            group.alpha = 0f;
            while (group != null && t < LinkRunSeconds)
            {
                yield return null;
                if (group == null) yield break;
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / LinkRunSeconds);
            }
            if (group != null) group.alpha = 1f;
        }

        /// <summary>"Đánh lại" cùng màn giữ đội đang chọn; đích khác mở như thường.</summary>
        bool OnResultTarget(string target) => target == "pve_prep?stage=" + _draft.StageId;
    }

    /// <summary>Phần dùng chung của bản đồ, chuẩn bị và hộp kết quả (S43, L4).</summary>
    static class Pve
    {
        public static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                var child = rt.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        public static void Header(RectTransform parent, string text, string right)
        {
            var row = Ui.Node("Header", parent);
            Ui.Column(row, Tokens.Space1);
            Ui.Size(row, null, 20);
            Ui.Text(row, "Text", text, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            if (right != null)
                Ui.Text(row, "Right", right, Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.MiddleLeft, true);
        }

        /// <summary>Chân dung rồng của người chơi, đặt giữa <paramref name="host"/>, không méo.</summary>
        public static Image Dragon(GameContext ctx, RectTransform host, string dragonId, float size)
        {
            var art = Ui.Image(host, "Portrait", Color.clear);
            art.preserveAspect = true;
            Ui.Place(art.rectTransform, Ui.Center, Vector2.zero, new Vector2(size, size));
            var dragon = ctx.State.Dragon(dragonId);
            if (dragon != null)
                ctx.Portraits?.Request(new PortraitRecipe
                {
                    SpeciesId = dragon.SpeciesId, Element = dragon.ElementPrimary, Rarity = dragon.Rarity, SizePx = 160,
                }, art);
            return art;
        }

        /// <summary>Hình kẻ địch từ mô hình trên sân đấu; bản dựng không có mô hình thì hiện biểu tượng nguyên tố.</summary>
        public static Image Foe(RectTransform host, EnemyChipVM enemy, float size)
        {
            var art = Ui.Image(host, "Enemy", Color.white);
            Ui.Place(art.rectTransform, Ui.Center, Vector2.zero, new Vector2(size, size));
            art.preserveAspect = true;
            art.sprite = EnemyMiniature.Get(enemy.EnemyId);
            if (art.sprite != null) return art;
            art.sprite = SpriteFactory.Circle();
            art.color = Tokens.Element(enemy.ElementId);
            Ui.ElementGlyph(art.rectTransform, enemy.ElementId, size * 0.6f);
            return art;
        }

        /// <param name="artSize">Cỡ hình kẻ địch; 0 = không kèm hình.</param>
        public static void Enemies(RectTransform parent, System.Collections.Generic.List<EnemyChipVM> enemies, string bossText, float artSize)
        {
            foreach (var e in enemies)
            {
                var row = Ui.Node("Enemy", parent);
                Ui.Size(row, null, 24);
                Ui.Row(row, Tokens.Space2);
                if (artSize > 0)
                {
                    var frame = Ui.Image(row, "Art", Tokens.Pal("battle.bg", "#DDEBC8"), Tokens.RadiusM);
                    Ui.Size(frame, artSize, artSize);
                    Foe(frame.rectTransform, e, artSize - 6);
                }
                var facts = Ui.Node("Facts", row);
                Ui.Column(facts, 2);
                Ui.Size(facts, 0, null, 1);
                Ui.Text(facts, "Name", e.NameText + " · " + e.LevelText, Tokens.TypeCaption,
                    e.Boss ? Tokens.DangerText : Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                var chips = Ui.Node("Elements", facts);
                Ui.WrapRow(chips, Tokens.Space1);
                Ui.ElementChip(chips, e.ElementId, e.ElementText);
            }
            if (bossText != null) Ui.Text(parent, "Boss", bossText, Tokens.TypeCaption, Tokens.DangerText, TextAnchor.MiddleLeft, true, FontStyle.Bold);
        }

        public static void Rewards(RectTransform parent, System.Collections.Generic.List<RewardVM> rewards, bool dim, string uxId)
        {
            var row = Ui.Node("Rewards", parent);
            Ui.WrapRow(row, Tokens.Space1);
            Ui.Size(row, null, 40);
            UxId.Tag(row.gameObject, uxId);
            foreach (var w in rewards) QuestScreen.AddReward(row, w, dim);
        }

        /// <summary>
        /// Gửi battle.resolve; biên nhận về thì phát lại trận (S42 battle_replay), hết trận hoặc Bỏ qua thì hiện kết quả.
        /// Không có nhật ký thì mở thẳng kết quả (H05 §3).
        /// </summary>
        /// <param name="stay">Trả true nếu đích đã là màn hiện tại (chỉ cần đóng hộp).</param>
        public static void Fight(GameContext ctx, ActionVM a, Func<string, bool> stay)
        {
            if (a == null || !a.Enabled || a.Endpoint == null) return;
            ctx.Bus.Send(a.Endpoint, a.TargetId, a.PendingKey, r =>
            {
                if (!r.Accepted || r.Battle == null) return;
                ctx.LastBattle = r.Battle;
                if (r.Battle.Log.Count > 0) ctx.Root.Open("battle_replay");
                else ShowResult(ctx, r.Battle, stay);
            }, a.Payload);
        }

        public static void ShowResult(GameContext ctx, BattleOutcome o, Func<string, bool> stay)
        {
            var vm = PvePresenter.Result(ctx.State, o, ctx.Now, Loc.Current, ctx.Rules);
            Dravio.Core.Audio.Sfx.Play(o.Win ? Dravio.Core.Audio.SfxCue.Win : Dravio.Core.Audio.SfxCue.Loss);
            // Đáy hộp luôn hai cột: Về đảo bên trái, việc chính bên phải. Hành động còn lại lên cạnh "Xem lại".
            var left = vm.Primary.Target == "island" ? vm.Primary : vm.Secondary.Find(a => a.Target == "island");
            var right = left == vm.Primary ? vm.Secondary[0] : vm.Primary;
            var extra = vm.Secondary.Find(a => a != left && a != right);
            float opened = Time.unscaledTime;
            // Đồng hồ chung cho các nhịp hiện: hộp dựng lại khi kho đổi thì tiếp tục, không phát lại.
            float Clock() => Time.unscaledTime - opened;
            ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "pve_result",
                Title = vm.TitleText,
                Closable = false,
                Width = 720,
                Compact = true,
                EvenFooter = true,
                BuildHead = (row, c) =>
                {
                    ReplayPill(row, c);
                    if (extra != null) Ui.FitWidth(AddAction(row, c, extra, ButtonKind.Secondary, stay), 96);
                },
                BuildBody = (body, c) => ResultBody(body, c, vm, o, Clock),
                BuildFooter = (row, c) =>
                {
                    FooterAction(row, c, left, left == vm.Primary, stay);
                    FooterAction(row, c, right, right == vm.Primary, stay);
                },
            });
        }

        /// <summary>
        /// Trái: huy hiệu thắng, thời gian, phần thưởng, gợi ý. Phải: bảng đóng góp năm hàng để quét mắt theo cột.
        /// Chữ phóng to thì hai phần xếp dọc. Xem lại nằm ở hàng tiêu đề, hàng nút ghim dưới hộp.
        /// </summary>
        static void ResultBody(RectTransform body, GameContext ctx, PveResultVM vm, BattleOutcome outcome, Func<float> clock)
        {
            bool beside = BottomCard.Beside;
            RectTransform left = body, right = body;
            if (beside)
            {
                var columns = Ui.Node("Columns", body);
                Ui.Row(columns, Tokens.Space4, TextAnchor.UpperLeft);
                left = Ui.Node("Summary", columns);
                Ui.Column(left, Tokens.Space2);
                Ui.Size(left, 196, null, 0);
                right = Ui.Node("Report", columns);
                Ui.Column(right, Tokens.Space2);
                Ui.Size(right, 0, null, 1);
            }

            var head = Ui.Node("Head", left);
            Ui.Row(head, Tokens.Space3);
            if (vm.Win)
            {
                // Điểm nhấn thắng trận: một huy hiệu sao trên quầng sáng ấm, hiện một lần rồi đứng yên.
                var medal = Ui.Node("Medal", head);
                Ui.Size(medal, 56, 56);
                Ui.Le(medal).preferredHeight = 56;
                WarmGlow.Behind(medal, 84);
                Ui.Place(RewardBadge.Create(medal, "leader_xp", 48, false), Ui.Center, Vector2.zero, new Vector2(48, 48));
                UxId.Tag(medal.gameObject, "result.medal");
                RevealBeat.Attach(medal, clock, 0.1f);
            }
            var time = Ui.Text(head, "Time", vm.TimeText, Tokens.TypeSmall, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Size(time, 0, null, 1);

            if (vm.Rewards.Count > 0)
            {
                Rewards(left, vm.Rewards, false, "result.rewards");
                // Từng món hiện lần lượt để người chơi kịp thấy mình nhận gì.
                var row = left.GetChild(left.childCount - 1);
                for (int i = 0; i < row.childCount; i++) RevealBeat.Attach(row.GetChild(i), clock, 0.4f + 0.12f * i);
            }
            if (vm.EggText != null)
            {
                var egg = Ui.Node("Egg", left);
                Ui.Row(egg, Tokens.Space2);
                var badge = RewardBadge.Create(egg, "egg", 32, false);
                Ui.Size(badge, 32, 32);
                Ui.Le(badge).preferredHeight = 32;
                Ui.Size(Ui.Text(egg, "Text", vm.EggText, Tokens.TypeSmall, Tokens.BrandPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold), 0, null, 1);
                RevealBeat.Attach(egg, clock, 0.4f + 0.12f * vm.Rewards.Count);
            }
            if (vm.LeftText != null) Ui.Text(left, "Left", vm.LeftText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            if (vm.NoRewardText != null) Ui.Text(left, "NoReward", vm.NoRewardText, Tokens.TypeSmall, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            if (vm.TipText != null)
            {
                var tip = Ui.Text(left, "Tip", vm.TipText, Tokens.TypeCaption, Tokens.Info, TextAnchor.MiddleLeft, true);
                UxId.Tag(tip.gameObject, "result.tip");
            }

            if (vm.Contributions.Count > 0) ContributionTable(right, ctx, vm, outcome, beside);
            else
            {
                if (vm.ContributionLogUnavailable)
                {
                    var none = Ui.Text(right, "Unavailable", Loc.Get("ui.result.report.unavailable"), Tokens.TypeCaption,
                        Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                    UxId.Tag(none.gameObject, "result.report");
                }
                foreach (var id in outcome.Team)
                {
                    var d = ctx.State.AnyDragon(id);
                    string xp = XpText(ctx, outcome, id);
                    if (d != null && xp != null) ProgressRow(right, DragonPresenter.DisplayName(d, Loc.Current), xp, id);
                }
            }
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            RectTransform growth = null;
            foreach (var id in outcome.Team)
            {
                var dragon = ctx.State.Dragon(id);
                if (dragon == null || (dragon.Age == AgeStage.Adult && dragon.ParentIds?.Length != 2)) continue;
                if (growth == null)
                {
                    growth = Ui.Node("Growth", body);
                    Ui.WrapRow(growth, Tokens.TouchGap);
                }
                var open = Ui.Button(growth, ButtonKind.Secondary,
                    Loc.Format("ui.result.grow", ("name", DragonPresenter.DisplayName(dragon, Loc.Current))),
                    "result.growth:" + id);
                Ui.FitWidth(open, 120);
                open.Clicked += () =>
                {
                    if (!open.gameObject.activeInHierarchy || ctx.State.Dragon(id) == null) return;
                    ctx.Root.CloseDialog();
                    ctx.Root.Open(DeepLink.Destination("dragon_growth", id));
                };
            }
#endif
        }

        /// <summary>
        /// Số kinh nghiệm lấy từ biên nhận: xem lại sau khi rồng đã lên cấp tiếp vẫn đúng số của trận này.
        /// Bản ghi cũ không có tiến độ từng rồng thì dùng mức chung của trận.
        /// </summary>
        static string XpText(GameContext ctx, BattleOutcome outcome, string id)
        {
            if (outcome.Progress.Count > 0) return ctx.State.AnyDragon(id) != null ? PveSquadDraft.Progress(outcome, id, Loc.Current) : null;
            return outcome.Win && outcome.Xp > 0 && ctx.State.Dragon(id) != null
                ? "+" + Fmt.Number(outcome.Xp, NumberStyle.Full, Loc.Current) + " XP" : null;
        }

        const float MetricWidth = 68;

        /// <summary>
        /// Bảng đóng góp (GAME_FEEL_SPECS §5): mỗi rồng một hàng, ba cột Gây · Nhận · Hồi, mỗi cột một thang đo riêng.
        /// Không chấm MVP, không gộp thành điểm.
        /// </summary>
        static void ContributionTable(RectTransform body, GameContext ctx, PveResultVM vm, BattleOutcome outcome, bool columns)
        {
            var table = Ui.Node("Contributions", body);
            UxId.Tag(table.gameObject, "result.report");
            Ui.Column(table, columns ? 2 : Tokens.Space2);
            var header = Ui.Node("Header", table);
            Ui.Row(header, Tokens.Space2, TextAnchor.LowerLeft).padding = new RectOffset(8, 8, 0, 0);
            Ui.Size(Ui.Text(header, "Title", Loc.Get("ui.result.report.title"), Tokens.TypeCaption, Tokens.TextPrimary,
                TextAnchor.LowerLeft, true, FontStyle.Bold), 0, null, 1);
            long dealt = 0, taken = 0, healed = 0;
            foreach (var c in vm.Contributions)
            {
                dealt = Math.Max(dealt, c.DamageDealt);
                taken = Math.Max(taken, c.DamageTaken);
                healed = Math.Max(healed, c.HealingDone);
            }
            if (columns)
                foreach (string key in new[] { "ui.result.report.dealt", "ui.result.report.taken", "ui.result.report.heal" })
                    Ui.Size(Ui.Text(header, "Column", Loc.Get(key), Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.LowerRight, true), MetricWidth, null, 0);

            for (int i = 0; i < vm.Contributions.Count; i++)
            {
                var c = vm.Contributions[i];
                string id = i < outcome.Team.Count ? outcome.Team[i] : null;
                var row = Ui.Image(table, "Dragon", Ui.CellFill(false), Tokens.RadiusS).rectTransform;
                UxId.Tag(row.gameObject, "result.report.row." + i);
                Ui.Row(row, Tokens.Space2).padding = new RectOffset(8, 8, 2, 2);
                if (c.ElementId != null)
                {
                    var chip = Ui.Image(row, "Element", Tokens.Element(c.ElementId), 10);
                    Ui.Size(chip, 20, 20);
                    Ui.Le(chip).preferredHeight = 20;
                    Ui.ElementGlyph(chip.rectTransform, c.ElementId, 14);
                }
                var who = Ui.Node("Who", row);
                Ui.Column(who, 0);
                Ui.Size(who, 0, null, 1);
                var name = Ui.Text(who, "Name", columns ? c.NameText ?? c.Label : c.Label, Tokens.TypeSmall,
                    Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                name.supportRichText = false;
                string xp = id != null ? XpText(ctx, outcome, id) : null;
                if (xp != null)
                {
                    var gained = Ui.Text(who, "Xp", xp, Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    UxId.Tag(gained.gameObject, "result.progress:" + id);
                }
                if (columns)
                {
                    Metric(row, "Dealt", c.DamageDealt, dealt, Tokens.BrandPrimary);
                    Metric(row, "Taken", c.DamageTaken, taken, Tokens.DangerText);
                    Metric(row, "Healed", c.HealingDone, healed, Tokens.SuccessText);
                }
                else
                    Ui.Text(who, "HpDeltas", c.MetricsText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            }
        }

        /// <summary>Một ô số: số căn phải, vạch mảnh bên dưới theo giá trị lớn nhất của cột. Số 0 thì mờ và không có vạch.</summary>
        static void Metric(RectTransform row, string name, long value, long max, Color tint)
        {
            var cell = Ui.Node(name, row);
            Ui.Column(cell, 1);
            Ui.Size(cell, MetricWidth, null, 0);
            Ui.Text(cell, "Value", Fmt.Number(value, NumberStyle.Full, Loc.Current), Tokens.TypeSmall,
                value > 0 ? Tokens.TextPrimary : Tokens.TextTertiary, TextAnchor.MiddleRight, false, value > 0 ? FontStyle.Bold : FontStyle.Normal);
            var track = Ui.Image(cell, "Track", Tokens.BgPanelOpaque, 2);
            Ui.Size(track, null, 4);
            Ui.Le(track).preferredHeight = 4;
            if (max <= 0 || value <= 0) return;
            var fill = Ui.Image(track.rectTransform, "Fill", tint, 2).rectTransform;
            fill.anchorMin = new Vector2(1f - Mathf.Clamp01((float)value / max), 0);
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
        }

        static void ProgressRow(RectTransform body, string name, string xp, string id)
        {
            var row = Ui.Node("Xp", body);
            Ui.Column(row, 0);
            Ui.Text(row, "Name", name, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            var value = Ui.Text(row, "Value", xp, Tokens.TypeSmall, Tokens.SuccessText, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(value.gameObject, "result.progress:" + id);
        }

        /// <summary>UI_pve_result_replay: phát lại nhật ký đã có, không gửi lại trận.</summary>
        static void ReplayPill(RectTransform row, GameContext ctx)
        {
            if (ctx.LastBattle == null || ctx.LastBattle.Log.Count == 0) return;
            var again = Ui.Button(row, ButtonKind.Secondary, Loc.Get("ui.replay.again"), "result.replay");
            const float iconSize = 12, side = 14, gap = 6;
            var icon = Ui.Image(again.Background.rectTransform, "Play", Tokens.TextPrimary);
            icon.sprite = SpriteFactory.Play();
            Ui.Place(icon.rectTransform, Ui.MiddleLeft, new Vector2(side, 0), new Vector2(iconSize, iconSize));
            Ui.Stretch(again.Label.rectTransform, side + iconSize + gap, side, 0, 0);
            Ui.Size(again, Mathf.Ceil(again.Label.preferredWidth) + iconSize + gap + 2 * side, Tokens.TouchMin);
            again.Clicked += () =>
            {
                ctx.Root.CloseDialog();
                ctx.Root.Open("battle_replay");
            };
        }

        /// <summary>Một cột của đáy hộp: hai nút rộng và cao bằng nhau (chạm 64, nhìn 52), chỉ khác màu.</summary>
        static void FooterAction(RectTransform row, GameContext ctx, ActionVM a, bool primary, Func<string, bool> stay)
        {
            var b = AddAction(row, ctx, a, primary ? ButtonKind.Primary : ButtonKind.Secondary, stay,
                new Vector2(120, Tokens.TouchPrimary));
            Ui.Size(b, 0, Tokens.TouchPrimary, 1);
            if (primary) BottomCard.Slim(b, 6);
        }

        static UiButton AddAction(RectTransform row, GameContext ctx, ActionVM a, ButtonKind kind, Func<string, bool> stay,
            Vector2? size = null)
        {
            var b = Ui.Button(row, kind, a.LabelText, a.UxId, size);
            b.Clicked += () =>
            {
                ctx.Root.CloseDialog();
                if (a.Target == "island") ctx.Root.CloseAllScreens();
                else if (stay == null || !stay(a.Target)) ctx.Root.Open(a.Target);
            };
            return b;
        }
    }
}
