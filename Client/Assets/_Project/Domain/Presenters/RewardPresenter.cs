using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    public sealed class RewardCellVM
    {
        public string UxId;
        public RewardVM Reward;
        /// <summary>"Mới" khi vật phẩm chưa từng xem (L:seen_items).</summary>
        public bool IsNew;
    }

    public sealed class RewardPopupVM
    {
        public string TitleText;
        public readonly List<RewardCellVM> Cells = new List<RewardCellVM>();
        /// <summary>S62: ≤ 8 ô không cuộn.</summary>
        public bool Scroll;
        /// <summary>Chỉ thưởng đáng dừng lại xem (trứng loài Sử thi trở lên) mới mở hộp; còn lại bay vào túi, không cần xác nhận.</summary>
        public bool NeedsPopup;
        public ActionVM Claim;
    }

    /// <summary>S62 <c>reward_popup</c> (C-18, H06 §5 <c>reward.grid</c>): lưới ô 96 dp từ phần thưởng trong biên nhận.</summary>
    public static class RewardPresenter
    {
        public const int NoScrollMax = 8;
        public const int Columns = 4;

        public static RewardPopupVM Popup(IslandState s, IReadOnlyList<QuestReward> rewards, Lang lang, QuestCatalog cat)
        {
            var vm = new RewardPopupVM { TitleText = Loc.Get("ui.reward.title", lang) };
            var merged = Merge(rewards);
            for (int i = 0; i < merged.Count; i++)
            {
                var r = merged[i];
                vm.NeedsPopup |= r.Type == QuestReward.Kind.Egg &&
                    SpeciesCatalog.RarityIndex(SpeciesCatalog.P1.Get(r.Id)?.BaseRarity) >= SpeciesCatalog.RarityIndex("Epic");
                vm.Cells.Add(new RewardCellVM
                {
                    UxId = $"reward.grid[{i + 1}]",
                    Reward = QuestPresenter.Reward(r, lang, cat),
                    IsNew = r.Type == QuestReward.Kind.Item && BagPresenter.IsNew(s, r.Id),
                });
            }
            vm.Scroll = vm.Cells.Count > NoScrollMax;
            vm.Claim = new ActionVM { UxId = "reward.claim", LabelText = Loc.Get("ui.btn.claim", lang) };
            return vm;
        }

        /// <summary>Gộp các dòng cùng loại (nhận nhiều nhiệm vụ một lượt), giữ thứ tự xuất hiện đầu tiên.</summary>
        static List<QuestReward> Merge(IReadOnlyList<QuestReward> rewards)
        {
            var list = new List<QuestReward>();
            foreach (var r in rewards)
            {
                var same = list.Find(x => x.Type == r.Type && x.Id == r.Id);
                if (same != null) same.Qty += r.Qty;
                else list.Add(new QuestReward { Type = r.Type, Id = r.Id, Qty = r.Qty });
            }
            return list;
        }
    }
}
