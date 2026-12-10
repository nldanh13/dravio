using System;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Ô tìm dùng chung (UX08 `*.search`): nền nổi bo góc, chữ gợi ý, nút × đóng và xóa chữ. Gõ tới đâu báo
    /// <see cref="Changed"/> tới đó; màn tự lọc qua presenter (so khớp bỏ dấu ở <c>Core/Text/SearchText</c>).
    /// </summary>
    public sealed class SearchField
    {
        public RectTransform Root;
        public InputField Input;
        public event Action<string> Changed;
        public event Action<bool> Toggled;

        public string Text => Input.text ?? "";
        public bool Open => Root.gameObject.activeSelf;

        public static SearchField Build(RectTransform parent, string hint, string uxPrefix, float height = 44)
        {
            var f = new SearchField();
            f.Root = Ui.Node("Search", parent);
            var bg = Ui.Image(f.Root, "Input", Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            Ui.Stretch(bg.rectTransform, 0, height + Tokens.Space1, 0, 0);
            UxId.Tag(bg.gameObject, uxPrefix + ".field");
            var text = Ui.Text(bg.rectTransform, "Text", "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft);
            Ui.Stretch(text.rectTransform, 12, 12, 4, 4);
            text.supportRichText = false;
            var ph = Ui.Text(bg.rectTransform, "Placeholder", hint, Tokens.TypeLabel, Tokens.TextDisabled, TextAnchor.MiddleLeft);
            Ui.Stretch(ph.rectTransform, 12, 12, 4, 4);
            f.Input = bg.gameObject.AddComponent<InputField>();
            f.Input.textComponent = text;
            f.Input.placeholder = ph;
            f.Input.lineType = InputField.LineType.SingleLine;
            f.Input.characterLimit = 32;
            f.Input.onValueChanged.AddListener(v => f.Changed?.Invoke(v ?? ""));

            var close = Ui.Button(f.Root, ButtonKind.Flat, "×", uxPrefix + ".close");
            var crt = (RectTransform)close.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(1, 0.5f);
            crt.pivot = new Vector2(1, 0.5f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(height, height);
            close.Clicked += () => f.Show(false);
            f.Root.gameObject.SetActive(false);
            return f;
        }

        /// <summary>Mở/đóng; đóng thì xóa chữ để danh sách về như cũ.</summary>
        public void Show(bool show)
        {
            Root.gameObject.SetActive(show);
            if (show) Input.ActivateInputField();
            else if (Input.text.Length > 0) Input.text = "";
            Toggled?.Invoke(show);
        }

        public void Clear() => Input.text = "";
    }
}
