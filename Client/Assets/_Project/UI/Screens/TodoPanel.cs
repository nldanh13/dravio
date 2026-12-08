using System.Text;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Panel "Việc cần làm", mẫu K2 (H01 §2, H03 §3, UX08 B3): trượt từ đáy, cao 45% màn, thanh đầu 56
    /// (tiêu đề + ×), mỗi dòng 72 dp có nút bên phải. Dòng bằng 0 không hiện; không còn dòng thì hiện C-25.
    /// </summary>
    public sealed class TodoPanel : ViewBase
    {
        RectTransform _list;
        RectTransform _sheet;
        string _signature;
        float _slide;

        protected override void Build()
        {
            var root = (RectTransform)transform;
            var bg = Ui.Panel(root, "Sheet", Tokens.RadiusL);
            _sheet = bg.rectTransform;
            _sheet.anchorMin = new Vector2(0, 0);
            _sheet.anchorMax = new Vector2(1, 0.45f);
            _sheet.pivot = new Vector2(0.5f, 0);
            _sheet.offsetMin = new Vector2(Tokens.HudMargin, 0);
            _sheet.offsetMax = new Vector2(-Tokens.HudMargin, 0);
            UxId.Tag(bg.gameObject, "todo");

            var head = Ui.Node("Head", _sheet);
            head.anchorMin = new Vector2(0, 1);
            head.anchorMax = new Vector2(1, 1);
            head.pivot = new Vector2(0.5f, 1);
            head.sizeDelta = new Vector2(0, Tokens.TopBarHeight);
            var row = Ui.Row(head, Tokens.Space2);
            row.padding = new RectOffset(16, 8, 4, 4);
            var title = Ui.Text(head, "Title", Loc.Get("ui.todo.title"), Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UxId.Tag(title.gameObject, "todo.title");
            Ui.Size(title, null, 48, 1);
            var close = Ui.Button(head, ButtonKind.Icon, "×", "todo.close");
            Ui.Size(close, 48, 48);
            close.Clicked += Ctx.Root.ClosePanel;

            var area = Ui.Node("List", _sheet);
            Ui.Stretch(area, 16, 16, Tokens.TopBarHeight, 8);
            _list = Ui.ScrollV(area, Tokens.Space1, out _);
        }

        void Update()
        {
            // motion.panel: trượt lên 200 ms ease-out-cubic; giảm chuyển động thì hiện ngay.
            if (_slide >= 1f) return;
            _slide = DisplaySettings.ReducedMotion ? 1f : Mathf.Min(1f, _slide + Time.unscaledDeltaTime / Tokens.MotionPanel);
            float k = 1f - Mathf.Pow(1f - _slide, 3f);
            _sheet.anchoredPosition = new Vector2(0, -(1f - k) * _sheet.rect.height);
        }

        public override void Tick() { }

        public override void Refresh()
        {
            var vm = IslandPresenter.Todo(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules);
            var sig = new StringBuilder();
            foreach (var r in vm.Rows) sig.Append(r.UxId).Append(r.Text).Append(r.Action.Enabled).Append(r.Action.Pending).Append('|');
            sig.Append(vm.EmptyText);
            if (sig.ToString() == _signature) return;
            _signature = sig.ToString();

            for (int i = _list.childCount - 1; i >= 0; i--)
            {
                var child = _list.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            if (vm.Rows.Count == 0)
            {
                var empty = Ui.Text(_list, "Empty", vm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                UxId.Tag(empty.gameObject, "todo.empty");
                Ui.Size(empty, null, 96);
                return;
            }
            foreach (var r in vm.Rows) AddRow(r);
        }

        void AddRow(TodoRowVM r)
        {
            var row = Ui.Image(_list, "Row_" + r.UxId, Tokens.BgRaised, Tokens.RadiusM);
            UxId.Tag(row.gameObject, r.UxId);
            Ui.Size(row, null, 72);
            var h = Ui.Row(row.rectTransform, Tokens.Space3);
            h.padding = new RectOffset(16, 4, 4, 4);
            var text = Ui.Text(row.rectTransform, "Text", r.Text, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Size(text, null, 64, 1);
            bool primary = r.Action.Endpoint != null; // Thu hoạch tất cả / Cho ăn tất cả là C-01 64.
            var b = Ui.Button(row.rectTransform, primary ? ButtonKind.Primary : ButtonKind.Secondary, r.Action.LabelText, r.Action.UxId + ".action");
            ActionBinder.Apply(b, r.Action);
            UxId.Tag(b.gameObject, r.Action.UxId + ".action");
            Ui.FitWidth(b, primary ? 160 : 96);
            var action = r.Action;
            b.Clicked += () => ActionBinder.Run(Ctx, action);
        }
    }
}
