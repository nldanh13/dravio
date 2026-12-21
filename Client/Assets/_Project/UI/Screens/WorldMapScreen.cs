using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>Shared, pannable map. Only a live campaign can issue server commands.</summary>
    public sealed partial class WorldMapScreen : ViewBase
    {
        const float DetailW = 248;
        float Tile => _live ? 64 : 44;
        float Dot => _live ? 46 : 36;
        bool _live, _lastBlocked, _waitingOnNode;
        long _lastRevision = -1;
        Text _note;
        readonly Dictionary<string, Image> _routes = new Dictionary<string, Image>();

        ScreenChrome _chrome;
        RectTransform _content, _detail;
        ScrollRect _scroll;
        WorldMapVM _vm;
        string _selected;
        readonly Dictionary<string, (UiButton Button, Image Ring, Text Name, Image Island, Image Badge, Text Lock)> _nodes =
            new Dictionary<string, (UiButton, Image, Text, Image, Image, Text)>();
        readonly List<Rect> _nameBounds = new List<Rect>();

        protected override void Build()
        {
            _live = Ctx.Campaign && WorldMapPresenter.Available(Ctx.State);
            _selected = Link.Arg("poi");
            if (_live && _selected == null && Ctx.State.World.Missions.Count > 0)
                _selected = Ctx.State.World.Missions[0].PoiId;
            _chrome = ScreenChrome.Build((RectTransform)transform, "world_map", Ctx.Root);

            var area = Ui.Node("Map", _chrome.Body);
            Ui.Stretch(area, 0, DetailW + Tokens.Space3, 0, 0);
            var sea = Ui.Image(area, "Sea", WorldKit.Pal("sea", "#2F7FB8"), Tokens.RadiusM, raycast: true);
            Ui.Stretch(sea.rectTransform);
            UxId.Tag(sea.gameObject, "world.map");
            _scroll = area.gameObject.AddComponent<ScrollRect>();
            _scroll.vertical = true; // narrow/short viewports must reach every row
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Ui.Node("Viewport", area);
            Ui.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            _content = Ui.Node("Content", viewport);
            _content.anchorMin = new Vector2(0, 0.5f);
            _content.anchorMax = new Vector2(0, 0.5f);
            _content.pivot = new Vector2(0, 0.5f);
            _scroll.viewport = viewport;
            _scroll.content = _content;

            var note = _note = Ui.Text(area, "Note", "", Tokens.TypeCaption, Tokens.TextOnScene, TextAnchor.LowerLeft);
            Ui.Place(note.rectTransform, Ui.BottomLeft, new Vector2(Tokens.Space2, Tokens.Space2), new Vector2(360, 18));
            note.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            note.raycastTarget = false;
            UxId.Tag(note.gameObject, "world.note");

            var detail = Ui.Panel(_chrome.Body, "Detail", Tokens.RadiusL);
            _detail = detail.rectTransform;
            _detail.anchorMin = new Vector2(1, 0);
            _detail.anchorMax = new Vector2(1, 1);
            _detail.pivot = new Vector2(1, 0.5f);
            _detail.offsetMin = new Vector2(-DetailW, 0);
            _detail.offsetMax = Vector2.zero;
            UxId.Tag(detail.gameObject, "world.detail");

            _vm = WorldMapPresenter.Screen(Ctx.State, WorldCatalog.P2Preview, _selected, Loc.Current, Ctx.Now);
            _chrome.Title.text = _vm.TitleText;
            note.text = _vm.NoteText;
            if (_live) BuildControls(area);
            BuildMap();
        }

        public override bool OnBack() => _live && RealmPanel.TryClose();

        void OnEnable()
        {
            // A flight can return while a replay covers the chart.
            if (_live && _content != null) Redraw();
        }

        public override void Tick()
        {
            if (!_live) return;
            if (_waitingOnNode && Ctx.State.World.Stock(_selected, Ctx.Now) > 0) Redraw();
            else UpdateTimers();
        }

        Vector2 At(int x, int y) => new Vector2((x + 0.5f) * Tile, -(y + 0.5f) * Tile + _vm.Rows * Tile * 0.5f);

        void BuildMap()
        {
            _content.sizeDelta = new Vector2(_vm.Columns * Tile, _vm.Rows * Tile);
            foreach (var r in _vm.Routes)
            {
                var a = At(r.FromX, r.FromY);
                var b = At(r.ToX, r.ToY);
                var line = Ui.Image(_content, "Route_" + r.Id,
                    r.Sea ? WorldKit.Pal("shallow", "#8FD3F0", 0.7f) : WorldKit.Pal("sand", "#E8D49A", 0.9f));
                var rt = line.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = (a + b) * 0.5f;
                rt.sizeDelta = new Vector2(Vector2.Distance(a, b), r.Sea ? 3 : 5);
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                line.raycastTarget = false;
                _routes.Add(r.Id, line);
            }
            foreach (var n in _vm.Nodes) AddNode(n);
        }

        void AddNode(WorldNodeVM n)
        {
            var root = Ui.Node("Poi_" + n.Id, _content);
            root.anchorMin = root.anchorMax = new Vector2(0, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = At(n.X, n.Y);
            root.sizeDelta = new Vector2(Tile * 2, Tile);

            var island = Ui.Image(root, "Island", Color.white);
            island.sprite = SpriteFactory.MapIsland(n.Kind);
            island.type = Image.Type.Simple;
            Ui.Place(island.rectTransform, Ui.Center, Vector2.zero, new Vector2(Dot + 8, Dot + 8));
            island.raycastTarget = false;
            var ring = Ui.Ring(root, "Selected", Tokens.Pal("selected", "#FFD166"), (Dot + 16) * 0.5f, 3);
            Ui.Place(ring.rectTransform, Ui.Center, Vector2.zero, new Vector2(Dot + 16, Dot + 16));

            // The full grid cell is the target; a small badge leaves the
            // island art visible and still conveys the original tier/glyph.
            var b = Ui.Button(root, ButtonKind.Flat, n.Glyph, n.UxId, new Vector2(Tile, Tile));
            Ui.Place((RectTransform)b.transform, Ui.Center, Vector2.zero, new Vector2(Tile, Tile));
            b.Background.color = Color.clear;
            if (b.Outline != null) b.Outline.gameObject.SetActive(false);
            var badge = Ui.Image(b.transform, "KindBadge", KindColor(n.Kind), 10);
            Ui.Place(badge.rectTransform, Ui.BottomRight, new Vector2(-1, 1), new Vector2(20, 20));
            badge.raycastTarget = false;
            b.Label.transform.SetAsLastSibling();
            Ui.Place(b.Label.rectTransform, Ui.BottomRight, new Vector2(-1, 1), new Vector2(20, 20));
            b.Label.fontSize = Mathf.Min(b.Label.fontSize, 14);
            b.Label.alignment = TextAnchor.MiddleCenter;
            Ui.Bold(b.Label);
            b.Label.raycastTarget = false;
            string id = n.Id;
            b.Clicked += () =>
            {
                Select(id);
            };

            var name = Ui.Text(root, "Name", n.NameText, Tokens.TypeCaption, Tokens.TextOnScene, TextAnchor.UpperCenter, true);
            // Wrap long translations inside a bounded two-line label.
            Ui.Place(name.rectTransform, Ui.TopCenter, new Vector2(0, -(Tile * 0.5f + Dot * 0.5f + 4)), new Vector2(96, 30));
            name.resizeTextForBestFit = true;
            name.resizeTextMaxSize = name.fontSize;
            name.resizeTextMinSize = Mathf.Min(name.fontSize, 10);
            name.verticalOverflow = VerticalWrapMode.Truncate;
            name.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.85f);
            name.raycastTarget = false;
            var lk = Ui.Text(root, "Lock", n.LockText ?? "", Tokens.TypeCaption, Tokens.TextOnScene, TextAnchor.LowerCenter);
            Ui.Place(lk.rectTransform, Ui.BottomCenter, new Vector2(0, Tile * 0.5f + Dot * 0.5f + 2), new Vector2(Tile * 2, 14));
            lk.raycastTarget = false;
            lk.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.85f);
            _nodes[n.Id] = (b, ring, name, island, badge, lk);
            ApplyNode(n);
        }

        static Color KindColor(string kind)
        {
            if (kind.StartsWith("res.")) return Tokens.Pal(kind, "#7A7A7A");
            switch (kind)
            {
                case "home_anchor": return Tokens.BrandPrimary;
                case "npc": return Tokens.Pal("npc", "#7E5BB5");
                default: return Tokens.Pal("unknown", "#6F7A83");
            }
        }

        void Redraw()
        {
            _lastRevision = -1;
            Refresh();
        }

        public override void Refresh()
        {
            if (_content == null || !isActiveAndEnabled) return;
            // A room heartbeat with no state change must not rebuild the roster
            // while the player scrolls it or holds down a command button.
            if (_live && _lastRevision == Ctx.State.Revision && _lastBlocked == Blocked) return;
            _lastRevision = Ctx.State.Revision;
            _lastBlocked = Blocked;
            _waitingOnNode = false;
            var previous = _vm;
            _vm = WorldMapPresenter.Screen(Ctx.State, WorldCatalog.P2Preview, _selected, Loc.Current, Ctx.Now);
            _selected = _vm.Detail?.Id;
            foreach (var n in _vm.Nodes) ApplyNode(n);
            LayoutNames();
            if (_live)
            {
                _note.text = _vm.NoteText;
                RefreshFlightPlan();
                RefreshMarkers();
                return;
            }
            if (!SameDetail(previous?.Detail, _vm.Detail) || _detail.childCount == 0) BuildDetail();
        }

        void ApplyNode(WorldNodeVM n)
        {
            if (!_nodes.TryGetValue(n.Id, out var v)) return;
            v.Ring.gameObject.SetActive(n.Selected);
            v.Name.text = n.NameText;
            if (_live)
            {
                v.Button.SetLabel(n.Glyph);
                v.Island.sprite = SpriteFactory.MapIsland(n.Kind);
                v.Island.gameObject.SetActive(n.Kind != "fog");
                ApplyFog(n, v.Island.rectTransform.parent);
            }
            v.Lock.text = n.LockText ?? "";
            v.Lock.gameObject.SetActive(n.Locked);
            v.Island.color = n.Locked ? new Color(0.72f, 0.76f, 0.80f, 0.82f) : Color.white;
            var fill = KindColor(n.Kind);
            fill.a = n.Locked ? 0.80f : 1f;
            v.Badge.color = fill;
            v.Button.Label.color = Tokens.On(fill, Tokens.TextOnScene);
        }

        static bool SameDetail(WorldPoiDetailVM a, WorldPoiDetailVM b)
        {
            if (a == null || b == null) return a == b;
            if (a.Id != b.Id || a.NameText != b.NameText || a.KindText != b.KindText ||
                a.Send.Enabled != b.Send.Enabled || a.Send.LabelText != b.Send.LabelText ||
                a.Send.DisabledReasonText != b.Send.DisabledReasonText || a.Lines.Count != b.Lines.Count) return false;
            for (int i = 0; i < a.Lines.Count; i++)
                if (a.Lines[i] != b.Lines[i]) return false;
            return true;
        }

        // Selected name is always first. Hide only conflicting decorative text;
        // every island remains selectable, with its full name in the detail card.
        void LayoutNames()
        {
            _nameBounds.Clear();
            foreach (var n in _vm.Nodes) if (n.Selected) PlaceName(n);
            foreach (var n in _vm.Nodes) if (!n.Selected) PlaceName(n);
        }

        void PlaceName(WorldNodeVM n)
        {
            if (!_nodes.TryGetValue(n.Id, out var node)) return;
            var p = At(n.X, n.Y);
            var bounds = new Rect(p.x - 48, p.y - Dot * 0.5f - 34, 96, 30);
            bool show = !_live || n.Kind != "fog" || n.Selected;
            foreach (var other in _nameBounds)
                if (other.Overlaps(bounds)) { show = false; break; }
            node.Name.gameObject.SetActive(show);
            if (show) _nameBounds.Add(bounds);
        }

        void BuildDetail()
        {
            for (int i = _detail.childCount - 1; i >= 0; i--)
            {
                var c = _detail.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
            var d = _vm.Detail;
            if (d == null) return;
            var col = Ui.Node("Col", _detail);
            Ui.Stretch(col, 12, 12, 12, 12 + Tokens.TouchMin + Tokens.Space2);
            Ui.Column(col, Tokens.Space2);
            var title = Ui.Text(col, "Name", d.NameText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UxId.Tag(title.gameObject, "world.detail.name");
            Ui.Text(col, "Kind", d.KindText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            foreach (var line in d.Lines)
                Ui.Text(col, "Line", line, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            var send = Ui.Button(_detail, ButtonKind.Primary, "", d.Send.UxId);
            Ui.Place((RectTransform)send.transform, Ui.BottomCenter, new Vector2(0, 12), new Vector2(DetailW - 24, Tokens.TouchMin));
            ActionBinder.Apply(send, d.Send);
        }
    }
}
