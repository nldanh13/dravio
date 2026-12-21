using Dravio.Core.Procedural;
using Dravio.Core.Skin;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    internal enum DragonPose
    {
        Idle, Walk, Work, Sleep, Eat, Tired, BegFood, Happy, Windup, Attack, Hit, Defeat, Hatch
    }

    /// <summary>One approved family slot across the island, portraits and combat. Never owns an entity or a clock.</summary>
    public sealed class DragonVisual
    {
        internal const float BlockWidth = .48f, BlockHeight = .62f;

        public static bool Greybox
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return System.Environment.GetEnvironmentVariable("DRAVIO_GREYBOX") == "1";
#else
                return false;
#endif
            }
        }

        readonly ModelView _view;
        readonly MeshRenderer _block;
        readonly Color _color;
        DragonPose? _pose;
        bool _animated;
        internal readonly float Height, Length;

        DragonVisual(ModelView view, float length, MeshRenderer block = null, Color color = default)
        {
            _view = view;
            _block = block;
            _color = color;
            Height = view == null ? BlockHeight * length : view.Height;
            Length = length;
        }

        // A null result leaves the existing articulated low-poly rig in charge of posing.
        internal static DragonVisual Spawn(Transform parent, string family, Color color, bool islandShadow = false)
        {
            var slot = SkinCatalog.Get("model.dragon." + family);
            if (Greybox)
            {
                float length = slot?.SizeM ?? SkinCatalog.DragonBaseLengthM;
                var block = MeshKit.Spawn("Body", parent, "dragon:greybox", Block,
                    key => key == "front" ? Color.white : color, islandShadow);
                block.gameObject.layer = parent.gameObject.layer;
                block.transform.localScale = Vector3.one * length;
                return new DragonVisual(null, length, block, color);
            }
            if (slot == null) return null;
            var skin = Skin.Model(slot.Id);
            if (skin?.Prefab == null || skin.Prefab.GetComponentInChildren<Rigidbody>(true) != null) return null;
            var view = ModelView.Spawn(skin, parent, "Body", ModelFit.Length, slot.SizeM, islandShadow);
            return new DragonVisual(view, slot.SizeM);
        }

        static ProcMesh Block()
        {
            // Unit length, feet at y=0 and white nose pointing +Z. No primitive colliders.
            var mesh = new ProcMesh();
            mesh.Box("body", new V3(0, BlockHeight * .5f, -.09f), new V3(BlockWidth, BlockHeight, .82f));
            mesh.Cone("front", new V3(0, .44f, .32f), .14f, .18f, 4, new V3(0, 0, 1));
            return mesh;
        }

        Color Tint(string key)
        {
            if (key == "front") return Color.white;
            switch (_pose)
            {
                case DragonPose.Hit: return Tokens.DangerText;
                case DragonPose.Attack: case DragonPose.Windup: case DragonPose.Work: return Tokens.Warning;
                case DragonPose.Happy: case DragonPose.Hatch: case DragonPose.Eat: return Tokens.SuccessText;
                case DragonPose.Tired: case DragonPose.Sleep: case DragonPose.Defeat: return Color.gray;
                default: return _color;
            }
        }

        // Never leave the previous one-shot active when an optional clip is missing.
        internal bool Play(DragonPose pose)
        {
            if (_pose == pose) return _animated;
            _pose = pose;
            if (_block != null) MeshKit.Paint(_block, Tint);
            if (_view == null || !_view.HasClips) return false;
            string suffix = pose == DragonPose.BegFood ? "beg_food" : pose.ToString();
            _animated = _view.Play(suffix)
                || (pose == DragonPose.Walk && _view.Play("move"))
                || (pose == DragonPose.Windup && _view.Play("skill"))
                || (pose == DragonPose.Defeat && _view.Play("die"))
                || (pose == DragonPose.Tired && _view.Play("sleep"))
                || (pose == DragonPose.Hatch && _view.Play("happy"))
                || _view.Play("idle");
            if (!_animated) _view.Rest();
            return _animated;
        }

        // Timelines supply elapsed seconds for loops or a 0..1 fraction for a fixed event window.
        internal void Sample(DragonPose pose, float time, bool loop = false)
        {
            if (Play(pose)) _view.Sample(time, loop);
        }
    }
}
