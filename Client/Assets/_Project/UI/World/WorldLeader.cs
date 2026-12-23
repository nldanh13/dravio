using Dravio.Core.Procedural;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>
    /// Thủ lĩnh trên đảo (AN06 §2.1): đi dạo giữa các điểm thú vị (Nhà chính, công trình đang xây, rồng đang rảnh),
    /// dừng 4–10 giây mỗi điểm và nhìn về phía điểm đó. Đi xuyên qua rồng và thợ, không né. Chạm vào thì quay mặt
    /// về camera và vẫy tay (<see cref="Wave"/>). Ban đêm hoặc khi giảm chuyển động thì đứng yên trước Nhà chính.
    /// Model thật (<c>model.hum.leader.m/f</c>) phát clip idle/walk/wave; không có thì dùng người chibi dựng bằng code.
    /// </summary>
    public sealed class WorldLeader : MonoBehaviour
    {
        const float WalkSpeed = 0.9f;
        const float WaveSeconds = 1.5f;

        /// <summary>Chỗ đứng chờ trước Nhà chính (do <see cref="IslandWorld"/> đặt).</summary>
        public Vector3 Home;
        public Vector3 Middle => transform.position + Vector3.up * 0.45f;
        public bool Moving => _moving;

        IslandWorld _world;
        ModelView _view;
        Transform _body;
        GameObject _shadow;
        internal void SetOverview(bool overview)
        {
            _body.gameObject.SetActive(!overview);
            _shadow.SetActive(!overview);
        }
        System.Random _rng;
        Vector3 _target, _look;
        float _wait, _wave, _act, _lastPet = -999f;
        WorldDragon _petting;
        const float PetCooldown = 60f, PetSeconds = 2f, CheerSeconds = 1.5f;
        bool _moving, _placed;
        float _poseY, _posePitch;
        string _gesture = "wave";
        public bool Gesturing => _wave > 0;

        static readonly Quaternion FaceCamera = Quaternion.Euler(0, IslandCamera.Yaw + 180f, 0);

        public static WorldLeader Create(Transform parent, IslandWorld world, string leaderModel)
        {
            var go = new GameObject("Leader");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<WorldLeader>();
            l._world = world;
            l._rng = new System.Random(20261211);
            l._shadow = WorldKit.ContactShadow(go.transform, Vector2.zero, new Vector2(0.65f, 0.8f));
            l._view = WorldBuilding.Person(go.transform, "Body", Skin.Model("model.hum.leader." + (leaderModel == "f" ? "f" : "m")),
                "hum:leader", CharacterShapes.Leader, false, "idle", out l._body);
            l._wait = 2f;
            return l;
        }

        /// <summary>Quay mặt về camera và vẫy tay (chạm vào thủ lĩnh).</summary>
        public void Wave()
        {
            _moving = false;
            _act = 0;
            _petting = null;
            _gesture = "wave";
            _wave = WaveSeconds;
            _wait = 3f;
            transform.localRotation = FaceCamera;
            if (_view == null || !_view.Play("wave")) _view?.Play("idle");
        }

        /// <summary>Reo mừng khi công trình gần đó xong (≤ 8 m, AN06 §3 cheer).</summary>
        public void Cheer(Vector3 at)
        {
            if (NightBorder.Level > 0.6f || (at - transform.localPosition).sqrMagnitude > 64f) return;
            _moving = false;
            _act = 0;
            _petting = null;
            _gesture = "cheer";
            var face = at - transform.localPosition;
            face.y = 0;
            if (face.sqrMagnitude > 0.01f) transform.localRotation = Quaternion.LookRotation(face);
            _wave = CheerSeconds;
            _wait = 3f;
            if (_view == null || !_view.Play("cheer")) _view?.Play("idle");
        }

        /// <summary>Đang vuốt ve rồng (kiểm thử).</summary>
        public bool Petting => _act > 0 && _petting != null;

        void Update()
        {
            if (Dravio.Core.SimulationGate.Frozen) return;
            if (!_placed)
            {
                transform.localPosition = Home;
                transform.localRotation = FaceCamera;
                _placed = true;
            }
            // Night and reduced motion stop autonomous gestures immediately,
            // even if a pet or cheer was already running at the home point.
            if (DisplaySettings.ReducedMotion || NightBorder.Level > 0.6f)
            {
                bool reset = _moving || _act > 0 || _wave > 0 || _petting != null ||
                    (transform.localPosition - Home).sqrMagnitude > 1e-4f;
                _moving = false;
                _act = _wave = 0;
                _petting = null;
                transform.localPosition = Home;
                transform.localRotation = FaceCamera;
                Pose(0, 0, true);
                if (reset) { _wait = 2f; _view?.Play("idle"); }
                return;
            }
            if (_act > 0)
            {
                // A removed or newly working dragon cannot keep a stale pet pose.
                if (_petting == null || _petting.Working)
                    _act = 0;
                else _act = Mathf.Max(0, _act - Time.deltaTime);
                float lean = Mathf.Sin(Mathf.Clamp01(1f - _act / PetSeconds) * Mathf.PI) * 18f;
                Pose(0, lean);
                if (_act <= 0)
                {
                    _petting = null;
                    _view?.Play("idle");
                }
                return;
            }
            if (_wave > 0)
            {
                _wave = Mathf.Max(0, _wave - Time.deltaTime);
                float progress = 1f - _wave / WaveSeconds;
                float hop = Mathf.Abs(Mathf.Sin(progress * Mathf.PI * 2f)) * (_gesture == "cheer" ? 0.12f : 0.06f);
                Pose(hop, _gesture == "wave" ? -6f * Mathf.Sin(progress * Mathf.PI) : 0);
                if (_wave <= 0) _view?.Play("idle");
                return;
            }
            if (!_moving)
            {
                _wait -= Time.deltaTime;
                if (_wait > 0) { Pose(0, 0); return; }
                var pts = _world.PointsOfInterest();
                if (pts.Count == 0) { _wait = 4f; Pose(0, 0); return; }
                var pick = pts[_rng.Next(pts.Count)];
                _target = pick.stand;
                _look = pick.look;
                // Vuốt ve rồng tối đa 1 lần/60 s, chỉ ở zoom gần hoặc vừa (AN06 §4.1); rồng đứng chờ trong lúc thủ lĩnh đi tới.
                _petting = null;
                bool canPet = pick.dragon != null && Time.time - _lastPet >= PetCooldown && _world.Camera != null && !_world.Camera.Overview;
                if (canPet)
                {
                    _petting = pick.dragon;
                    float walk = (_target - transform.localPosition).magnitude / WalkSpeed;
                    _petting.Hold(walk + PetSeconds + 1.5f);
                }
                _moving = true;
                if (_view == null || !_view.Play("walk")) _view?.Play("idle");
            }
            var pos = transform.localPosition;
            var to = _target - pos;
            to.y = 0;
            float step = WalkSpeed * Time.deltaTime;
            if (to.magnitude <= step)
            {
                transform.localPosition = _target;
                _moving = false;
                _wait = 4f + (float)_rng.NextDouble() * 6f;
                var face = _look - _target;
                face.y = 0;
                transform.localRotation = face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : FaceCamera;
                Pose(0, 0);
                if (_petting != null && !_petting.Working)
                {
                    _lastPet = Time.time;
                    _act = PetSeconds;
                    _wait = 2f + (float)_rng.NextDouble() * 3f;
                    _petting.Petted(transform.localPosition, PetSeconds);
                    float head = _petting.HeadHeight;
                    string clip = head < 0.8f ? "pet_low" : head <= 1.6f ? "pet_mid" : "pet_high";
                    if (_view == null || !_view.Play(clip)) _view?.Play("idle");
                    return;
                }
                _petting = null;
                _view?.Play("idle");
                return;
            }
            transform.localPosition = pos + to.normalized * step;
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, Quaternion.LookRotation(to), 300f * Time.deltaTime);
            Pose(Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.05f, 4f);
        }

        // Blend only the fallback model root. Imported clips own their pose.
        void Pose(float y, float pitch, bool immediate = false)
        {
            if (_body == null || !_body.gameObject.activeSelf || (_view != null && _view.HasClips)) return;
            float blend = immediate ? 1f : 1f - Mathf.Exp(-Time.deltaTime * 12f);
            _poseY = Mathf.Lerp(_poseY, y, blend);
            _posePitch = Mathf.Lerp(_posePitch, pitch, blend);
            _body.localPosition = Vector3.up * _poseY;
            _body.localRotation = Quaternion.Euler(_posePitch, 0, 0);
        }
    }
}
