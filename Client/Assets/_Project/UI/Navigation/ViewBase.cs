using Dravio.Core.Navigation;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Gốc của mọi view (HUD, panel, màn, hộp thoại). View dựng node một lần trong Build, rồi chỉ gắn lại
    /// view-model trong Refresh. Tick chạy mỗi giây cho đếm ngược (một bộ đếm chung, H08 §1.2).
    /// </summary>
    public abstract class ViewBase : MonoBehaviour
    {
        protected GameContext Ctx { get; private set; }
        public DeepLink Link { get; private set; }
        /// <summary>Đích cục bộ khi dựng lại UI; view có thể giữ tab đã chọn mà không đổi ngăn xếp.</summary>
        public virtual DeepLink RebuildLink => Link;

        public void Init(GameContext ctx, DeepLink link)
        {
            Ctx = ctx;
            Link = link;
            Build();
            Refresh();
        }

        protected abstract void Build();
        public abstract void Refresh();
        public virtual void Tick() => Refresh();

        /// <summary>Back hệ thống. Trả về false nếu view không xử lý (để router xử lý tiếp).</summary>
        public virtual bool OnBack() => false;
    }
}
