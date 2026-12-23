using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Dravio.UI.World
{
    /// <summary>Cách co giãn model skin cho vừa chỗ trên đảo.</summary>
    public enum ModelFit
    {
        /// <summary>Cạnh ngang lớn nhất = cỡ đích, căn giữa chân (công trình).</summary>
        Footprint,
        /// <summary>Chiều dài theo hướng mặt (+z) = cỡ đích (rồng).</summary>
        Length,
        /// <summary>Chiều cao = cỡ đích (người).</summary>
        Height,
    }

    /// <summary>
    /// Model 3D thật (FBX đã duyệt trong skin) đặt trên đảo: co giãn đều cho vừa chỗ, chân chạm y = 0, phát clip
    /// (<c>idle</c>, <c>work</c>, <c>hammer</c>) bằng Playables, không cần Animator Controller. Giảm chuyển động thì đứng ở khung đầu.
    /// </summary>
    public sealed class ModelView : MonoBehaviour
    {
        public float Height { get; private set; }
        public bool HasClips => _model != null && _model.Clips != null && _model.Clips.Length > 0;

        SkinModel _model;
        Animator _animator;
        PlayableGraph _graph;
        AnimationClipPlayable _playable;
        AnimationClip _clip;
        bool _manual;
        // Animation LOD (Dravio.Core.AnimationLod): island models only, not portraits or replays.
        bool _lod, _lodStepping;
        double _lodNext, _lodTime;
        float _lodPhase;

        public static ModelView Spawn(SkinModel model, Transform parent, string name, ModelFit fit, float size, bool islandShadow = false)
        {
            var root = new GameObject(name) { layer = parent.gameObject.layer };
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<ModelView>();
            view._model = model;
            model.Retain();

            // Đo ở gốc thế giới, chưa xoay, rồi mới gắn vào chỗ.
            var inst = Instantiate(model.Prefab);
            inst.name = "Mesh";
            // Portrait and replay cameras have private culling masks, including nested skinned meshes.
            foreach (var part in inst.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = root.layer;
            inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            inst.transform.localScale = Vector3.one;
            var b = Bounds(inst);
            float measure = fit == ModelFit.Footprint ? Mathf.Max(b.size.x, b.size.z) : fit == ModelFit.Length ? b.size.z : b.size.y;
            float k = measure > 1e-4f && size > 0 ? size / measure : 1f;
            inst.transform.SetParent(root.transform, false);
            inst.transform.localScale = Vector3.one * k;
            var offset = new Vector3(fit == ModelFit.Footprint ? -b.center.x : 0, -b.min.y, fit == ModelFit.Footprint ? -b.center.z : 0);
            inst.transform.localPosition = offset * k;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
                Destroy(c);
            }
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                bool opaque = r is MeshRenderer || r is SkinnedMeshRenderer;
                foreach (var material in r.sharedMaterials)
                    if (material == null || material.renderQueue >= 3000) opaque = false;
                IslandAtmosphere.Caster(r, islandShadow && opaque);
            }
            view.Height = b.size.y * k;
            view._animator = inst.GetComponentInChildren<Animator>(true);
            if (view._animator == null && view.HasClips) view._animator = inst.AddComponent<Animator>();
            if (view._animator != null)
            {
                view._animator.applyRootMotion = false;
                view._animator.fireEvents = false;
                // On the island, skip bone evaluation and skinning entirely while no camera sees the model.
                // Portraits and replays sample manually and keep the default.
                if (islandShadow) view._animator.cullingMode = AnimatorCullingMode.CullCompletely;
            }
            view._lod = islandShadow;
            // Pha lệch chỉ cần rải đều giữa các model, không phải định danh: dùng hash tham chiếu của CLR
            // thay GetInstanceID (lỗi biên dịch từ Unity 6.5) và không phụ thuộc kiểu EntityId.
            view._lodPhase = (System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(root) & 1023) / 1023f;
            return view;
        }

        static Bounds Bounds(GameObject go)
        {
            // Fit against the same LOD0 geometry as the approval audit. A distant billboard
            // must not change the near model's scale or lift its feet off the ground.
            var b = new Bounds();
            bool started = false;
            foreach (var renderer in SkinModel.LevelZero(go))
            {
                if (started) b.Encapsulate(renderer.bounds);
                else { b = renderer.bounds; started = true; }
            }
            return started ? b : new Bounds(Vector3.zero, Vector3.one);
        }

        /// <summary>Phát clip lặp có tên kết thúc bằng <paramref name="suffix"/>; không có thì giữ nguyên clip đang chạy.</summary>
        public bool Play(string suffix)
        {
            if (_animator == null) return false;
            var clip = _model.Clip(suffix);
            if (clip == null || clip.legacy) return false;
            if (clip == _clip) return true;
            if (_graph.IsValid()) _graph.Destroy();
            _manual = false;
            _lodStepping = false;
            _clip = clip;
            _playable = AnimationPlayableUtilities.PlayClip(_animator, clip, out _graph);
            if (DisplaySettings.ReducedMotion) _playable.SetSpeed(0);
            if (!isActiveAndEnabled) _graph.Stop();
            return true;
        }

        internal void Rest()
        {
            if (!_graph.IsValid()) return;
            _graph.Destroy();
            _clip = null;
            _animator.Rebind();
        }

        internal void Sample(float time, bool loop)
        {
            if (!_graph.IsValid() || !isActiveAndEnabled) return;
            if (!_manual)
            {
                _manual = true;
                _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                _playable.SetSpeed(0);
            }
            float length = _clip.length;
            _playable.SetTime(DisplaySettings.ReducedMotion || length <= 0 ? 0 :
                loop ? Mathf.Repeat(time, length) : length * Mathf.Clamp01(time));
            _graph.Evaluate(0);
        }

        void Update()
        {
            if (_manual || !_graph.IsValid() || _clip == null) return;
            bool reduced = DisplaySettings.ReducedMotion;
            _playable.SetSpeed(reduced || Dravio.Core.SimulationGate.Frozen ? 0 : 1);
            if (Dravio.Core.SimulationGate.Frozen) return;
            if (reduced)
            {
                _lodTime = 0;
                if (_playable.GetTime() != 0) { _playable.SetTime(0); if (_lodStepping) _graph.Evaluate(0); }
                return;
            }
            if (_lod && StepFar()) return;
            double t = _playable.GetTime();
            if (_clip.length > 0 && t > _clip.length) _playable.SetTime(t % _clip.length);
        }

        /// <summary>Camera kéo xa: tự chạy graph ở 15 lần/giây thay vì mỗi khung. Trả true khi đang tự chạy.</summary>
        bool StepFar()
        {
            bool visible = IslandCamera.InView(transform.position, Mathf.Max(2f, Height + 1f));
            bool far = Dravio.Core.AnimationLod.Far || !visible;
            if (far != _lodStepping)
            {
                _lodStepping = far;
                if (far) _lodTime = _playable.GetTime();
                else _playable.SetTime(_lodTime);
                _lodNext = 0;
                _graph.SetTimeUpdateMode(far ? DirectorUpdateMode.Manual : DirectorUpdateMode.GameTime);
            }
            if (!far) return false;
            _lodTime += Time.deltaTime;
            if (_clip.length > 0 && _lodTime > _clip.length) _lodTime %= _clip.length;
            if (visible && Dravio.Core.AnimationLod.Due(ref _lodNext, Time.timeAsDouble, _lodPhase))
            {
                _playable.SetTime(_lodTime);
                _graph.Evaluate(0);
            }
            return true;
        }

        void OnEnable()
        {
            if (_graph.IsValid()) _graph.Play();
        }

        void OnDisable()
        {
            if (_graph.IsValid()) _graph.Stop();
        }

        void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
            _model?.Release();
        }
    }
}
