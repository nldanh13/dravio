using System;
using Dravio.Core;
using Dravio.Core.Audio;
using Dravio.Core.Media;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.UI.World;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Khoảnh khắc trứng nở (S39 <c>hatch_reveal</c>, EMOTIONAL_REWARD_V1 §2 #3): trứng lắc hai nhịp, ánh vàng ấm bung ra, rồng con
    /// hiện, rồi thẻ thông tin và hai nút. Chỉ mở sau biên nhận nhận trứng thành công và chỉ chiếu dữ liệu trong biên nhận đó.
    /// Chạm bất kỳ đâu hoặc Back để tua tới kết quả. Giảm chuyển động: vào thẳng kết quả, chỉ mờ dần. Nhịp nằm ở
    /// <see cref="HatchRevealPlan"/>.
    /// </summary>
    public sealed class HatchingReveal : MonoBehaviour
    {
        const float ScrimAlpha = 0.65f, CalmFade = 0.15f;
        const float EggW = 144, EggH = 180, GlowSize = 460, RaysSize = 560;
        const float MaxPortrait = 300, MaxCard = 340, Gap = 16, EdgeGap = 12;
        /// <summary>Khung hình khựng (dựng rồng, nạp ảnh) không được nuốt mất một nhịp lắc.</summary>
        const float MaxStep = 0.1f;

        GameContext _ctx;
        DialogSpec _spec;
        HatchRevealVM _vm;
        DragonState _dragon;
        Func<float> _clock;
        float _t, _age, _cheerAt = -1;
        bool _sounded, _settled;

        RectTransform _safe, _egg, _portrait, _card, _cardBody, _footer, _skip;
        Image _wash, _glow, _rays, _crack;
        CanvasGroup _content, _eggGroup, _portraitGroup, _cardGroup, _footerGroup;
        Text _title;
        Color _warm;
        Vector2 _laidOut;
        float _middle, _restX;

        /// <summary>Đã tới kết quả: đủ thông tin, hai nút bấm được.</summary>
        public bool Settled => _settled;

        /// <summary>Mở lớp nở trứng cho một biên nhận đã được chấp nhận; biên nhận khác thì không làm gì.</summary>
        public static void Show(GameContext ctx, FakeReceipt receipt)
        {
            if (receipt == null || !receipt.Accepted || receipt.NewDragon == null) return;
            var vm = HatchPresenter.Reveal(receipt.NewDragon, receipt.HatchPreserved, receipt.CodexFirst, Loc.Current, ctx.Rules);
            HatchingReveal view = null;
            var spec = new DialogSpec { Id = "hatch_reveal" };
            spec.BuildStage = (host, c) =>
            {
                view = host.gameObject.AddComponent<HatchingReveal>();
                view.Build(host, c, spec, vm, receipt.NewDragon);
            };
            spec.OnBack = () => view != null && view.Skip();
            ctx.Root.ShowDialog(spec);
        }

        /// <summary>Tua tới kết quả. Trả false khi đã ở kết quả.</summary>
        public bool Skip()
        {
            if (_settled) return false;
            _t = HatchRevealPlan.Settled;
            Apply();
            return true;
        }

        void Build(RectTransform host, GameContext ctx, DialogSpec spec, HatchRevealVM vm, DragonState dragon)
        {
            _ctx = ctx;
            _spec = spec;
            _vm = vm;
            _dragon = dragon;
            _clock = () => _t;
            _warm = Tokens.Pal("hatch.light", "#FFD27A");
            if (DisplaySettings.ReducedMotion) _t = HatchRevealPlan.Settled;
            UxId.Tag(host.gameObject, "hatch_reveal");

            // Nền tối nhận mọi cú chạm: không gì lọt xuống đảo hay màn Ấp trứng.
            var dim = Tokens.BgScrim;
            dim.a = ScrimAlpha;
            var scrim = Ui.Image(host, "Scrim", dim, 0, raycast: true);
            Ui.Stretch(scrim.rectTransform);
            UxId.Tag(scrim.gameObject, "reveal.scrim");
            var tap = scrim.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => Skip());

            var content = Ui.Stretch(Ui.Node("Content", host));
            _content = content.gameObject.AddComponent<CanvasGroup>();
            _safe = Ui.Stretch(Ui.Node("Safe", content));
            _safe.gameObject.AddComponent<SafeAreaFitter>();

            _rays = Light("Rays", SpriteFactory.Rays(), RaysSize);
            _glow = Light("Glow", SpriteFactory.Glow(), GlowSize);
            BuildPortrait();
            BuildEgg();
            _wash = Ui.Image(content, "Wash", _warm);
            Ui.Stretch(_wash.rectTransform);

            _title = Ui.Text(_safe, "Title", _vm.TitleText, Tokens.TypeTitle, Tokens.FrameLip, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UxId.Tag(_title.gameObject, "reveal.title");
            BuildCard();
            BuildFooter();

            var hint = Ui.Text(_safe, "Skip", Loc.Get("ui.reveal.skip"), Tokens.TypeSmall, Tokens.FrameLip, TextAnchor.MiddleCenter, true);
            _skip = hint.rectTransform;
            UxId.Tag(hint.gameObject, "reveal.skip");

            RevealBeat.Attach(_title, _clock, HatchRevealPlan.Portrait);
            RevealBeat.Attach(_card, _clock, HatchRevealPlan.Info);
            RevealBeat.Attach(_footer, _clock, HatchRevealPlan.Actions);
            Layout();
            Apply();
        }

        Image Light(string name, Sprite sprite, float size)
        {
            var light = Ui.Image(_safe, name, _warm);
            light.sprite = sprite;
            Ui.Place(light.rectTransform, Ui.Center, Vector2.zero, new Vector2(size, size));
            return light;
        }

        void BuildEgg()
        {
            _egg = Ui.Node("Egg", _safe);
            Ui.Place(_egg, Ui.Center, Vector2.zero, new Vector2(EggW, EggH));
            // Lắc quanh đáy trứng như đang nằm trong ổ.
            _egg.pivot = new Vector2(0.5f, 0.08f);
            _eggGroup = _egg.gameObject.AddComponent<CanvasGroup>();
            UxId.Tag(_egg.gameObject, "reveal.egg");
            EggLayer("Shell", SpriteFactory.EggShell(), Color.white);
            EggLayer("Spots", SpriteFactory.EggSpots(), Color.Lerp(Tokens.Element(_vm.ElementId), Color.white, 0.25f));
            // Epic trở lên: ánh trong vết nứt mang màu độ hiếm (EMOTIONAL_REWARD_V1 §5), còn lại là vàng ấm.
            bool special = RarityFlair.For(_vm.RarityId, false).Any;
            _crack = EggLayer("Crack", SpriteFactory.EggCrack(), special ? Tokens.Rarity(_vm.RarityId) : Tokens.FrameWoodDark);
        }

        Image EggLayer(string name, Sprite sprite, Color color)
        {
            var layer = Ui.Image(_egg, name, color);
            layer.sprite = sprite;
            Ui.Stretch(layer.rectTransform);
            return layer;
        }

        void BuildPortrait()
        {
            var frame = Ui.Image(_safe, "Portrait", Tokens.FrameLip, Tokens.RadiusM);
            _portrait = frame.rectTransform;
            _portraitGroup = frame.gameObject.AddComponent<CanvasGroup>();
            UxId.Tag(frame.gameObject, "reveal.portrait");
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            _artHost = Ui.Stretch(Ui.Node("Dragon", _portrait), 5, 5, 5, 5);
#else
            var art = Ui.Image(_portrait, "Dragon", Color.clear);
            Ui.Stretch(art.rectTransform, 12, 12, 12, 12);
            art.preserveAspect = true;
            _ctx.Portraits?.Request(new PortraitRecipe
            {
                SpeciesId = _dragon.SpeciesId, Element = _vm.ElementId, Rarity = _vm.RarityId, SizePx = 320,
            }, art, urgent: true);
#endif
            var ring = Ui.Ring(_portrait, "Rarity", Tokens.Rarity(_vm.RarityId), Tokens.RadiusM, 3);
            RarityFlairView.Attach(_portrait, _vm.RarityId, ring, _dragon.Id, Tokens.RadiusM);
        }

        void BuildCard()
        {
            var panel = Ui.Panel(_safe, "Card", Tokens.RadiusL);
            _card = panel.rectTransform;
            _cardGroup = panel.gameObject.AddComponent<CanvasGroup>();
            Ui.Ring(_card, "WoodRim", Tokens.FrameWood, Tokens.RadiusL, 3);
            UxId.Tag(panel.gameObject, "reveal.card");
            // Bình thường vừa khít; chỉ chữ phóng rất to mới phải cuộn.
            var area = Ui.Stretch(Ui.Node("Area", _card), 16, 16, 14, 14);
            _cardBody = Ui.ScrollV(area, Tokens.Space2, out _);

            var name = Ui.Text(_cardBody, "Name", _vm.NameText, Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(name.gameObject, "reveal.name");
            var chips = Ui.Node("Chips", _cardBody);
            Ui.WrapRow(chips, Tokens.Space2);
            HatchScreen.RarityChip(chips, _vm.RarityId, _vm.RarityText);
            Ui.ElementChip(chips, _vm.ElementId, _vm.ElementText);
            foreach (string element in _dragon.ElementSecondary)
                if (element != _vm.ElementId) Ui.ElementChip(chips, element, Loc.Get("element." + element));
            if (_vm.NewCodex)
            {
                var chip = Ui.Image(chips, "NewCodex", Tokens.SuccessBg, 12);
                Ui.Column(chip.rectTransform, 0).padding = new RectOffset(8, 8, 4, 4);
                var text = Ui.Text(chip.rectTransform, "Text", _vm.NewCodexText, Tokens.TypeCaption, Tokens.On(Tokens.SuccessBg, Tokens.TextPrimary), TextAnchor.MiddleCenter, true, FontStyle.Bold);
                Ui.Le(chip).preferredWidth = text.preferredWidth + 16;
                UxId.Tag(chip.gameObject, "reveal.new_codex");
            }

            var home = Ui.Image(_cardBody, "Destination", Ui.CellFill(false), 10);
            var row = Ui.Row(home.rectTransform, Tokens.Space2);
            row.padding = new RectOffset(10, 10, 8, 8);
            UxId.Tag(home.gameObject, _vm.Preserved ? "reveal.preserved" : "reveal.active");
            var tint = _vm.Preserved ? Tokens.Info : Tokens.SuccessText;
            var icon = Ui.Image(home.rectTransform, "Icon", tint);
            icon.sprite = _vm.Preserved ? SpriteFactory.ItemIcon("growth_speedup") : SpriteFactory.HudIcon("dragons");
            Ui.Size(icon, 20, 20);
            Ui.Le(icon).preferredHeight = 20;
            Ui.Size(Ui.Text(home.rectTransform, "Text", _vm.DestinationText, Tokens.TypeSmall, tint, TextAnchor.MiddleLeft, true, FontStyle.Bold), 0, null, 1);

            if (_vm.FamilyText != null)
                Ui.Text(_cardBody, "Family", _vm.FamilyText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            BreedingDetails.Offspring(_cardBody, _ctx, _dragon);
        }

        void BuildFooter()
        {
            _footer = Ui.Node("Footer", _safe);
            _footerGroup = _footer.gameObject.AddComponent<CanvasGroup>();
            Ui.Row(_footer, Tokens.Space4, TextAnchor.MiddleCenter);
            Action(_vm.Home, ButtonKind.Secondary, 136);
            Action(_vm.Profile, ButtonKind.Primary, 176);
        }

        void Action(ActionVM action, ButtonKind kind, float width)
        {
            var button = Ui.Button(_footer, kind, action.LabelText, action.UxId);
            Ui.FitWidth(button, width);
            button.Clicked += () =>
            {
                if (!_ctx.Root.CloseDialog(_spec)) return;
                if (action.Target == "island") _ctx.Root.CloseAllScreens();
                else _ctx.Root.Open(action.Target);
            };
        }

        /// <summary>Tiêu đề trên, nút đáy, phần giữa chia cho chân dung và thẻ. Chỉ chạy khi cỡ vùng an toàn đổi.</summary>
        void Layout()
        {
            _laidOut = _safe.rect.size;
            float width = _laidOut.x > 0 ? _laidOut.x : Tokens.CanvasDp.x, height = _laidOut.y > 0 ? _laidOut.y : Tokens.CanvasDp.y;
            float inner = Mathf.Max(1, width - 2 * Tokens.HudMargin);

            float titleHeight = Ui.TextHeight(_title, inner, 28);
            Ui.Place(_title.rectTransform, Ui.TopCenter, new Vector2(0, -EdgeGap), new Vector2(inner, titleHeight));
            Ui.Place(_footer, Ui.BottomCenter, new Vector2(0, EdgeGap), new Vector2(inner, Tokens.TouchPrimary));
            LayoutRebuilder.ForceRebuildLayoutImmediate(_footer);
            float footerHeight = Mathf.Max(Tokens.TouchPrimary, LayoutUtility.GetPreferredHeight(_footer));
            _footer.sizeDelta = new Vector2(inner, footerHeight);
            Ui.Place(_skip, Ui.BottomCenter, new Vector2(0, EdgeGap), new Vector2(inner, footerHeight));

            float top = EdgeGap + titleHeight + EdgeGap, bottom = EdgeGap + footerHeight + EdgeGap;
            float free = Mathf.Max(1, height - top - bottom);
            _middle = (bottom - top) / 2;
            float side = Mathf.Min(free, Mathf.Min(MaxPortrait, inner * 0.42f));
            float cardWidth = Mathf.Min(MaxCard, inner - side - Gap);
            _restX = -(side + Gap + cardWidth) / 2 + side / 2;
            Ui.Place(_portrait, Ui.Center, new Vector2(0, _middle), new Vector2(side, side));

            Ui.Place(_card, Ui.Center, Vector2.zero, new Vector2(cardWidth, free));
            LayoutRebuilder.ForceRebuildLayoutImmediate(_cardBody);
            float cardHeight = Mathf.Min(free, LayoutUtility.GetPreferredHeight(_cardBody) + 28);
            Ui.Place(_card, Ui.Center, new Vector2(_restX + side / 2 + Gap + cardWidth / 2, _middle), new Vector2(cardWidth, cardHeight));
        }

        void Update()
        {
            float step = Mathf.Min(MaxStep, Time.unscaledDeltaTime);
            _age += step;
            if (_t < HatchRevealPlan.Settled) _t = DisplaySettings.ReducedMotion ? HatchRevealPlan.Settled : _t + step;
            Apply();
        }

        void LateUpdate()
        {
            if (_safe == null || _safe.rect.size == _laidOut) return;
            Layout();
            Apply();
        }

        void Apply()
        {
            bool calm = DisplaySettings.ReducedMotion;
            float t = _t;
            _content.alpha = calm ? Mathf.Clamp01(_age / CalmFade) : 1f;

            float x = _restX * HatchRevealPlan.Slide(t);
            var centre = new Vector2(x, _middle);
            bool egg = HatchRevealPlan.EggAlpha(t) > 0f;
            if (_egg.gameObject.activeSelf != egg) _egg.gameObject.SetActive(egg);
            if (egg)
            {
                _egg.anchoredPosition = new Vector2(0, _middle - EggH * 0.42f);
                _egg.localRotation = Quaternion.Euler(0, 0, HatchRevealPlan.Tilt(t));
                _egg.localScale = Vector3.one * HatchRevealPlan.EggScale(t);
                _eggGroup.alpha = HatchRevealPlan.EggAlpha(t);
                Fade(_crack, HatchRevealPlan.Crack(t));
            }

            float glow = HatchRevealPlan.Glow(t);
            _glow.rectTransform.anchoredPosition = centre;
            _glow.rectTransform.localScale = Vector3.one * (0.5f + 0.5f * glow);
            Fade(_glow, glow);
            _rays.rectTransform.anchoredPosition = centre;
            _rays.rectTransform.localScale = Vector3.one * (0.4f + 0.6f * glow);
            _rays.rectTransform.localRotation = Quaternion.Euler(0, 0, -10f * t);
            Fade(_rays, 0.6f * glow);
            Fade(_wash, calm ? 0f : HatchRevealPlan.Wash(t));

            _portrait.anchoredPosition = centre;
            _portrait.localScale = Vector3.one * HatchRevealPlan.PortraitScale(t);
            _portraitGroup.alpha = HatchRevealPlan.PortraitAlpha(t);
            DrawDragon(t);

            bool settled = t >= HatchRevealPlan.Settled;
            if (_settled != settled || _age <= 0f)
            {
                _settled = settled;
                // Chưa tới kết quả thì cú chạm đi xuyên thẻ và nút xuống nền để tua nhanh.
                _cardGroup.blocksRaycasts = _footerGroup.blocksRaycasts = settled;
                _skip.gameObject.SetActive(!settled);
            }
            Sound(t);
        }

        static void Fade(Image image, float alpha)
        {
            var color = image.color;
            if (Mathf.Approximately(color.a, alpha)) return;
            color.a = alpha;
            image.color = color;
        }

        /// <summary>Vỏ vỡ rồi mới chúc mừng; tua nhanh hay Giảm chuyển động vẫn nghe đủ hai âm, mỗi âm một lần.</summary>
        void Sound(float t)
        {
            if (!_sounded)
            {
                if (t < HatchRevealPlan.Burst) return;
                _sounded = true;
                _cheerAt = _age + HatchRevealPlan.CheerDelay;
                Sfx.Play(SfxCue.Hatch);
                Haptics.Play(Haptics.ForHatch(_vm.RarityId), Time.unscaledTimeAsDouble);
            }
            else if (_cheerAt >= 0f && _age >= _cheerAt)
            {
                _cheerAt = -1f;
                Sfx.Play(SfxCue.LevelUp);
            }
        }

#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        // Đồng hồ của cảnh chân dung lúc rồng vừa ló khỏi vỏ: rồng đứng dậy, nhún chào rồi thở nhẹ.
        const float DragonHello = 1.9f;
        RectTransform _artHost;
        IslandHatchStage _stage;
        bool _drawn;

        void DrawDragon(float t)
        {
            // Dựng rồng ngay khung đầu, khi trứng còn đứng yên, để lúc ánh sáng bung không bị khựng.
            if (_stage == null) _stage = new IslandHatchStage(_artHost, _dragon.SpeciesId, _dragon.ElementPrimary, _dragon.KnownGenes);
            if (_drawn && t < HatchRevealPlan.Portrait) return;
            _drawn = true;
            // Sau kết quả thì cảnh vẫn thở theo thời gian thật.
            _stage.Render(DragonHello + (t < HatchRevealPlan.Settled ? Mathf.Max(0f, t - HatchRevealPlan.Portrait) : Lively()), true, 1f);
        }

        float _settledAge = -1f;

        float Lively()
        {
            if (_settledAge < 0f) _settledAge = _age;
            return HatchRevealPlan.Settled - HatchRevealPlan.Portrait + _age - _settledAge;
        }

        void OnDisable()
        {
            _stage?.Dispose();
            _stage = null;
        }
#else
        void DrawDragon(float t) { }
#endif
    }
}
