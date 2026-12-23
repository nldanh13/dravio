using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dravio.UI.World
{
    /// <summary>
    /// Camera đảo 2.5D theo UX10 §2: phối cảnh FOV 20°, nghiêng 50° so với mặt đất, hướng cố định xoay 45° để lưới
    /// đảo thành hình thoi, không xoay. Kéo để trượt (giới hạn trong đảo), cuộn chuột / chụm hai ngón để zoom liên tục
    /// giữa ba mức xa (cả đảo) · vừa (mặc định) · gần (nhà 5 × 5 chiếm ~40% màn). Chạm thì báo điểm màn hình;
    /// chạm đè lên UI thì bỏ qua (HUD nhận chạm trước cảnh). Kết thúc chụm thì bỏ tap của cùng cử chỉ.
    /// Các số là điểm xuất phát UX10, chốt trong ux_specs.json sau khi thử máy thật.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IslandCamera : MonoBehaviour
    {
        public const float FieldOfView = 20f;
        public const float Pitch = 50f;
        public const float Yaw = 45f;
        /// <summary>Khoảng cách camera tới điểm nhìn (m = 1 ô lưới) ở ba mức zoom.</summary>
        public const float NearDistance = 28f, FarDistance = 240f;
        public const float DefaultIslandZoom = 0.70f;
        // Calibrate the 70% gameplay level to allow pan even on a wide
        // landscape viewport. The long distance to world view uses its own range.
        public const float MidDistance = 64f;
        /// <summary>
        /// Khung mở màn đảo: gần hơn mức vừa để vùng đã xây chiếm phần lớn màn (nhà chính 5 × 5 ≈ 1/4 chiều cao),
        /// nới ra tối đa tới mức vừa khi vùng đã xây rộng hơn <see cref="BuiltAreaScreenShare"/> bề ngang màn.
        /// </summary>
        public const float StartDistance = 46f, BuiltAreaScreenShare = 0.6f;
        /// <summary>Phần bề ngang màn dùng để đẩy cụm nhà mở màn sang trái, tránh cột nút bên phải.</summary>
        public const float HudShiftShare = 0.08f;
        public float Zoom01 => Distance <= MidDistance
            ? Mathf.Lerp(1f, DefaultIslandZoom, Mathf.InverseLerp(NearDistance, MidDistance, Distance))
            : Mathf.Lerp(DefaultIslandZoom, 0f, Mathf.InverseLerp(MidDistance, FarDistance, Distance));
        public bool IsAnimating => _animating;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        internal int ManualViewChange { get; private set; }
#endif
        public Func<bool> CanEnterWorld;
        public event Action WorldZoomRequested;
        bool _inputEnabled = true;
        public bool InputEnabled
        {
            get => _inputEnabled;
            set
            {
                if (_inputEnabled == value) return;
                _inputEnabled = value;
                _down = _dragging = _gestureCancelled = false;
                _lastPinch = 0;
            }
        }
        /// <summary>Hai ngưỡng vào/ra chế độ toàn đảo để không đổi qua lại ở ranh giới (UX10 §2).</summary>
        public const float OverviewEnter = 190f, OverviewExit = 170f;
        internal event Action<bool> OverviewChanged;
        const float TapSlopDp = 10f;

        public Camera Cam { get; private set; }
        public Vector3 Focus { get; private set; }
        public float Distance { get; private set; } = MidDistance;
        public bool Overview { get; private set; }

        /// <summary>Chạm (không kéo, không chụm) vào cảnh tại điểm màn hình.</summary>
        public event Action<Vector2> Tapped;

        /// <summary>
        /// Khi khác null (chế độ đặt công trình), một ngón kéo/chạm trên cảnh đi vào đây thay vì trượt camera;
        /// chụm hai ngón và cuộn chuột vẫn zoom. Gọi với điểm màn hình mỗi lần ngón di chuyển hoặc chạm.
        /// </summary>
        public Action<Vector2> PointerOverride;

        Rect _bounds;
        Vector3 _focusTarget;
        float _distanceTarget = MidDistance;
        bool _animating;

        // Trạng thái cử chỉ.
        bool _down;
        bool _dragging;
        bool _gestureCancelled;
        Vector2 _downPos;
        Vector2 _lastPos;
        float _lastPinch;

        public void Init(Rect worldBoundsXZ, Vector3 focus)
        {
            Cam = GetComponent<Camera>();
            Cam.orthographic = false;
            Cam.fieldOfView = FieldOfView;
            Cam.nearClipPlane = 1f;
            Cam.farClipPlane = 600f;
            _bounds = worldBoundsXZ;
            Focus = _focusTarget = Clamp(focus, Distance);
            Apply();
        }

        /// <summary>Đưa camera về một điểm và mức zoom, có chuyển mượt (giảm chuyển động thì nhảy ngay).</summary>
        public void MoveTo(Vector3 focus, float distance, bool instant = false)
        {
            _distanceTarget = Mathf.Clamp(distance, NearDistance, FarDistance);
            _focusTarget = Clamp(focus, _distanceTarget);
            _animating = !instant && !Theme.DisplaySettings.ReducedMotion;
            instant = !_animating;
            if (instant)
            {
                Focus = _focusTarget;
                Distance = _distanceTarget;
                Apply();
            }
        }

        /// <summary>Điểm nhìn sau khi giới hạn trong đảo ở khoảng cách cho trước (để so khung mặc định).</summary>
        public Vector3 Clamped(Vector3 focus, float distance) => Clamp(focus, distance);

        // Clamp the projected ground footprint as well as the focus. If the
        // viewport is larger than the island at overview zoom, pin that axis
        // to the island center instead of allowing a pan into empty ocean.
        Vector3 Clamp(Vector3 p, float distance)
        {
            var rotation = Quaternion.Euler(Pitch, Yaw, 0);
            var origin = -(rotation * Vector3.forward) * distance;
            float tangent = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            float minX = 0, maxX = 0, minZ = 0, maxZ = 0;
            for (int y = -1; y <= 1; y += 2)
            for (int x = -1; x <= 1; x += 2)
            {
                var ray = rotation * new Vector3(x * tangent * Cam.aspect, y * tangent, 1f);
                if (ray.y >= -0.0001f) continue;
                var ground = origin + ray * (-origin.y / ray.y);
                minX = Mathf.Min(minX, ground.x);
                maxX = Mathf.Max(maxX, ground.x);
                minZ = Mathf.Min(minZ, ground.z);
                maxZ = Mathf.Max(maxZ, ground.z);
            }
            return new Vector3(ClampAxis(p.x, _bounds.xMin, _bounds.xMax, minX, maxX), 0f,
                ClampAxis(p.z, _bounds.yMin, _bounds.yMax, minZ, maxZ));
        }

        static float ClampAxis(float value, float min, float max, float offsetMin, float offsetMax)
        {
            float lo = min - offsetMin, hi = max - offsetMax;
            return lo <= hi ? Mathf.Clamp(value, lo, hi) : (min + max) * 0.5f;
        }

        void Apply()
        {
            Focus = Clamp(Focus, Distance);
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            transform.rotation = rot;
            transform.position = Focus - rot * Vector3.forward * Distance;
            bool previous = Overview;
            if (!Overview && Distance > OverviewEnter) Overview = true;
            else if (Overview && Distance < OverviewExit) Overview = false;
            if (previous != Overview) OverviewChanged?.Invoke(Overview);
        }

        /// <summary>Camera đảo đang hoạt động gần nhất (cho kiểm tra trong khung hình của hoạt ảnh).</summary>
        static IslandCamera _active;
        static int _planesFrame = -1;
        static readonly Plane[] Planes = new Plane[6];

        /// <summary>
        /// Điểm có nằm trong khung camera đảo không (nới <paramref name="radius"/> mét). Không có camera đảo thì coi như thấy,
        /// để chân dung, trận và ảnh chụp không bị dừng hoạt ảnh. Mặt phẳng tính một lần mỗi khung.
        /// </summary>
        public static bool InView(Vector3 world, float radius)
        {
            var cam = _active != null && _active.isActiveAndEnabled ? _active.Cam : null;
            if (cam == null || !cam.enabled) return true;
            if (_planesFrame != Time.frameCount)
            {
                GeometryUtility.CalculateFrustumPlanes(cam, Planes);
                _planesFrame = Time.frameCount;
            }
            return GeometryUtility.TestPlanesAABB(Planes, new Bounds(world, Vector3.one * (2f * radius)));
        }

        float DpToPx => Theme.CanvasFit.PixelsPerUnit;

        void Update()
        {
            if (Cam == null) return;
            if (InputEnabled)
            {
                if (Input.touchCount > 0) HandleTouches();
                else HandleMouse();
                if (InputEnabled) EdgeScroll();
            }

            if (_animating)
            {
                _focusTarget = Clamp(_focusTarget, _distanceTarget);
                float k = Theme.DisplaySettings.ReducedMotion ? 1f : 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
                Focus = Vector3.Lerp(Focus, _focusTarget, k);
                Distance = Mathf.Lerp(Distance, _distanceTarget, k);
                if ((Focus - _focusTarget).sqrMagnitude < 0.0004f && Mathf.Abs(Distance - _distanceTarget) < 0.05f)
                {
                    Focus = _focusTarget;
                    Distance = _distanceTarget;
                    _animating = false;
                }
            }
            Apply();
            _active = this;
            Dravio.Core.AnimationLod.CameraDistance = Distance;
        }

        void OnDisable()
        {
            if (_active != this) return;
            _active = null;
            Dravio.Core.AnimationLod.CameraDistance = 0;
        }

        // IMGUI HUD is outside EventSystem; a caller may supply its actual screen regions.
        public Func<Vector2, bool> ExternalUi;
        bool OverUi(int pointerId = -1)
        {
            if (ExternalUi != null)
            {
                if (pointerId < 0 && ExternalUi(Input.mousePosition)) return true;
                for (int i = 0; i < Input.touchCount; i++)
                    if (Input.GetTouch(i).fingerId == pointerId && ExternalUi(Input.GetTouch(i).position)) return true;
            }
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject(pointerId);
        }

        void HandleMouse()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f && !OverUi()) ZoomAt(Input.mousePosition, Mathf.Pow(0.88f, scroll));

            if (Input.GetMouseButtonDown(0))
            {
                if (OverUi()) return;
                Begin(Input.mousePosition);
            }
            else if (_down && Input.GetMouseButton(0)) Move(Input.mousePosition);
            else if (_down && Input.GetMouseButtonUp(0)) End();
        }

        void HandleTouches()
        {
            if (Input.touchCount >= 2)
            {
                // Chụm: zoom quanh trung điểm, hủy tap của cả cử chỉ này.
                var a = Input.GetTouch(0);
                var b = Input.GetTouch(1);
                float d = Vector2.Distance(a.position, b.position);
                Vector2 mid = (a.position + b.position) * 0.5f;
                if (!_gestureCancelled || a.phase == TouchPhase.Began || b.phase == TouchPhase.Began)
                {
                    if (OverUi(a.fingerId) || OverUi(b.fingerId))
                    {
                        _down = false;
                        _lastPinch = 0;
                        return;
                    }
                    _gestureCancelled = true;
                    _down = true;
                    _dragging = true;
                    _lastPinch = d;
                    _lastPos = mid;
                    return;
                }
                if (_lastPinch > 1f) ZoomAt(mid, _lastPinch / Mathf.Max(1f, d));
                if (InputEnabled) Pan(_lastPos, mid);
                _lastPinch = d;
                _lastPos = mid;
                return;
            }

            var t = Input.GetTouch(0);
            switch (t.phase)
            {
                case TouchPhase.Began:
                    if (OverUi(t.fingerId)) return;
                    _gestureCancelled = false;
                    Begin(t.position);
                    break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (_down) Move(t.position);
                    break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (_down) End();
                    _gestureCancelled = false;
                    break;
            }
        }

        void Begin(Vector2 pos)
        {
            _down = true;
            _dragging = false;
            _downPos = _lastPos = pos;
            PointerOverride?.Invoke(pos);
        }

        void Move(Vector2 pos)
        {
            if (!_dragging && (pos - _downPos).magnitude > TapSlopDp * DpToPx) _dragging = true;
            if (_dragging)
            {
                if (PointerOverride != null && !_gestureCancelled) PointerOverride(pos);
                else Pan(_lastPos, pos);
            }
            _lastPos = pos;
        }

        void End()
        {
            bool tap = _down && !_dragging && !_gestureCancelled;
            _down = _dragging = false;
            if (tap && PointerOverride == null && (ExternalUi == null || !ExternalUi(_downPos))) Tapped?.Invoke(_downPos);
        }

        /// <summary>
        /// Chế độ đặt: kéo công trình sát mép màn (32 dp) thì camera tự trượt 200 dp/giây về phía đó (S24 §2.3), rồi báo lại
        /// vị trí ngón để khối bóng đi theo phần đảo vừa lộ ra. Chỉ khi đang kéo thật, không phải chạm, không phải chụm.
        /// </summary>
        void EdgeScroll()
        {
            if (PointerOverride == null || !_down || !_dragging || _gestureCancelled) return;
            var (vx, vy) = Dravio.Core.Navigation.EdgePan.Velocity(_lastPos.x, _lastPos.y, Screen.width, Screen.height, DpToPx);
            if (vx == 0f && vy == 0f) return;
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var step = new Vector2(vx, vy) * Time.unscaledDeltaTime;
            Pan(center, center - step);
            PointerOverride(_lastPos);
        }

        /// <summary>Kéo: điểm mặt đất dưới ngón tay đi theo ngón tay.</summary>
        void Pan(Vector2 from, Vector2 to)
        {
            if (!Ground(from, out var a) || !Ground(to, out var b)) return;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            ManualViewChange++;
#endif
            _animating = false;
            Focus = _focusTarget = Clamp(Focus + (a - b), Distance);
            Apply();
        }

        public void ZoomAt(Vector2 screen, float factor)
        {
            if (!InputEnabled || Cam == null || factor <= 0 || float.IsNaN(factor) || float.IsInfinity(factor)) return;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            ManualViewChange++;
#endif
            float requested = Distance * factor;
            // Only an outward user gesture, never a programmatic focus or
            // placement zoom, may cross the world boundary.
            if (factor > 1f && requested >= FarDistance && PointerOverride == null &&
                CanEnterWorld?.Invoke() == true && WorldZoomRequested != null)
            {
                WorldZoomRequested.Invoke();
                return;
            }
            _animating = false;
            bool anchored = Ground(screen, out var before);
            Distance = _distanceTarget = Mathf.Clamp(requested, NearDistance, FarDistance);
            Apply();
            if (anchored && Ground(screen, out var after))
                Focus = _focusTarget = Clamp(Focus + (before - after), Distance);
            Apply();
        }

        /// <summary>Giao tia từ điểm màn hình với mặt đất y = 0.</summary>
        public bool Ground(Vector2 screen, out Vector3 point)
        {
            var ray = Cam.ScreenPointToRay(screen);
            point = default;
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return false;
            float t = -ray.origin.y / ray.direction.y;
            if (t < 0) return false;
            point = ray.origin + ray.direction * t;
            return true;
        }
    }
}
