using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// S62 <c>reward_popup</c>: hộp L4 520 dp, lưới ô 96 dp (≤ 8 ô không cuộn), nhãn "Mới", giữ ô → tên vật phẩm,
    /// nút chính Nhận. Tài sản đã đổi theo biên nhận trước khi hộp mở; hộp chỉ báo lại.
    /// </summary>
    public static class RewardPopup
    {
        const float Cell = 96;

        /// <summary>Báo thưởng đã nhận: có trứng Sử thi trở lên thì mở hộp, còn lại bay vào túi từ nút <paramref name="source"/>.</summary>
        public static void Show(GameContext ctx, System.Collections.Generic.IReadOnlyList<Dravio.Domain.State.QuestReward> rewards, Vector3? source)
        {
            if (rewards == null || rewards.Count == 0) return;
            var vm = RewardPresenter.Popup(ctx.State, rewards, Loc.Current, ctx.Rules.Quests);
            if (vm.NeedsPopup) ctx.Root.ShowDialog(Spec(vm));
            else RewardFly.Play(ctx.Root.LayerRoot(UiRoot.Layer.Dialog), vm, source);
        }

        /// <summary>Tâm nút theo tọa độ thế giới; lấy trước khi gửi vì dòng có thể dựng lại khi có biên nhận.</summary>
        public static Vector3 CenterOf(Component c)
        {
            var rt = (RectTransform)c.transform;
            return rt.TransformPoint(rt.rect.center);
        }

        public static DialogSpec Spec(RewardPopupVM vm) => new DialogSpec
        {
            Id = "reward_popup",
            Priority = Dravio.Core.Navigation.DialogPriority.Reward,
            Title = vm.TitleText,
            Width = 520,
            PrimaryLabel = vm.Claim.LabelText,
            BuildBody = (body, ctx) =>
            {
                RectTransform host = body;
                if (vm.Scroll)
                {
                    var area = Ui.Node("Scroll", body);
                    Ui.Size(area, null, Cell * 2 + Tokens.Space2);
                    host = Ui.ScrollV(area, 0, out _);
                }
                var grid = Ui.Node("Grid", host);
                UxId.Tag(grid.gameObject, "reward.grid");
                var g = grid.gameObject.AddComponent<GridLayoutGroup>();
                g.cellSize = new Vector2(Cell, Cell);
                g.spacing = new Vector2(Tokens.Space2, Tokens.Space2);
                g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                g.constraintCount = RewardPresenter.Columns;
                g.childAlignment = TextAnchor.UpperCenter;
                int rows = (vm.Cells.Count + RewardPresenter.Columns - 1) / RewardPresenter.Columns;
                Ui.Size(grid, null, rows * Cell + (rows - 1) * Tokens.Space2);
                foreach (var c in vm.Cells) AddCell(grid, c, ctx);
            },
        };

        static void AddCell(RectTransform grid, RewardCellVM c, GameContext ctx)
        {
            var cell = Ui.Panel(grid, c.UxId, Tokens.RadiusM);
            cell.color = Tokens.BgRaised;
            UxId.Tag(cell.gameObject, c.UxId);
            var w = c.Reward;
            if (w.IsResource)
            {
                var icon = ResourceIcon.Create(cell.rectTransform, w.Id, 40);
                Ui.Place(icon, Ui.Center, new Vector2(0, 10), new Vector2(40, 40));
            }
            else
            {
                var chip = Ui.Image(cell.rectTransform, "Chip", Tokens.Placeholder, Tokens.RadiusS);
                Ui.Place(chip.rectTransform, Ui.Center, new Vector2(0, 10), new Vector2(48, 40));
                var t = Ui.Text(chip.rectTransform, "Initial", w.Initial ?? "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(t.rectTransform);
            }
            var amount = Ui.Text(cell.rectTransform, "Amount", "+" + w.AmountText, Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.LowerCenter, false, FontStyle.Bold);
            Ui.Stretch(amount.rectTransform, 4, 4, 6, 0);
            if (c.IsNew)
            {
                var tag = Ui.Image(cell.rectTransform, "New", Tokens.DangerBg, Tokens.RadiusPill);
                Ui.Place(tag.rectTransform, Ui.TopRight, new Vector2(-4, -4), new Vector2(36, 18));
                var nt = Ui.Text(tag.rectTransform, "Text", Loc.Get("ui.reward.new"), Tokens.TypeCaption, Tokens.On(Tokens.DangerBg, Tokens.TextPrimary), TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(nt.rectTransform);
                UxId.Tag(tag.gameObject, "reward.new");
            }
            var hold = cell.gameObject.AddComponent<HoldHint>();
            hold.Text = w.NameText;
            hold.Ctx = ctx;
        }
    }

    /// <summary>Giữ ô 0,4 giây → toast tên (thay tooltip khi chưa có thành phần riêng).</summary>
    public sealed class HoldHint : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public string Text;
        [System.NonSerialized] public GameContext Ctx;
        float _down = -1;

        public void OnPointerDown(PointerEventData e) => _down = Time.unscaledTime;
        public void OnPointerUp(PointerEventData e) => _down = -1;
        public void OnPointerExit(PointerEventData e) => _down = -1;

        void Update()
        {
            if (_down < 0 || Time.unscaledTime - _down < 0.4f) return;
            _down = -1;
            Ctx.Root.Toast(Text, ToastKind.Info);
        }
    }
}
