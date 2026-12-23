using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Rows of controls that keep their preferred width when it fits and move
    /// to the next line otherwise. Width is assigned before measuring height,
    /// so wrapped labels contribute their actual height to the scroll content.
    /// </summary>
    public sealed class WrappingLayoutGroup : LayoutGroup
    {
        public Vector2 spacing = new Vector2(8, 8);

        /// <summary>Dồn từng hàng về mép phải: hàng nút của hộp thoại, nút chính luôn ở góc phải.</summary>
        public bool alignEnd;

        struct Line
        {
            public int Start, End;
            public float Width, Height;
        }

        readonly List<Line> _lines = new List<Line>();

        float AvailableWidth => Mathf.Max(1, rectTransform.rect.width - padding.horizontal);

        float ChildWidth(RectTransform child)
        {
            float preferred = Mathf.Max(LayoutUtility.GetMinWidth(child), LayoutUtility.GetPreferredWidth(child));
            return Mathf.Clamp(preferred, 1, AvailableWidth);
        }

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            float minimum = 0, preferred = 0;
            foreach (var child in rectChildren)
            {
                minimum = Mathf.Max(minimum, LayoutUtility.GetMinWidth(child));
                preferred += Mathf.Max(LayoutUtility.GetMinWidth(child), LayoutUtility.GetPreferredWidth(child));
            }
            preferred += Mathf.Max(0, rectChildren.Count - 1) * spacing.x;
            // A long control label may wrap inside this row; it must not make
            // an enclosing vertical list wider than its viewport.
            SetLayoutInputForAxis(padding.horizontal + Mathf.Min(48, minimum), LayoutUtility.DefaultMaxSize,
                padding.horizontal + preferred, -1, 0);
        }

        public override void SetLayoutHorizontal()
        {
            float x = 0;
            if (alignEnd)
            {
                MeasureLines();
                foreach (var line in _lines)
                {
                    x = Mathf.Max(0, AvailableWidth - line.Width);
                    for (int i = line.Start; i < line.End; i++)
                    {
                        float w = ChildWidth(rectChildren[i]);
                        SetChildAlongAxis(rectChildren[i], 0, padding.left + x, w);
                        x += w + spacing.x;
                    }
                }
                return;
            }
            foreach (var child in rectChildren)
            {
                float width = ChildWidth(child);
                if (x > 0 && x + width > AvailableWidth + 0.01f) x = 0;
                SetChildAlongAxis(child, 0, padding.left + x, width);
                x += width + spacing.x;
            }
        }

        float MeasureLines()
        {
            _lines.Clear();
            var line = new Line();
            for (int i = 0; i < rectChildren.Count; i++)
            {
                var child = rectChildren[i];
                float width = ChildWidth(child);
                if (line.End > line.Start && line.Width + spacing.x + width > AvailableWidth + 0.01f)
                {
                    _lines.Add(line);
                    line = new Line { Start = i, End = i };
                }
                if (line.End > line.Start) line.Width += spacing.x;
                line.Width += width;
                line.Height = Mathf.Max(line.Height,
                    Mathf.Max(LayoutUtility.GetMinHeight(child), LayoutUtility.GetPreferredHeight(child)));
                line.End = i + 1;
            }
            if (line.End > line.Start) _lines.Add(line);
            float height = padding.vertical + Mathf.Max(0, _lines.Count - 1) * spacing.y;
            foreach (var current in _lines) height += current.Height;
            return height;
        }

        public override void CalculateLayoutInputVertical()
        {
            float height = MeasureLines();
            SetLayoutInputForAxis(height, LayoutUtility.DefaultMaxSize, height, -1, 1);
        }

        public override void SetLayoutVertical()
        {
            MeasureLines();
            float y = padding.top;
            foreach (var line in _lines)
            {
                for (int i = line.Start; i < line.End; i++)
                {
                    var child = rectChildren[i];
                    float height = Mathf.Max(LayoutUtility.GetMinHeight(child), LayoutUtility.GetPreferredHeight(child));
                    SetChildAlongAxis(child, 1, y, height);
                }
                y += line.Height + spacing.y;
            }
        }
    }
}
