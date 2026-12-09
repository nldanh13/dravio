using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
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
    /// Bản đồ màn PvE, mẫu K3 (S40, UX08 D1). Trái: 20 nút màn 64 dp theo đường rắn 5 × 4, nối bằng vạch.
    /// Phải: thẻ màn 280 dp (kẻ địch · gợi ý · điều kiện thắng · thưởng lần đầu/lặp · "thua không mất gì"),
    /// dưới thẻ: Đánh nhanh (48) và Chuẩn bị (64). Deeplink: <c>pve?stage=PVE_00n</c>.
    /// </summary>
    public sealed class PveScreen : ViewBase
    {
        const int Cols = 5, Rows = 4;
        const float CardW = 280, NodeSize = 64;

        ScreenChrome _chrome;
        RectTransform _map, _card, _cardList;
        UiButton _quick, _prepare;
        string _selected, _signature;
        PveMapVM _vm;

        protected override void Build()
        {
            _selected = Link.Arg("stage");
            _chrome = ScreenChrome.Build((RectTransform)transform, "pve", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.pve.title");

            _map = Ui.Node("Map", _chrome.Body);
            Ui.Stretch(_map, 0, CardW + Tokens.Space3, 0, 0);
            UxId.Tag(_map.gameObject, "pve.map");

            var card = Ui.Panel(_chrome.Body, "Card", Tokens.RadiusL);
            _card = card.rectTransform;
            _card.anchorMin = new Vector2(1, 0);
            _card.anchorMax = new Vector2(1, 1);
            _card.pivot = new Vector2(1, 0.5f);
            _card.sizeDelta = new Vector2(CardW, 0);
            _card.anchoredPosition = Vector2.zero;
            UxId.Tag(card.gameObject, "pve.card");

            var area = Ui.Node("List", _card);
            Ui.Stretch(area, 12, 12, 12, 12 + Tokens.TouchPrimary + Tokens.Space2 + Tokens.TouchMin + Tokens.Space2);
            _cardList = Ui.ScrollV(area, Tokens.Space2, out _);

            _prepare = Ui.Button(_card, ButtonKind.Primary, "", "pve.prepare");
            Ui.Place((RectTransform)_prepare.transform, Ui.BottomCenter, new Vector2(0, 12), new Vector2(CardW - 24, Tokens.TouchPrimary));
            _prepare.Clicked += () => ActionBinder.Run(Ctx, _vm?.Card?.Prepare);

            _quick = Ui.Button(_card, ButtonKind.Secondary, "", "pve.quick");
            Ui.Place((RectTransform)_quick.transform, Ui.BottomCenter, new Vector2(0, 12 + Tokens.TouchPrimary + Tokens.Space2),
                new Vector2(CardW - 24, Tokens.TouchMin));
            _quick.Clicked += Quick;
        }

        public override void Refresh()
        {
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

        void BuildMap()
        {
            Pve.Clear(_map);
            // Vạch nối trước, nút đè lên.
            for (int i = 1; i < _vm.Nodes.Count; i++)
            {
                Vector2 a = Cell(i - 1), b = Cell(i);
                bool done = _vm.Nodes[i - 1].State == PveNodeState.Won;
                var line = Ui.Image(_map, "Link", done ? Tokens.BrandPrimary : Tokens.BgRaised, 0);
                var rt = line.rectTransform;
                rt.anchorMin = Vector2.Min(a, b);
                rt.anchorMax = Vector2.Max(a, b);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = a.y == b.y ? new Vector2(0, 4) : new Vector2(4, 0);
                rt.anchoredPosition = Vector2.zero;
            }
            for (int i = 0; i < _vm.Nodes.Count; i++) AddNode(_vm.Nodes[i], Cell(i));
        }

        void AddNode(PveNodeVM n, Vector2 at)
        {
            Color fill = n.State == PveNodeState.Won ? Tokens.SuccessBg
                : n.State == PveNodeState.Next ? Tokens.BrandPrimary
                : n.State == PveNodeState.Open ? Tokens.BgRaised : Tokens.BgPanelOpaque;
            var node = Ui.Image(_map, "Node_" + n.StageId, fill, NodeSize / 2, raycast: true);
            var rt = node.rectTransform;
            rt.anchorMin = rt.anchorMax = at;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(NodeSize, NodeSize);
            rt.anchoredPosition = Vector2.zero;
            UxId.Tag(node.gameObject, "pve.node." + n.StageId);
            if (n.Selected) Ui.Ring(rt, "Selected", Tokens.TextPrimary, NodeSize / 2, 3);

            var num = Ui.Text(rt, "Number", n.NumberText, Tokens.TypeHeading,
                n.State == PveNodeState.Next ? Tokens.TextOnBrand : n.State == PveNodeState.Locked ? Tokens.TextDisabled : Tokens.TextPrimary,
                TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(num.rectTransform);
            if (n.State == PveNodeState.Won)
            {
                var tick = Ui.Text(rt, "Won", "✓", Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Place(tick.rectTransform, Ui.BottomCenter, new Vector2(0, 4), new Vector2(24, 16));
            }
            if (n.Boss)
            {
                var boss = Ui.Image(rt, "Boss", Tokens.DangerBg, 8);
                Ui.Place(boss.rectTransform, Ui.TopRight, new Vector2(4, 4), new Vector2(20, 20));
                var t = Ui.Text(boss.rectTransform, "Glyph", "★", Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter);
                Ui.Stretch(t.rectTransform);
            }
            if (n.LockText != null)
            {
                var lk = Ui.Text(rt, "Lock", n.LockText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperCenter);
                Ui.Place(lk.rectTransform, Ui.BottomCenter, new Vector2(0, -18), new Vector2(80, 16));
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
        }

        void BuildCard(PveCardVM c)
        {
            Pve.Clear(_cardList);
            var title = Ui.Text(_cardList, "Title", c.TitleText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(title.gameObject, "pve.card.title");
            if (!string.IsNullOrEmpty(c.DescText)) Ui.Text(_cardList, "Desc", c.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            if (c.LockText != null) Ui.Text(_cardList, "Lock", c.LockText, Tokens.TypeBody, Tokens.Warning, TextAnchor.MiddleLeft, true);

            Pve.Enemies(_cardList, c.Enemies, c.BossText);
            var suggest = Ui.Text(_cardList, "Suggest", c.SuggestText + " (" + c.NotRequiredText + ")", Tokens.TypeCaption,
                Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            UxId.Tag(suggest.gameObject, "pve.card.suggest");
            Ui.Text(_cardList, "Win", c.WinText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);

            Pve.Header(_cardList, Loc.Get("ui.pve.first_win"), c.FirstWinClaimed ? Loc.Get("ui.pve.first_claimed") : null);
            Pve.Rewards(_cardList, c.FirstWin, c.FirstWinClaimed, "pve.card.first_win");
            Pve.Header(_cardList, Loc.Get("ui.pve.repeat"), null);
            Pve.Rewards(_cardList, c.Repeat, false, "pve.card.repeat");
            Ui.Text(_cardList, "RepeatLeft", c.RepeatLeftText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            Ui.Text(_cardList, "NoLoss", c.NoLossText, Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.UpperLeft, true);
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
    /// Chuẩn bị trận, mẫu K3 (S41, UX08 D2). Trái: 5 ô đội (Trước 2 · Sau 3), hàng chọn rồng theo cấp; rồng không dùng được
    /// mờ kèm một lý do. Phải: kẻ địch, chiến thuật (chạm đổi vòng), cảnh báo ít rồng, Điền đội lần trước, nút Đánh (64).
    /// Deeplink: <c>pve_prep?stage=PVE_00n</c>.
    /// </summary>
    public sealed class PvePrepScreen : ViewBase
    {
        const float SideW = 260, SlotW = 80, SlotH = 88, RowH = 56;
        /// <summary>Dải dưới hàng ô cho tối đa 2 đường nối phản ứng (EMOTIONAL_REWARD_V1 §3).</summary>
        const float LinkH = 20, LinkStep = 8, LinkThick = 3;
        /// <summary>Dải sáng chạy từ ô này sang ô kia khi vừa mở phản ứng mới.</summary>
        const float LinkRunSeconds = 0.3f;

        ScreenChrome _chrome;
        RectTransform _slots, _links, _roster, _side;
        /// <summary>Phản ứng đã thấy ở lần dựng trước: chỉ phản ứng vừa mở mới chạy hiệu ứng. Null = lần dựng đầu.</summary>
        HashSet<string> _seenReactions;
        readonly HashSet<string> _freshReactions = new HashSet<string>();
        UiButton _fight;
        string _stage, _tactics, _signature;
        string[] _lineup = new string[PveCatalog.TeamMax];
        PrepScreenVM _vm;

        protected override void Build()
        {
            var s = Ctx.State;
            _stage = Link.Arg("stage") ?? PvePresenter.NextStage(s, Ctx.Rules.Pve).Id;
            _tactics = s.Pve.Tactics;
            // Mặc định: đội lần trước, bỏ rồng không còn dùng được (S41 §5.1).
            for (int i = 0; i < _lineup.Length; i++)
            {
                var d = s.Dragon(s.Pve.LastLineup[i]);
                _lineup[i] = d != null && PvePresenter.Ineligible(d, Ctx.Now) == null ? d.Id : null;
            }

            _chrome = ScreenChrome.Build((RectTransform)transform, "pve_prep", Ctx.Root);

            var left = Ui.Node("Left", _chrome.Body);
            Ui.Stretch(left, 0, SideW + Tokens.Space3, 0, 0);
            _slots = Ui.Node("Slots", left);
            _slots.anchorMin = new Vector2(0, 1);
            _slots.anchorMax = new Vector2(1, 1);
            _slots.pivot = new Vector2(0.5f, 1);
            _slots.sizeDelta = new Vector2(0, SlotH + 20);
            _slots.anchoredPosition = Vector2.zero;
            UxId.Tag(_slots.gameObject, "prep.slots");
            Ui.Row(_slots, Tokens.Space2, TextAnchor.LowerLeft);

            // Đường nối phản ứng nằm ngay dưới hàng ô, ngoài layout của hàng.
            _links = Ui.Node("Links", left);
            _links.anchorMin = new Vector2(0, 1);
            _links.anchorMax = new Vector2(1, 1);
            _links.pivot = new Vector2(0.5f, 1);
            _links.sizeDelta = new Vector2(0, LinkH);
            _links.anchoredPosition = new Vector2(0, -(SlotH + 20));
            UxId.Tag(_links.gameObject, "prep.reaction_links");

            var area = Ui.Node("Roster", left);
            Ui.Stretch(area, 0, 0, SlotH + 20 + LinkH + Tokens.Space1, 0);
            _roster = Ui.ScrollV(area, Tokens.Space1, out _);
            UxId.Tag(area.gameObject, "prep.roster");

            var side = Ui.Panel(_chrome.Body, "Side", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(1, 0);
            srt.anchorMax = new Vector2(1, 1);
            srt.pivot = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(SideW, 0);
            srt.anchoredPosition = Vector2.zero;
            var sideArea = Ui.Node("List", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12 + Tokens.TouchPrimary + Tokens.Space2);
            _side = Ui.ScrollV(sideArea, Tokens.Space2, out _);

            _fight = Ui.Button(srt, ButtonKind.Primary, "", "prep.fight");
            Ui.Place((RectTransform)_fight.transform, Ui.BottomCenter, new Vector2(0, 12), new Vector2(SideW - 24, Tokens.TouchPrimary));
            _fight.Clicked += () => Pve.Fight(Ctx, _vm?.Fight, OnResultTarget);
        }

        public override void Refresh()
        {
            _vm = PvePresenter.Prep(Ctx.State, _stage, _lineup, _tactics, Ctx.Now, Loc.Current, Ctx.Rules);
            _stage = _vm.StageId;
            _chrome.Title.text = _vm.TitleText;
            ActionBinder.Apply(_fight, _vm.Fight);

            var sb = new StringBuilder(_vm.TacticsText);
            foreach (var d in _vm.Slots) sb.Append('|').Append(d?.DragonId).Append(d?.ReasonText);
            foreach (var d in _vm.Roster) sb.Append('|').Append(d.DragonId).Append(d.Eligible).Append(d.ReasonText).Append(d.LevelText).Append(d.HpText);
            sb.Append(_vm.AutoFill != null).Append(_vm.FewerText);
            foreach (var h in _vm.Reactions) sb.Append('|').Append(h.ReactionId).Append(h.FromSlot).Append(h.ToSlot);
            sb.Append(_vm.MoreReactionsText);
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            TrackReactions();
            BuildSlots();
            BuildLinks();
            BuildRoster();
            BuildSide();
        }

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

        static float SlotCenterX(int slot) => slot * (SlotW + Tokens.Space2) + SlotW / 2f;

        /// <summary>
        /// Mỗi gợi ý là một dải mảnh dưới hai ô, nửa đầu màu nguyên tố gây trạng thái, nửa sau màu nguyên tố kích hoạt,
        /// có vạch đứng chạm đáy hai ô và chấm giữa. Gợi ý thứ hai thấp hơn một bậc để hai dải không chồng nhau.
        /// </summary>
        void BuildLinks()
        {
            Pve.Clear(_links);
            for (int k = 0; k < _vm.Reactions.Count; k++)
            {
                var h = _vm.Reactions[k];
                float xa = SlotCenterX(h.FromSlot), xb = SlotCenterX(h.ToSlot);
                float y = -(4 + k * LinkStep);
                float tick = -y;
                bool rightward = xb >= xa;
                Color ca = Tokens.Element(h.FromElementId), cb = Tokens.Element(h.ToElementId);

                var tickA = Ui.Image(_links, "TickA_" + h.ReactionId, ca);
                Ui.Place(tickA.rectTransform, Ui.TopLeft, new Vector2(xa - LinkThick / 2f, 0), new Vector2(LinkThick, tick + LinkThick));
                var tickB = Ui.Image(_links, "TickB_" + h.ReactionId, cb);
                Ui.Place(tickB.rectTransform, Ui.TopLeft, new Vector2(xb - LinkThick / 2f, 0), new Vector2(LinkThick, tick + LinkThick));

                // Thân dải: pivot ở phía ô gây trạng thái để hiệu ứng chạy từ ô đó sang ô kia.
                var bar = Ui.Node("Link_" + h.ReactionId, _links);
                bar.anchorMin = bar.anchorMax = Ui.TopLeft;
                bar.pivot = new Vector2(rightward ? 0f : 1f, 1f);
                bar.sizeDelta = new Vector2(Mathf.Abs(xb - xa), LinkThick);
                bar.anchoredPosition = new Vector2(xa, y);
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
            for (int i = 0; i < PveCatalog.TeamMax; i++)
            {
                var col = Ui.Node("Slot" + i, _slots);
                Ui.Size(col, SlotW, SlotH + 20);
                // Nhãn hàng trên ô đầu mỗi hàng: Trước (0–1), Sau (2–4).
                if (i == 0 || i == 2)
                {
                    var lbl = Ui.Text(col, "Row", Loc.Get(i == 0 ? "ui.prep.front" : "ui.prep.back"), Tokens.TypeCaption, Tokens.TextSecondary);
                    Ui.Place(lbl.rectTransform, Ui.TopLeft, Vector2.zero, new Vector2(SlotW, 16));
                }
                var d = _vm.Slots[i];
                var box = Ui.Image(col, "Box", d == null ? Tokens.BgPanel : Tokens.BgRaised, Tokens.RadiusM, raycast: true);
                Ui.Place(box.rectTransform, Ui.BottomLeft, Vector2.zero, new Vector2(SlotW, SlotH));
                UxId.Tag(box.gameObject, "prep.slot." + i);
                if (d == null)
                {
                    var plus = Ui.Text(box.rectTransform, "Empty", Loc.Format("ui.prep.empty_slot", ("n", (i + 1).ToString())),
                        Tokens.TypeBody, Tokens.TextTertiary, TextAnchor.MiddleCenter);
                    Ui.Stretch(plus.rectTransform);
                    continue;
                }
                var chip = Ui.Image(box.rectTransform, "Element", Tokens.Element(d.ElementId), 14);
                Ui.Place(chip.rectTransform, Ui.TopCenter, new Vector2(0, -8), new Vector2(28, 28));
                var name = Ui.Text(box.rectTransform, "Name", d.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter);
                Ui.Place(name.rectTransform, Ui.TopCenter, new Vector2(0, -40), new Vector2(SlotW - 8, 16));
                var lv = Ui.Text(box.rectTransform, "Level", d.LevelText + " · " + d.HpText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter);
                Ui.Place(lv.rectTransform, Ui.TopCenter, new Vector2(0, -56), new Vector2(SlotW - 8, 16));
                var match = Ui.Text(box.rectTransform, "Match", d.MatchText, Tokens.TypeCaption,
                    d.Match > 0 ? Tokens.SuccessText : d.Match < 0 ? Tokens.DangerText : Tokens.TextSecondary, TextAnchor.MiddleCenter);
                Ui.Place(match.rectTransform, Ui.BottomCenter, new Vector2(0, 2), new Vector2(SlotW - 8, 16));
                // Chạm ô có rồng = bỏ rồng khỏi đội.
                int slot = i;
                var btn = box.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    _lineup[slot] = null;
                    Refresh();
                });
            }
        }

        void BuildRoster()
        {
            Pve.Clear(_roster);
            foreach (var d in _vm.Roster)
            {
                var row = Ui.Image(_roster, "Dragon_" + d.DragonId, d.InTeam ? Tokens.BgPanelOpaque : Tokens.BgRaised, Tokens.RadiusM, raycast: true);
                Ui.Size(row, null, RowH);
                UxId.Tag(row.gameObject, "prep.roster.row");
                var rt = row.rectTransform;
                var cg = row.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = d.Eligible || d.InTeam ? 1f : 0.5f;
                var chip = Ui.Image(rt, "Element", Tokens.Element(d.ElementId), 14);
                Ui.Place(chip.rectTransform, Ui.MiddleLeft, new Vector2(12, 0), new Vector2(28, 28));
                var name = Ui.Text(rt, "Name", d.NameText + " · " + d.LevelText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(52, -6), new Vector2(200, 22));
                var info = Ui.Text(rt, "Info", d.ElementText + " · " + d.HpText, Tokens.TypeCaption, Tokens.TextSecondary);
                Ui.Place(info.rectTransform, Ui.BottomLeft, new Vector2(52, 8), new Vector2(200, 16));
                var right = Ui.Text(rt, "State", d.ReasonText ?? d.MatchText, Tokens.TypeCaption,
                    d.ReasonText != null ? Tokens.TextSecondary : d.Match > 0 ? Tokens.SuccessText : d.Match < 0 ? Tokens.DangerText : Tokens.TextSecondary,
                    TextAnchor.MiddleRight, true);
                Ui.Place(right.rectTransform, Ui.MiddleRight, new Vector2(-12, 0), new Vector2(150, 40));

                var vm = d;
                var btn = row.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => Pick(vm));
            }
        }

        void Pick(PrepDragonVM d)
        {
            if (d.InTeam)
            {
                int at = Array.IndexOf(_lineup, d.DragonId);
                if (at >= 0) _lineup[at] = null;
                Refresh();
                return;
            }
            if (!d.Eligible)
            {
                Ctx.Root.Toast(d.ReasonText, ToastKind.Info);
                return;
            }
            int free = Array.IndexOf(_lineup, null);
            if (free < 0) return;
            _lineup[free] = d.DragonId;
            Refresh();
        }

        void BuildSide()
        {
            Pve.Clear(_side);
            Pve.Header(_side, Loc.Get("ui.prep.enemies"), null);
            Pve.Enemies(_side, _vm.Enemies, null);

            var tactics = Ui.Button(_side, ButtonKind.Secondary, _vm.TacticsText, "prep.tactics");
            Ui.Size(tactics, null, Tokens.TouchMin);
            tactics.Clicked += () =>
            {
                int i = Array.IndexOf(PvePresenter.Tactics, _tactics);
                _tactics = PvePresenter.Tactics[(i + 1) % PvePresenter.Tactics.Length];
                Refresh();
            };
            Ui.Text(_side, "TacticsDesc", _vm.TacticsDesc, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);

            if (_vm.FewerText != null)
            {
                var warn = Ui.Text(_side, "Fewer", _vm.FewerText, Tokens.TypeCaption, Tokens.Warning, TextAnchor.UpperLeft, true);
                UxId.Tag(warn.gameObject, "prep.fewer");
            }
            BuildReactionCards();
            if (_vm.AutoFill != null)
            {
                var fill = Ui.Button(_side, ButtonKind.Secondary, _vm.AutoFill.LabelText, _vm.AutoFill.UxId);
                Ui.Size(fill, null, Tokens.TouchMin);
                fill.Clicked += () =>
                {
                    var s = Ctx.State;
                    for (int i = 0; i < _lineup.Length; i++) _lineup[i] = s.Pve.LastLineup[i];
                    _tactics = s.Pve.Tactics;
                    Refresh();
                };
            }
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
                Ui.Row(head, Tokens.Space1);
                Ui.Size(head, null, 22);
                var a = Ui.Image(head, "From", Tokens.Element(h.FromElementId), 6);
                Ui.Size(a, 12, 12);
                var b = Ui.Image(head, "To", Tokens.Element(h.ToElementId), 6);
                Ui.Size(b, 12, 12);
                var title = Ui.Text(head, "Title", h.TitleText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Size(title, null, 22, 1);
                var tag = Ui.Image(head, "Tag", Tokens.BgPanelOpaque, Tokens.RadiusPill);
                var tagText = Ui.Text(tag.rectTransform, "Text", h.TagText, Tokens.TypeCaption, Tokens.BrandPrimary, TextAnchor.MiddleCenter);
                Ui.Stretch(tagText.rectTransform, 6, 6, 0, 0);
                Ui.Size(tag, tagText.preferredWidth + 12, 20);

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
        bool OnResultTarget(string target) => target == "pve_prep?stage=" + _stage;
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
            Ui.Size(row, null, 20);
            var t = Ui.Text(row, "Text", text, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Stretch(t.rectTransform);
            if (right != null)
            {
                var r = Ui.Text(row, "Right", right, Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.MiddleRight);
                Ui.Stretch(r.rectTransform);
            }
        }

        public static void Enemies(RectTransform parent, System.Collections.Generic.List<EnemyChipVM> enemies, string bossText)
        {
            foreach (var e in enemies)
            {
                var row = Ui.Node("Enemy", parent);
                Ui.Size(row, null, 24);
                Ui.Row(row, Tokens.Space2);
                Ui.ElementChip(row, e.ElementId, e.ElementText);
                var t = Ui.Text(row, "Name", e.NameText + " · " + e.LevelText, Tokens.TypeCaption,
                    e.Boss ? Tokens.DangerText : Tokens.TextPrimary, TextAnchor.MiddleLeft, false, e.Boss ? FontStyle.Bold : FontStyle.Normal);
                Ui.Size(t, null, 24, 1);
            }
            if (bossText != null) Ui.Text(parent, "Boss", bossText, Tokens.TypeCaption, Tokens.DangerText, TextAnchor.MiddleLeft, true, FontStyle.Bold);
        }

        public static void Rewards(RectTransform parent, System.Collections.Generic.List<RewardVM> rewards, bool dim, string uxId)
        {
            var row = Ui.Node("Rewards", parent);
            Ui.Row(row, Tokens.Space1);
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
            ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "pve_result",
                Title = vm.TitleText,
                Closable = false,
                Width = 400,
                BuildBody = (body, c) => ResultBody(body, c, vm, stay),
            });
        }

        static void ResultBody(RectTransform body, GameContext ctx, PveResultVM vm, Func<string, bool> stay)
        {
            var head = Ui.Node("Head", body);
            Ui.Row(head, Tokens.Space2);
            Ui.Size(head, null, Tokens.TouchMin);
            var time = Ui.Text(head, "Time", vm.TimeText, Tokens.TypeCaption, Tokens.TextSecondary);
            Ui.Size(time, null, Tokens.TouchMin, 1);
            if (ctx.LastBattle != null && ctx.LastBattle.Log.Count > 0)
            {
                // UI_pve_result_replay: phát lại nhật ký đã có, không gửi lại trận.
                var again = Ui.Button(head, ButtonKind.Flat, Loc.Get("ui.replay.again"), "result.replay");
                Ui.FitWidth(again, 96);
                again.Clicked += () =>
                {
                    ctx.Root.CloseDialog();
                    ctx.Root.Open("battle_replay");
                };
            }
            if (vm.Rewards.Count > 0) Rewards(body, vm.Rewards, false, "result.rewards");
            if (vm.EggText != null) Ui.Text(body, "Egg", vm.EggText, Tokens.TypeBody, Tokens.BrandPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            foreach (var (name, xp) in vm.Xp)
            {
                var row = Ui.Node("Xp", body);
                Ui.Size(row, null, 18);
                var n = Ui.Text(row, "Name", name, Tokens.TypeCaption, Tokens.TextPrimary);
                Ui.Stretch(n.rectTransform);
                var x = Ui.Text(row, "Value", xp, Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.MiddleRight);
                Ui.Stretch(x.rectTransform);
            }
            if (vm.LeftText != null) Ui.Text(body, "Left", vm.LeftText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            if (vm.NoRewardText != null) Ui.Text(body, "NoReward", vm.NoRewardText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            if (vm.TipText != null)
            {
                var tip = Ui.Text(body, "Tip", vm.TipText, Tokens.TypeCaption, Tokens.Info, TextAnchor.MiddleLeft, true);
                UxId.Tag(tip.gameObject, "result.tip");
            }

            var actions = Ui.Node("Actions", body);
            Ui.Row(actions, Tokens.TouchGap, TextAnchor.MiddleRight);
            Ui.Size(actions, null, Tokens.TouchPrimary);
            foreach (var a in vm.Secondary) AddAction(actions, ctx, a, ButtonKind.Secondary, stay);
            AddAction(actions, ctx, vm.Primary, ButtonKind.Primary, stay);
        }

        static void AddAction(RectTransform row, GameContext ctx, ActionVM a, ButtonKind kind, Func<string, bool> stay)
        {
            var b = Ui.Button(row, kind, a.LabelText, a.UxId);
            Ui.FitWidth(b, kind == ButtonKind.Primary ? 120 : 96);
            b.Clicked += () =>
            {
                ctx.Root.CloseDialog();
                if (a.Target == "island") ctx.Root.CloseAllScreens();
                else if (stay == null || !stay(a.Target)) ctx.Root.Open(a.Target);
            };
        }
    }
}
