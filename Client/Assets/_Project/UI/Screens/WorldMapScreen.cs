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
    /// <summary>
    /// Quần đảo (S72 `world_map`, P2) — bản xem trước chỉ có ở bản dev. Biển kéo ngang, mỗi điểm GameData là một đảo
    /// tròn có ký hiệu (số bậc cho mỏ, ⚓ bến nhà), tuyến biển/đất nối điểm; điểm chưa đủ Nhà chính mờ kèm "NC n".
    /// Chạm một đảo mở thẻ phải: loại, trữ lượng, khoảng cách từ bến, điều kiện mở; Gửi đoàn khóa có lý do.
    /// Chưa có: ảnh chunk, sương mù, zoom, đoàn (chờ cổng P2 và thao tác viễn chinh).
    /// </summary>
    public sealed class WorldMapScreen : ViewBase
    {
        const float Tile = 44, Dot = 36, DetailW = 248;

        ScreenChrome _chrome;
        RectTransform _content, _detail;
        ScrollRect _scroll;
        WorldMapVM _vm;
        string _selected;
        readonly Dictionary<string, (UiButton Button, Image Ring)> _nodes = new Dictionary<string, (UiButton, Image)>();

        protected override void Build()
        {
            _selected = Link.Arg("poi");
            _chrome = ScreenChrome.Build((RectTransform)transform, "world_map", Ctx.Root);

            var area = Ui.Node("Map", _chrome.Body);
            Ui.Stretch(area, 0, DetailW + Tokens.Space3, 0, 0);
            var sea = Ui.Image(area, "Sea", WorldKit.Pal("sea", "#2F7FB8"), Tokens.RadiusM, raycast: true);
            Ui.Stretch(sea.rectTransform);
            UxId.Tag(sea.gameObject, "world.map");
            _scroll = area.gameObject.AddComponent<ScrollRect>();
            _scroll.vertical = false;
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

            var note = Ui.Text(area, "Note", "", Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.LowerLeft);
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

            _vm = WorldMapPresenter.Screen(Ctx.State, WorldCatalog.P2Preview, _selected, Loc.Current);
            _chrome.Title.text = _vm.TitleText;
            note.text = _vm.NoteText;
            BuildMap();
        }

        public override void Tick() { }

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
            }
            foreach (var n in _vm.Nodes) AddNode(n);
            Refresh();
        }

        void AddNode(WorldNodeVM n)
        {
            var root = Ui.Node("Poi_" + n.Id, _content);
            root.anchorMin = root.anchorMax = new Vector2(0, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = At(n.X, n.Y);
            root.sizeDelta = new Vector2(Tile * 2, Tile);

            var island = Ui.Image(root, "Island", WorldKit.Pal("sand", "#E8D49A"), (Dot + 10) * 0.5f);
            Ui.Place(island.rectTransform, Ui.Center, Vector2.zero, new Vector2(Dot + 10, Dot + 10));
            island.raycastTarget = false;
            var ring = Ui.Ring(root, "Selected", Tokens.Pal("selected", "#FFD166"), (Dot + 16) * 0.5f, 3);
            Ui.Place(ring.rectTransform, Ui.Center, Vector2.zero, new Vector2(Dot + 16, Dot + 16));

            var b = Ui.Button(root, ButtonKind.Flat, n.Glyph, n.UxId, new Vector2(Dot, Dot));
            Ui.Place((RectTransform)b.transform, Ui.Center, Vector2.zero, new Vector2(Dot, Dot));
            b.Background.sprite = SpriteFactory.Circle();
            b.Background.color = KindColor(n.Kind);
            if (b.Outline != null) b.Outline.gameObject.SetActive(false);
            string id = n.Id;
            b.Clicked += () =>
            {
                _selected = id;
                Refresh();
            };

            var name = Ui.Text(root, "Name", n.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperCenter);
            Ui.Place(name.rectTransform, Ui.TopCenter, new Vector2(0, -(Tile * 0.5f + Dot * 0.5f + 4)), new Vector2(Tile * 3, 16));
            name.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.85f);
            name.raycastTarget = false;
            if (n.LockText != null)
            {
                var lk = Ui.Text(root, "Lock", n.LockText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.LowerCenter);
                Ui.Place(lk.rectTransform, Ui.BottomCenter, new Vector2(0, Tile * 0.5f + Dot * 0.5f + 2), new Vector2(Tile * 2, 14));
                lk.raycastTarget = false;
                var g = root.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0.55f;
            }
            _nodes[n.Id] = (b, ring);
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

        public override void Refresh()
        {
            if (_content == null) return;
            var previous = _vm;
            _vm = WorldMapPresenter.Screen(Ctx.State, WorldCatalog.P2Preview, _selected, Loc.Current);
            _selected = _vm.Detail?.Id;
            foreach (var n in _vm.Nodes)
                if (_nodes.TryGetValue(n.Id, out var v)) v.Ring.gameObject.SetActive(n.Selected);
            if (previous?.Detail?.Id != _vm.Detail?.Id || _detail.childCount == 0) BuildDetail();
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
