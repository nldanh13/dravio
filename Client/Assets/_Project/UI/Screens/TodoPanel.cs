using System.Text;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Panel "Việc cần làm", mẫu K2 (H01 §2, H03 §3, UX08 B3): thẻ đáy màn BottomCard, thanh đầu
    /// (tiêu đề + ×), mỗi dòng 64 dp có nút bên phải. Dòng bằng 0 không hiện; không còn dòng thì hiện C-25.
    /// </summary>
    public sealed class TodoPanel : ViewBase
    {
        RectTransform _list;
        string _signature;

        protected override void Build()
        {
            // Nền tối phía sau: danh sách việc là bảng chọn, không phải chi tiết của vật trên đảo, nên làm mờ cảnh
            // để tách lớp; chạm nền = đóng. Tràn ra ngoài vùng an toàn để phủ cả tai thỏ/thanh cử chỉ.
            var scrim = Ui.Image((RectTransform)transform, "Scrim", Tokens.BgScrim, 0, raycast: true);
            Ui.Stretch(scrim.rectTransform);
            scrim.rectTransform.offsetMin = new Vector2(-160, -160);
            scrim.rectTransform.offsetMax = new Vector2(160, 160);
            var scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() => Ctx.Root.ClosePanel());
            var card = BottomCard.Create((RectTransform)transform, "todo", Tokens.Space2);
            card.Centered = true;
            card.Title(Loc.Get("ui.todo.title"), "todo.title");
            card.Close("todo.close").Clicked += Ctx.Root.ClosePanel;
            _list = card.Body;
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
            foreach (var r in vm.Rows) AddRow(_list, r, Ctx);
        }

        const float RowH = 64, ActionW = 136;

        /// <summary>Một dòng việc cần làm; dùng chung cho bảng này và tab "Việc cần làm" của màn Nhiệm vụ.</summary>
        public static void AddRow(RectTransform list, TodoRowVM r, GameContext ctx)
        {
            var row = Ui.Image(list, "Row_" + r.UxId, Tokens.BgRaised, Tokens.RadiusM);
            UxId.Tag(row.gameObject, r.UxId);
            Ui.Size(row, null, RowH);
            var h = Ui.Row(row.rectTransform, Tokens.Space3);
            h.padding = new RectOffset(16, 8, 0, 0);
            var text = Ui.Text(row.rectTransform, "Text", r.Text, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Size(text, null, 48, 1);
            // Chỉ "Thu hoạch tất cả" mang màu vàng (một nút chính); các việc khác là nút phụ. Cột nút rộng cố định
            // 136 dp để các nút thẳng một cột.
            bool primary = r.UxId == "todo.row.harvest" && r.Action.Endpoint != null;
            var b = Ui.Button(row.rectTransform, primary ? ButtonKind.Primary : ButtonKind.Secondary, r.Action.LabelText, r.Action.UxId + ".action");
            ActionBinder.Apply(b, r.Action);
            UxId.Tag(b.gameObject, r.Action.UxId + ".action");
            Ui.Size(b, ActionW, null);
            BottomCard.Slim(b, primary ? 8 : 3);
            var action = r.Action;
            b.Clicked += () => ActionBinder.Run(ctx, action, source: b);
        }
    }
}
