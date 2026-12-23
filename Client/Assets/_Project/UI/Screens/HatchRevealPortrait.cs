#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;

namespace Dravio.UI.Screens
{
    /// <summary>Receipt-only S39 animation. The dialog retains elapsed time across state refreshes.</summary>
    internal sealed class HatchRevealPortrait : MonoBehaviour
    {
        public const float Settled = 3f, ShellBreak = 1.45f;
        bool _sounded = true;
        float _start;
        IslandHatchStage _stage;
        UiButton _skip;

        public void Init(DragonState baby, float start, System.Action skipped)
        {
            _start = start;
            var host = (RectTransform)transform;
            _stage = new IslandHatchStage(host, baby.SpeciesId, baby.ElementPrimary, baby.KnownGenes);
            if (DisplaySettings.ReducedMotion || Time.unscaledTime - _start >= Settled) return;
            _sounded = Time.unscaledTime - _start >= ShellBreak; // Hộp dựng lại sau khi vỏ vỡ thì không kêu lần nữa.
            var controls = Ui.Stretch(Ui.Node("Controls", host), 4, 4, 4, 4);
            Ui.Row(controls, 0, TextAnchor.LowerRight);
            _skip = Ui.Button(controls, ButtonKind.Secondary, Loc.Get("ui.replay.skip"), "reveal.skip");
            Ui.FitWidth(_skip, 72);
            _skip.Clicked += () =>
            {
                _start = Time.unscaledTime - Settled;
                skipped();
                Update();
            };
        }

        void Update()
        {
            float elapsed = Time.unscaledTime - _start;
            _stage?.Render(elapsed, true, 1f);
            if (!_sounded && elapsed >= ShellBreak)
            {
                _sounded = true;
                Dravio.Core.Audio.Sfx.Play(Dravio.Core.Audio.SfxCue.Hatch);
            }
            if (_skip == null || (elapsed < Settled && !DisplaySettings.ReducedMotion)) return;
            _skip.gameObject.SetActive(false);
            _skip = null;
        }

        void OnDisable()
        {
            _stage?.Dispose();
            _stage = null;
        }
    }
}
#endif
