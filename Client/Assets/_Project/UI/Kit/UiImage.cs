using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Image không tự báo cỡ sprite cho layout. Sprite tròn và viên thuốc vẽ ở bán kính 64 dp nên Image thường báo cao
    /// 128 dp: hàng ngang kéo icon thành bầu dục và chip thành cột. Ở đây cỡ chỉ đến từ Ui.Size hoặc nội dung bên trong.
    /// </summary>
    public sealed class UiImage : Image
    {
        public override float preferredWidth => 0;
        public override float preferredHeight => 0;
    }
}
