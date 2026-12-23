using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Đảo mờ tối phía sau cửa sổ màn con. Chụp đảo đúng một khung ở cỡ nhỏ lúc mở màn rồi tắt camera như cũ,
    /// nên thấy được đảo mà không vẽ cảnh 3D liên tục phía sau.
    /// </summary>
    public sealed class ScreenBackdrop : MonoBehaviour
    {
        const int MaxWidth = 480;
        RawImage _view;
        RenderTexture _shot;

        public static ScreenBackdrop Create(RectTransform layer)
        {
            var host = Ui.Stretch(Ui.Node("ScreenBackdrop", layer));
            var backdrop = host.gameObject.AddComponent<ScreenBackdrop>();
            var view = Ui.Stretch(Ui.Node("Island", host));
            backdrop._view = view.gameObject.AddComponent<RawImage>();
            backdrop._view.raycastTarget = false;
            backdrop._view.color = Tokens.BackdropSea;
            var dim = Ui.Image(host, "Dim", Tokens.BackdropDim, 0, raycast: true);
            Ui.Stretch(dim.rectTransform);
            host.gameObject.SetActive(false);
            return backdrop;
        }

        /// <summary>Gọi khi cảnh đảo còn bật. Không chụp được (không có GPU) thì nền là màu biển.</summary>
        public void Capture(Camera camera)
        {
            Release();
            if (camera == null || !camera.isActiveAndEnabled || Screen.width < 2 || Screen.height < 2 ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            int width = Mathf.Min(MaxWidth, Screen.width);
            int height = Mathf.Max(1, Mathf.RoundToInt(width * (float)Screen.height / Screen.width));
            _shot = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
                { name = "ScreenBackdrop", filterMode = FilterMode.Bilinear };
            if (!_shot.Create()) { Release(); return; }
            var previous = camera.targetTexture;
            camera.targetTexture = _shot;
            camera.Render();
            camera.targetTexture = previous;
            _view.texture = _shot;
            _view.color = Color.white;
        }

        // Android có thể thu hồi RenderTexture khi app ra nền: về màu biển thay vì khung đen.
        void Update()
        {
            if (_shot != null && !_shot.IsCreated()) Release();
        }

        public void Release()
        {
            if (_view != null)
            {
                _view.texture = null;
                _view.color = Tokens.BackdropSea;
            }
            if (_shot == null) return;
            _shot.Release();
            Destroy(_shot);
            _shot = null;
        }

        void OnDestroy() => Release();
    }
}
