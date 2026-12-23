#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Dravio.UI.Dev;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio.Tests.Playtester
{
    /// <summary>Đo bố cục màn đang hiện: tràn khung, chữ bị cắt, nút chính bị che hoặc chồng lên phần tử khác.</summary>
    static class PlaytestAudit
    {
        const float Tolerance = 1f, OverlapDp = 3f;
        static readonly Vector3[] Corners = new Vector3[4];
        static readonly List<RaycastResult> Hits = new List<RaycastResult>();

        /// <summary>Lớp nhận chạm trên cùng: hệ thống, hộp thoại, màn, panel, HUD. Toast và lớp hướng dẫn không tính là hộp thoại.</summary>
        public static UiRoot.Layer Top(UiRoot root)
        {
            if (root.SystemShown != null || root.Booting) return UiRoot.Layer.System;
            if (root.CurrentDialog != null) return UiRoot.Layer.Dialog;
            if (root.StackDepth > 0) return UiRoot.Layer.Screen;
            return root.OpenPanelId != null ? UiRoot.Layer.Panel : UiRoot.Layer.Hud;
        }

        public static List<string> Run(UiRoot root)
        {
            Canvas.ForceUpdateCanvases();
            var issues = new List<string>();
            var space = (RectTransform)root.ContentRoot;
            // Nhãn cảnh (L0) bám vật thể 3D nên được phép ra ngoài khung.
            for (var layer = UiRoot.Layer.Hud; layer <= UiRoot.Layer.System; layer++)
            {
                var host = root.LayerRoot(layer);
                if (!host.gameObject.activeInHierarchy) continue;
                Bounds(host, space, issues);
                foreach (var issue in TextOverflowProbe.Run(host))
                {
                    // Ký hiệu một hai chữ (✓, ‹) canh giữa ô, không phải câu bị cắt.
                    if ((issue.Text ?? "").Length < 3 && !issue.Problem.StartsWith("vùng chạm", System.StringComparison.Ordinal)) continue;
                    issues.Add("Chữ/ô: " + issue);
                }
            }
            Primaries(root.LayerRoot(Top(root)), space, issues);
            return issues.Distinct().ToList();
        }

        static void Bounds(RectTransform host, RectTransform space, List<string> issues)
        {
            var frame = space.rect;
            foreach (var g in host.GetComponentsInChildren<Graphic>(false))
            {
                if (!Visible(g)) continue;
                Rect rect;
                if (g is Text text) { if (!Glyphs(text, space, out rect)) continue; }
                else if (g.GetComponent<UiButton>() != null) rect = Dp((RectTransform)g.transform, space);
                else continue;
                var scroll = g.GetComponentInParent<ScrollRect>();
                if (scroll == null && g.GetComponentInParent<RectMask2D>() != null) continue;
                bool freeX = scroll != null && scroll.horizontal, freeY = scroll != null && scroll.vertical;
                float x = freeX ? 0 : Mathf.Max(frame.xMin - rect.xMin, rect.xMax - frame.xMax);
                float y = freeY ? 0 : Mathf.Max(frame.yMin - rect.yMin, rect.yMax - frame.yMax);
                float over = Mathf.Max(x, y);
                if (over > Tolerance) issues.Add("Tràn khung " + PerfGate.N(over) + " dp: " + Name(g.transform));
            }
        }

        static void Primaries(RectTransform host, RectTransform space, List<string> issues)
        {
            var buttons = host.GetComponentsInChildren<UiButton>(false).Where(b => Visible(b.Background)).ToArray();
            var texts = host.GetComponentsInChildren<Text>(false).Where(Visible).ToArray();
            foreach (var primary in buttons.Where(b => b.Kind == ButtonKind.Primary))
            {
                var full = Dp((RectTransform)primary.transform, space);
                if (!Clip(primary.transform, space, full, out var rect) || rect.height < full.height * 0.9f || rect.width < full.width * 0.9f)
                    continue; // Đang nằm ngoài vùng cuộn: người chơi cuộn tới được.
                string name = Name(primary.transform);
                string cover = Cover(primary, space, rect);
                if (cover != null) issues.Add("Nút chính " + name + " " + cover);
                foreach (var other in buttons)
                {
                    if (Related(primary.transform, other.transform)) continue;
                    if (Clip(other.transform, space, Dp((RectTransform)other.transform, space), out var box) && Overlaps(rect, box))
                        issues.Add("Nút chính " + name + " chồng lên nút " + Name(other.transform));
                }
                foreach (var text in texts)
                {
                    if (Related(primary.transform, text.transform) || text.GetComponentInParent<UiButton>() != null || Transient(text.transform)) continue;
                    if (Glyphs(text, space, out var glyphs) && Clip(text.transform, space, glyphs, out var box) && Overlaps(rect, box))
                        issues.Add("Nút chính " + name + " chồng lên chữ \"" + Short(text.text) + "\"");
                }
            }
        }

        /// <summary>Chạm thử năm điểm trên nút bằng raycast của EventSystem như ngón tay thật.</summary>
        static string Cover(UiButton button, RectTransform space, Rect rect)
        {
            float dx = Mathf.Max(0, rect.width / 2 - 8), dy = Mathf.Max(0, rect.height / 2 - 8);
            for (int i = 0; i < 5; i++)
            {
                var p = rect.center + (i == 0 ? Vector2.zero : new Vector2(i % 2 == 0 ? dx : -dx, i < 3 ? dy : -dy));
                var hit = HitAt(space.TransformPoint(p));
                if (hit == null) return "không nhận chạm";
                if (hit != button.transform && !hit.IsChildOf(button.transform)) return "bị che bởi " + Name(hit);
            }
            return null;
        }

        static Transform HitAt(Vector3 world)
        {
            if (EventSystem.current == null) return null;
            Hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, world) }, Hits);
            return Hits.Count > 0 ? Hits[0].gameObject.transform : null;
        }

        /// <summary>Chạm thật vào giữa phần tử; trả lý do khi ngón tay không tới được nó.</summary>
        public static string Tap(Component target, bool force = false)
        {
            var rt = (RectTransform)target.transform;
            var hit = HitAt(rt.TransformPoint(rt.rect.center));
            bool reached = hit != null && (hit == rt || hit.IsChildOf(rt));
            if (!reached && !force) return hit == null ? "không nhận chạm" : "bị che bởi " + Name(hit);
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.pointerClickHandler);
            return null;
        }

        static bool Visible(Graphic g) => g != null && g.isActiveAndEnabled && g.color.a > 0.05f && g.canvasRenderer.GetInheritedAlpha() > 0.05f;

        static bool Related(Transform a, Transform b) => a == b || a.IsChildOf(b) || b.IsChildOf(a);

        static bool Transient(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                var id = t.GetComponent<UxId>();
                if (id != null && (id.Value == "toast" || id.Value == "tutorial")) return true;
            }
            return false;
        }

        static bool Overlaps(Rect a, Rect b) =>
            Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > OverlapDp && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > OverlapDp;

        /// <summary>Phần còn thấy sau mọi vùng cắt phía trên; false khi bị cắt hết.</summary>
        static bool Clip(Transform t, RectTransform space, Rect rect, out Rect visible)
        {
            visible = rect;
            foreach (var mask in t.GetComponentsInParent<RectMask2D>())
            {
                if (mask.transform == t) continue;
                var m = Dp((RectTransform)mask.transform, space);
                visible = Rect.MinMaxRect(Mathf.Max(visible.xMin, m.xMin), Mathf.Max(visible.yMin, m.yMin),
                    Mathf.Min(visible.xMax, m.xMax), Mathf.Min(visible.yMax, m.yMax));
                if (visible.width <= 0 || visible.height <= 0) return false;
            }
            return true;
        }

        static Rect Dp(RectTransform target, RectTransform space)
        {
            target.GetWorldCorners(Corners);
            Vector2 a = space.InverseTransformPoint(Corners[0]), b = space.InverseTransformPoint(Corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>Khung thật của nét chữ: ô chữ thường kéo rộng hơn chữ nên không dùng ô để xét chồng.</summary>
        static bool Glyphs(Text text, RectTransform space, out Rect rect)
        {
            rect = default;
            var verts = text.cachedTextGenerator.verts;
            float unit = 1f / text.pixelsPerUnit;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i + 3 < verts.Count; i += 4)
            {
                Vector2 a = verts[i].position, c = verts[i + 2].position;
                if (Mathf.Abs(a.x - c.x) < 0.01f || Mathf.Abs(a.y - c.y) < 0.01f) continue; // khoảng trắng
                min = Vector2.Min(min, Vector2.Min(a, c));
                max = Vector2.Max(max, Vector2.Max(a, c));
            }
            if (max.x < min.x) return false;
            Vector2 p = space.InverseTransformPoint(text.transform.TransformPoint(min * unit));
            Vector2 q = space.InverseTransformPoint(text.transform.TransformPoint(max * unit));
            rect = Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y));
            return true;
        }

        static string Name(Transform t)
        {
            var id = t.GetComponentInParent<UxId>();
            string own = id == null ? t.name : id.transform == t ? id.Value : id.Value + "/" + t.name;
            var text = t.GetComponent<Text>();
            return text == null ? "[" + own + "]" : "[" + own + "] \"" + Short(text.text) + "\"";
        }

        static string Short(string text)
        {
            text = (text ?? "").Replace('\n', ' ').Replace('|', '/');
            return text.Length <= 40 ? text : text.Substring(0, 40) + "…";
        }
    }
}
#endif
