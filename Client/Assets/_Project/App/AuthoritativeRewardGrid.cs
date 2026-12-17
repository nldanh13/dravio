#if UNITY_EDITOR
using System.Collections.Generic;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.App
{
    internal sealed partial class AuthoritativeSystemCanvas
    {
        readonly List<RectTransform> _rewardIcons = new List<RectTransform>();
        string _animatedReward;
        double _rewardStart;

        // Preserve the 96 dp cell at normal scale and reflow for larger text.
        static int RewardColumns(float width) => Mathf.Clamp(Mathf.FloorToInt(
            (width - 2 * Tokens.Space4 + Tokens.Space2) / (96 * DisplaySettings.TextScale + Tokens.Space2)),
            1, RewardPresenter.Columns);

        void BuildReward(RewardReceipt receipt)
        {
            var title = Ui.Text(_body, "Title", LocalRewardPresentation.Title(receipt?.Endpoint, Loc.Current),
                Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            Ui.Size(title, height: Tokens.TypeTitle);
            if (receipt == null || receipt.Entries.Length == 0) return;

            var sources = LocalRewardPresentation.Sources(receipt, Loc.Current);
            if (sources != null)
            {
                var count = Ui.Text(_body, "Sources", sources, Tokens.TypeBody, Tokens.TextSecondary,
                    TextAnchor.MiddleCenter, true);
                UxId.Tag(count.gameObject, "local.system.reward.sources");
            }
            var entries = LocalRewardPresentation.DisplayEntries(receipt);
            bool animate = !DisplaySettings.ReducedMotion && receipt.RequestId != _animatedReward;
            _animatedReward = receipt.RequestId;
            _rewardStart = Time.unscaledTimeAsDouble;
            long config = _ctx.GameState.Snapshot?.ConfigVersion ?? 0;
            int columns = Mathf.Min(RewardColumns(_panel.rect.width), entries.Length);
            for (int start = 0; start < entries.Length; start += columns)
            {
                var row = Ui.Node("Grants", _body);
                Ui.Row(row, Tokens.Space2, TextAnchor.UpperCenter).childForceExpandHeight = true;
                for (int index = start; index < start + columns; index++)
                {
                    if (index >= entries.Length)
                    {
                        Ui.Size(Ui.Node("Spacer", row), width: 0, flexW: 1);
                        continue;
                    }
                    var entry = LocalRewardPresentation.Cell(entries[index], config, Loc.Current);
                    var card = Ui.Image(row, "Reward", Tokens.BgRaised, Tokens.RadiusM);
                    Skin.Apply(card, "frame.raised");
                    UxId.Tag(card.gameObject, "local.system.reward.grant:" + index);
                    Ui.Size(card, width: 0, height: 96, flexW: 1);
                    var box = card.rectTransform;
                    Ui.Column(box, Tokens.Space1, TextAnchor.MiddleCenter).padding = new RectOffset(8, 8, 10, 10);
                    var slot = Ui.Node("Icon", box);
                    Ui.Size(slot, height: 44);
                    RectTransform icon;
                    if (entry.Resource != null) icon = ResourceIcon.Create(slot, entry.Resource, 44);
                    else
                    {
                        var bag = Ui.Image(slot, "Bag", Color.white);
                        bag.sprite = Skin.Sprite("icon.hud.bag") ?? SpriteFactory.HudIcon("bag");
                        bag.preserveAspect = true;
                        icon = bag.rectTransform;
                    }
                    Ui.Place(icon, Ui.Center, Vector2.zero, new Vector2(44, 44));
                    if (animate && index < RewardPresenter.NoScrollMax) _rewardIcons.Add(icon);
                    Ui.Text(box, "Amount", entry.Amount, Tokens.TypeNumber, Tokens.BrandPrimary,
                        TextAnchor.MiddleCenter, true, FontStyle.Bold);
                    Ui.Text(box, "Name", entry.Name, Tokens.TypeBody, Tokens.TextPrimary,
                        TextAnchor.MiddleCenter, true);
                }
            }
        }

        // Only the icon scales. The text and dismiss target stay readable and
        // usable from the first frame, even when the game clock is paused.
        void AnimateRewardIcons()
        {
            if (_rewardIcons.Count == 0) return;
            float elapsed = (float)(Time.unscaledTimeAsDouble - _rewardStart);
            float t = 0;
            for (int i = 0; i < _rewardIcons.Count; i++)
            {
                t = DisplaySettings.ReducedMotion ? 1 : Mathf.Clamp01((elapsed - i * .025f) / Tokens.MotionPanel);
                _rewardIcons[i].localScale = Vector3.one * Mathf.SmoothStep(.72f, 1, t);
            }
            if (t >= 1) _rewardIcons.Clear();
        }
    }
}
#endif
