#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio.UI.Navigation
{
    public sealed partial class RealmPanel : IPointerClickHandler
    {
        const int Wide = 32, High = 24, Cell = 4;
        RectTransform _sea;
        RectTransform[] _markers;
        int _x = 1, _y = 4;

        public void OnPointerClick(PointerEventData e)
        {
            if (_page != Page.Sea || _frame == null || _sea == null || e.button != PointerEventData.InputButton.Left ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(_sea, e.position, e.pressEventCamera, out var p) ||
                !_sea.rect.Contains(p)) return;
            var uv = Rect.PointToNormalized(_sea.rect, p);
            int x = Mathf.Clamp((int)(uv.x * Wide), 0, Wide - 1);
            int y = Mathf.Clamp((int)((1 - uv.y) * High), 0, High - 1);
            // Small points use the nearest visible island inside its illustrated footprint.
            float closest = 1.1f;
            foreach (var site in _frame.sites)
            {
                float dx = uv.x * Wide - site.x - .5f, dy = (1 - uv.y) * High - site.y - .5f;
                float distance = dx * dx + dy * dy;
                if (distance >= closest) continue;
                closest = distance;
                x = site.x;
                y = site.y;
            }
            if (x != _x || y != _y) Send(new WatchRequest { op = "watch", x = x, y = y });
        }

        void SeaView()
        {
            var row = Ui.Node("Radar", _list);
            Ui.Row(row, Tokens.Space3, TextAnchor.UpperLeft);
            var water = Ui.Image(row, "Sea", WorldKit.Pal("sea", "#2F7FB8"), Tokens.RadiusM, raycast: true);
            _sea = water.rectTransform;
            Ui.Size(water, width: 304, height: 228);
            UxId.Tag(water.gameObject, "realm.sea");

            var area = Ui.Image(_sea, "Watching", new Color(1, 1, 1, .22f), Tokens.RadiusM);
            Ui.Stretch(area.rectTransform);
            int left = _x / Cell * Cell, top = _y / Cell * Cell;
            area.rectTransform.anchorMin = new Vector2(Math.Max(0, left - Cell) / (float)Wide,
                1f - Math.Min(High, top + Cell * 2) / (float)High);
            area.rectTransform.anchorMax = new Vector2(Math.Min(Wide, left + Cell * 2) / (float)Wide,
                1f - Math.Max(0, top - Cell) / (float)High);
            for (int i = Cell; i < Wide; i += Cell) Grid(i / (float)Wide, true);
            for (int i = Cell; i < High; i += Cell) Grid(i / (float)High, false);

            var home = Ui.Image(_sea, "Home", Color.white);
            home.sprite = SpriteFactory.MapIsland("home_anchor");
            Position(home.rectTransform, 1, 4, 26);
            Site selected = null;
            foreach (var site in _frame.sites)
            {
                if (site.type == "home_anchor") continue;
                if (site.x == _x && site.y == _y) selected = site;
                var icon = Ui.Image(_sea, "Site", Color.white);
                icon.sprite = SpriteFactory.MapIsland(string.IsNullOrEmpty(site.resource) ? site.type : "res." + site.resource);
                Position(icon.rectTransform, site.x, site.y, 18);
            }
            var cursor = Ui.Image(_sea, "Focus", Tokens.Warning);
            cursor.sprite = SpriteFactory.CircleRing(3);
            Position(cursor.rectTransform, _x, _y, 22);

            var key = Ui.Node("Details", row);
            Ui.Size(key, width: 0, flexW: 1);
            Ui.Column(key, 6);
            Line(key, T("Quần đảo Mầm Xanh", "Green Sprout Isles"), true);
            Line(key, T("Đang quan sát ", "Watching ") + "(" + _x + ", " + _y + ")");
            if (selected != null)
            {
                string stock = string.IsNullOrEmpty(selected.resource) ? "" :
                    T("   •   Còn ", "   •   Stock ") + Fmt.Number(selected.stock, NumberStyle.Full, Loc.Current);
                var label = Line(key, selected.name + stock, true);
                UxId.Tag(label.gameObject, "realm.site");
            }
            Line(key, T("Chạm để chọn đảo và xem các đoàn rồng bay trong vùng sáng.",
                        "Tap to select an island and track flights in the highlighted area."));
            int count = _frame.actors.Length;
            Line(key, count + T(" đoàn trong vùng", " nearby flights"), true);
            _markers = new RectTransform[count];
            for (int i = 0; i < count; i++)
            {
                var pin = Ui.Image(_sea, "Flight", _frame.actors[i].npc ? Tokens.Info : Tokens.Warning);
                pin.sprite = SpriteFactory.HudIcon("dragons");
                Position(pin.rectTransform, 0, 0, 19);
                _markers[i] = pin.rectTransform;
                Line(key, _frame.actors[i].npc ? Loc.Get("ui.realm.npc_patrol") : _frame.actors[i].name);
            }
            Fly();
        }

        static void Position(RectTransform rt, float x, float y, float size)
        {
            rt.pivot = Ui.Center;
            rt.anchorMin = rt.anchorMax = Anchor(x, y);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(size, size);
        }

        static Vector2 Anchor(float x, float y) =>
            new Vector2(Mathf.Clamp01((x + .5f) / Wide), 1 - Mathf.Clamp01((y + .5f) / High));

        void Grid(float offset, bool vertical)
        {
            var line = Ui.Image(_sea, "Grid", new Color(1, 1, 1, .23f)).rectTransform;
            line.anchorMin = vertical ? new Vector2(offset, 0) : new Vector2(0, offset);
            line.anchorMax = vertical ? new Vector2(offset, 1) : new Vector2(1, offset);
            line.anchoredPosition = Vector2.zero;
            line.sizeDelta = vertical ? Vector2.right : Vector2.up;
        }

        void Fly()
        {
            if (_markers == null) return;
            double now = Now;
            for (int i = 0; i < _markers.Length; i++)
            {
                var f = _frame.actors[i];
                var pin = _markers[i];
                if (now > f.endAt) { if (pin.gameObject.activeSelf) pin.gameObject.SetActive(false); continue; }
                float t = Mathf.Clamp01((float)((now - f.startAt) / Math.Max(1, f.endAt - f.startAt)));
                var point = Anchor(Mathf.Lerp(f.x, f.toX, t), Mathf.Lerp(f.y, f.toY, t));
                pin.anchorMin = pin.anchorMax = point;
            }
        }
    }
}
#endif
