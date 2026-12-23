using System.Collections.Generic;
using Dravio.Core.Text;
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
    public sealed partial class WorldMapScreen
    {
        sealed class Marker
        {
            public RectTransform Root;
            public WorldFlightMarker Dragon;
            public WorldFlightPath Path;
        }

        readonly Dictionary<string, Marker> _markers = new Dictionary<string, Marker>();
        readonly List<string> _expired = new List<string>();
        bool _focusSelection = true;
        long _sampleAt;
        float _sampleTime;
        static WorldCatalog Catalog => WorldCatalog.P2Preview;
        static string T(string vi, string en) => new Text2(vi, en).Get(Loc.Current);

        void BuildControls(RectTransform area)
        {
            if (RealmPanel.Available(Ctx))
            {
                var social = Ui.Button(_chrome.TopRight, ButtonKind.Primary, T("Vương quốc", "Realm"), "world.realm");
                Ui.FitWidth(social, 132);
                social.Clicked += () =>
                {
                    if (RealmPanel.Available(Ctx)) RealmPanel.Open((RectTransform)transform, Ctx);
                };
            }
            var fleet = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, T("Bến nhà", "Harbour"), "world.home");
            Ui.FitWidth(fleet, 104);
            fleet.Clicked += () => Select(WorldMapPresenter.HomeId, true);

            // Reserve the strip for controls so it can never obscure a far corner island.
            Ui.Stretch(_scroll.viewport, 0, 0, 0, Tokens.TouchMin + Tokens.Space1);
            var rail = Ui.Image(area, "ChartTools", Tokens.BgRaised);
            var rt = rail.rectTransform;
            rt.anchorMin = Ui.BottomLeft;
            rt.anchorMax = Ui.BottomRight;
            rt.pivot = Ui.BottomCenter;
            rt.sizeDelta = new Vector2(0, Tokens.TouchMin + Tokens.Space1);
            _note.transform.SetParent(rt, false);
            _note.color = Tokens.TextPrimary;
            _note.alignment = TextAnchor.MiddleLeft;
            Ui.Stretch(_note.rectTransform, Tokens.Space2, 2 * Tokens.TouchMin + 8);
            _note.GetComponent<Shadow>().enabled = false;
            foreach (int direction in new[] { -1, 1 })
            {
                var zoom = Ui.Button(area, ButtonKind.Icon, direction > 0 ? "+" : "−", direction > 0 ? "world.plus" : "world.minus");
                Ui.Place((RectTransform)zoom.transform, Ui.BottomRight,
                    new Vector2(direction > 0 ? -2 : -Tokens.TouchMin - 4, 2), Vector2.one * Tokens.TouchMin);
                zoom.Clicked += () => ScaleMap(_content.localScale.x + direction * .2f);
            }
            _scroll.scrollSensitivity = 0;
            _scroll.verticalNormalizedPosition = .5f;
            BuildFlightPanel();
        }

        void ScaleMap(float factor, Vector2? screen = null)
        {
            float before = _content.localScale.x;
            factor = Mathf.Clamp(factor, .8f, 1.8f);
            if (Mathf.Approximately(before, factor)) return;
            Vector2 center = new Vector2(_scroll.viewport.rect.width * .5f, 0);
            if (screen.HasValue && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _scroll.viewport, screen.Value, null, out var local)) center += local;
            _scroll.StopMovement();
            _content.anchoredPosition = center + (_content.anchoredPosition - center) * (factor / before);
            _content.localScale = new Vector3(factor, factor, 1);
        }

        void Select(string id, bool focus = false)
        {
            if (_selected != id)
            {
                _selected = id;
                _team.Clear();
                _quoteId = null;
                _recallId = null;
                _resetPanel = true;
            }
            _focusSelection = focus;
            Redraw();
        }

        void ApplyFog(WorldNodeVM n, Transform parent)
        {
            var cloud = parent.Find("Mist");
            if (n.Kind == "fog" && cloud == null)
            {
                cloud = Ui.Node("Mist", parent);
                Ui.Stretch((RectTransform)cloud);
                cloud.SetAsFirstSibling();
                void Puff(float x, float y, float size, Color color)
                {
                    var puff = Ui.Image(cloud, "Cloud", color);
                    puff.sprite = SpriteFactory.Circle();
                    Ui.Place(puff.rectTransform, Ui.Center, new Vector2(x, y), Vector2.one * size);
                }
                Color sky = Dravio.UI.World.WorldKit.Pal("shallow", "#8FD3F0");
                Color snow = Color.Lerp(sky, Color.white, .65f);
                Puff(-12, -6, 26, sky);
                Puff(10, -5, 32, sky);
                Puff(-14, -2, 24, snow);
                Puff(14, -1, 20, snow);
                Puff(0, 5, 30, snow);
            }
            if (cloud != null) cloud.gameObject.SetActive(n.Kind == "fog");
        }

        Marker CreateMarker(Expedition flight)
        {
            var disc = Ui.Image(_content, "Flight", Tokens.BgPanelOpaque);
            disc.sprite = SpriteFactory.Circle();
            var rt = disc.rectTransform;
            rt.anchorMin = rt.anchorMax = Ui.MiddleLeft;
            rt.pivot = Ui.Center;
            rt.sizeDelta = Vector2.one * 36;
            Ui.Ring(rt, "Border", Tokens.BrandPrimary, 18, 2);
            UxId.Tag(disc.gameObject, "world.flight." + flight.Id);
            var crest = Ui.Node("Wings", rt);
            Ui.Stretch(crest);
            var dragon = crest.gameObject.AddComponent<WorldFlightMarker>();
            dragon.color = Tokens.Pal("selected", "#FFD166");
            dragon.raycastTarget = false;
            return new Marker { Root = rt, Dragon = dragon, Path = new WorldFlightPath(Catalog, flight.Path) };
        }

        void RefreshMarkers()
        {
            var flights = Ctx.State.World.Missions;
            _expired.Clear();
            foreach (var entry in _markers)
                if (!flights.Exists(f => f.Id == entry.Key)) _expired.Add(entry.Key);
            foreach (string id in _expired)
            {
                Destroy(_markers[id].Root.gameObject);
                _markers.Remove(id);
            }
            foreach (var flight in flights)
                if (!_markers.ContainsKey(flight.Id)) _markers.Add(flight.Id, CreateMarker(flight));

            var quote = CurrentQuote();
            var plan = quote == null ? null : new WorldFlightPath(Catalog, quote.Path);
            foreach (var route in Catalog.Routes)
            {
                bool selected = plan != null && plan.Uses(route);
                bool active = false;
                foreach (var flight in flights)
                {
                    if (!_markers[flight.Id].Path.Uses(route)) continue;
                    active = true;
                    if (flight.PoiId == _selected) selected = true;
                }
                var line = _routes[route.Id];
                line.color = selected ? Tokens.Pal("selected", "#FFD166") : active ?
                    Color.white : new Color(.72f, .93f, 1f, .37f);
                line.rectTransform.sizeDelta = new Vector2(line.rectTransform.sizeDelta.x, selected ? 5 : active ? 3 : 2);
            }
        }

        Vector2 ChartPosition(WorldFlightPath path, float progress)
        {
            var p = path.Sample(progress);
            return new Vector2((p.x - _vm.OriginX + .5f) * Tile,
                -(p.y - _vm.OriginY + .5f) * Tile + _vm.Rows * Tile * .5f);
        }

        void LateUpdate()
        {
            if (!_live) return;
            if (!WorldMapPresenter.Available(Ctx.State))
            {
                Ctx.Root.CloseAllScreens();
                return;
            }
            if (_focusSelection && _scroll.viewport.rect.width > 0 && _nodes.TryGetValue(_selected, out var node))
            {
                _focusSelection = false;
                _scroll.StopMovement();
                var point = ((RectTransform)node.Island.transform.parent).anchoredPosition;
                Vector2 viewport = _scroll.viewport.rect.size;
                Vector2 excess = Vector2.Max(Vector2.zero, _content.rect.size * _content.localScale.x - viewport);
                var target = new Vector2(viewport.x * .5f, 0) - point * _content.localScale.x;
                _content.anchoredPosition = new Vector2(Mathf.Clamp(target.x, -excess.x, 0),
                    Mathf.Clamp(target.y, -excess.y * .5f, excess.y * .5f));
            }
            bool Inside(Vector2 p) => RectTransformUtility.RectangleContainsScreenPoint(_scroll.viewport, p);
            if (Ctx.Root.CurrentDialog == null && !Ctx.Root.SystemShown.HasValue && !RealmPanel.IsOpen)
            {
                if (Input.touchCount == 2)
                {
                    var a = Input.GetTouch(0);
                    var b = Input.GetTouch(1);
                    if (Inside(a.position) && Inside(b.position))
                    {
                        var delta = a.position - b.position;
                        float last = (delta - a.deltaPosition + b.deltaPosition).magnitude;
                        if (last > 8) ScaleMap(_content.localScale.x * delta.magnitude / last, (a.position + b.position) * .5f);
                    }
                }
                else if (Input.mouseScrollDelta.y != 0 && Inside(Input.mousePosition))
                    ScaleMap(_content.localScale.x * Mathf.Pow(1.12f, Input.mouseScrollDelta.y), Input.mousePosition);
            }

            long now = Ctx.Now;
            if (now != _sampleAt) { _sampleTime = Time.unscaledTime; _sampleAt = now; }
            float fraction = DisplaySettings.ReducedMotion ? 0 : Mathf.Clamp01(Time.unscaledTime - _sampleTime);
            foreach (var f in Ctx.State.World.Missions)
            {
                if (!_markers.TryGetValue(f.Id, out var marker)) continue;
                float progress = Mathf.Lerp(f.Progress(now), f.Progress(now + 1), fraction);
                var point = ChartPosition(marker.Path, progress);
                var tangent = ChartPosition(marker.Path, progress + .001f) - ChartPosition(marker.Path, progress - .001f);
                if (now >= f.ReturnAt) tangent = -tangent;
                marker.Root.anchoredPosition = point + Vector2.up * 20;
                marker.Root.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
                marker.Dragon.SetWing(DisplaySettings.ReducedMotion ? 0 : Mathf.Sin(8 * Time.unscaledTime));
            }
        }
    }
}
