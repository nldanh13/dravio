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
        System.Random _rng;
        Vector3 _target, _look;
        float _wait, _wave, _act, _lastPet = -999f;
        WorldDragon _petting;
        const float PetCooldown = 60f, PetSeconds = 2f, CheerSeconds = 1.5f;
        bool _moving, _placed;

        static readonly Quaternion FaceCamera = Quaternion.Euler(0, IslandCamera.Yaw + 180f, 0);

        public static WorldLeader Create(Transform parent, IslandWorld world, string leaderModel)
        {
            var go = new GameObject("Leader");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<WorldLeader>();
            l._world = world;
            l._rng = new System.Random(20261211);
            WorldKit.Flat("Shadow", go.transform, new Vector3(0.08f, 0.02f, -0.08f), 0.7f, new Color(0, 0, 0, 0.3f), WorldKit.SoftDisc());
            l._view = WorldBuilding.Person(go.transform, "Body", Skin.Model("model.hum.leader." + (leaderModel == "f" ? "f" : "m")),
                "hum:leader", CharacterShapes.Leader, false, "idle", out l._body);
            l._wait = 2f;
            return l;
        }

        /// <summary>Quay mặt về camera và vẫy tay (chạm vào thủ lĩnh).</summary>
        public void Wave()
        {
            _moving = false;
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
            _petting = null;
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
            if (!_placed)
            {
                transform.localPosition = Home;
                transform.localRotation = FaceCamera;
                _placed = true;
            }
            if (_act > 0)
            {
                // Vuốt đầu rồng: nghiêng người tới trước rồi đứng thẳng lại.
                _act -= Time.deltaTime;
                float lean = DisplaySettings.ReducedMotion ? 0 : Mathf.Sin(Mathf.Clamp01(1f - _act / PetSeconds) * Mathf.PI) * 18f;
                if (_view == null || !_view.HasClips) _body.localRotation = Quaternion.Euler(lean, 0, 0);
                if (_act <= 0)
                {
                    _body.localRotation = Quaternion.identity;
                    _petting = null;
                    _view?.Play("idle");
                }
                return;
            }
            if (_wave > 0)
            {
                _wave -= Time.deltaTime;
                // Người dựng bằng code không có xương: nhún hai lần thay cho vẫy tay.
                if (_view == null || !_view.HasClips)
                    _body.localPosition = new Vector3(0, DisplaySettings.ReducedMotion ? 0 : Mathf.Abs(Mathf.Sin(_wave * Mathf.PI * 2 / WaveSeconds * 2)) * 0.12f, 0);
                if (_wave <= 0 && _view != null) _view.Play("idle");
                return;
            }
            if (DisplaySettings.ReducedMotion || NightBorder.Level > 0.6f)
            {
                if (_moving || (transform.localPosition - Home).sqrMagnitude > 1e-4f)
                {
                    _moving = false;
                    transform.localPosition = Home;
                    transform.localRotation = FaceCamera;
                    _body.localPosition = Vector3.zero;
                    _view?.Play("idle");
                }
                return;
            }
            if (!_moving)
            {
                _wait -= Time.deltaTime;
                if (_wait > 0) return;
                var pts = _world.PointsOfInterest();
                if (pts.Count == 0) { _wait = 4f; return; }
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
                _body.localPosition = Vector3.zero;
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
            if (_view == null || !_view.HasClips)
                _body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.05f, 0);
        }
    }
}
