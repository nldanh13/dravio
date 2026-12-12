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

        public static ModelView Spawn(SkinModel model, Transform parent, string name, ModelFit fit, float size, bool islandShadow = false)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<ModelView>();
            view._model = model;

            // Đo ở gốc thế giới, chưa xoay, rồi mới gắn vào chỗ.
            var inst = Instantiate(model.Prefab);
            inst.name = "Mesh";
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
            if (view._animator != null) view._animator.applyRootMotion = false;
            return view;
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>Phát clip lặp có tên kết thúc bằng <paramref name="suffix"/>; không có thì giữ nguyên clip đang chạy.</summary>
        public bool Play(string suffix)
        {
            if (_animator == null) return false;
            var clip = _model.Clip(suffix);
            if (clip == null) return false;
            if (clip == _clip) return true;
            if (_graph.IsValid()) _graph.Destroy();
            _clip = clip;
            _playable = AnimationPlayableUtilities.PlayClip(_animator, clip, out _graph);
            if (!isActiveAndEnabled) _graph.Stop();
            return true;
        }

        void Update()
        {
            if (!_graph.IsValid() || _clip == null) return;
            _playable.SetSpeed(DisplaySettings.ReducedMotion ? 0 : 1);
            if (DisplaySettings.ReducedMotion) { _playable.SetTime(0); return; }
            double t = _playable.GetTime();
            if (_clip.length > 0 && t > _clip.length) _playable.SetTime(t % _clip.length);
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
        }
    }
}
