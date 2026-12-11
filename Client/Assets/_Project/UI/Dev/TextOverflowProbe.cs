using System.Collections.Generic;
using Dravio.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Dev
{
    /// <summary>
    /// Kiểm tràn chữ trên nút (UX07 §1, D21-Detail §3): nhãn một dòng không được rộng hơn ô chứa, nhãn
    /// xuống dòng không được cao hơn ô; vùng chạm nút ≥ 48 dp. Chạy cho từng ngôn ngữ (vi, en) và từng mức phóng chữ.
    /// </summary>
    public static class TextOverflowProbe
    {
        public sealed class Issue
        {
            public string UxId;
            public string Text;
            public string Problem;
            public override string ToString() => $"[{UxId}] \"{Text}\": {Problem}";
        }

        public static List<Issue> Run(Transform root)
        {
            Canvas.ForceUpdateCanvases();
            var issues = new List<Issue>();
            var checkedText = new HashSet<Text>();
            foreach (var b in root.GetComponentsInChildren<UiButton>(false))
            {
                string id = b.GetComponent<UxId>() != null ? b.GetComponent<UxId>().Value : b.name;
                var rt = (RectTransform)b.transform;
                float hit = b.Kind == ButtonKind.Round ? rt.rect.width : rt.rect.height;
                if (hit + 0.5f < 48f)
                    issues.Add(new Issue { UxId = id, Text = b.Label != null ? b.Label.text : "", Problem = $"vùng chạm {hit:0} dp < 48 dp" });
                Check(b.Label, id, issues);
                Check(b.Caption, id + ".caption", issues);
                if (b.Label != null) checkedText.Add(b.Label);
                if (b.Caption != null) checkedText.Add(b.Caption);
            }
            foreach (var t in root.GetComponentsInChildren<Text>(false))
            {
                if (checkedText.Contains(t)) continue;
                var ux = t.GetComponentInParent<UxId>();
                Check(t, ux != null ? ux.Value + "/" + t.name : t.name, issues);
            }
            return issues;
        }

        static void Check(Text t, string id, List<Issue> issues)
        {
            if (t == null || !t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) return;
            var r = t.rectTransform.rect;
            if (t.horizontalOverflow == HorizontalWrapMode.Overflow)
            {
                float w = t.preferredWidth;
                if (w > r.width + 1f)
                    issues.Add(new Issue { UxId = id, Text = t.text, Problem = $"rộng {w:0} dp > ô {r.width:0} dp" });
            }
            {
                float h = t.preferredHeight;
                if (h > r.height + 1f)
                    issues.Add(new Issue { UxId = id, Text = t.text, Problem = $"cao {h:0} dp > ô {r.height:0} dp" });
            }
        }
    }
}
