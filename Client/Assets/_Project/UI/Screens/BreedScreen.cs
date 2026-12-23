using System.Text;
using System.Collections.Generic;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Lai tạo, mẫu K5 (S37, H04 §8, UX08 C9, wireframe W10). Thanh trên: ‹ · "Lai tạo" · "Kho trứng c/d" · ×.
    /// Trái: ô Bố · + · Mẹ, dưới là danh sách ứng viên (mờ + một lý do; đã chọn một bên thì chỉ hiện cùng họ).
    /// Phải: dự báo (loài con, độ hiếm, nguyên tố, câu "không đảm bảo"), giá, thời gian, hồi phục; mỗi vùng cuộn và thẻ tự tăng chiều cao. Nút chính
    /// Bắt đầu lai → hộp xác nhận giá → <c>UI_breed_confirm</c>. Deeplink: <c>breed?a=DRG_x</c>.
    /// </summary>
    public sealed class BreedScreen : ViewBase
    {
        const float ParentH = 168, RowH = 64;

        ScreenChrome _chrome;
        Text _storage, _filter;
        RectTransform _parents, _list, _side, _stageHost, _summary;
        ScrollRect _forecastScroll;
        IslandPairStage _stage;
        string _stageKey, _celebrateJob;
        float _elapsed;
        bool _celebrating;
        UiButton _start;
        string _a, _b, _parentsSignature, _candidatesSignature, _forecastSignature;
        readonly List<Text> _reasonBindings = new List<Text>();
        readonly List<(JobState job, Text time, ProgressBar bar)> _runningBindings =
            new List<(JobState, Text, ProgressBar)>();
        readonly Dictionary<string, Text> _costBindings = new Dictionary<string, Text>();
        BreedScreenVM _vm;

        public override DeepLink RebuildLink
        {
            get
            {
                var args = new Dictionary<string, string>();
                if (_a != null) args.Add("a", _a);
                if (_b != null) args.Add("b", _b);
                return new DeepLink("breed", args);
            }
        }

        protected override void Build()
        {
            _a = Link.Arg("a");
            _b = Link.Arg("b");
            _chrome = ScreenChrome.Build((RectTransform)transform, "breed", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.breed.title");
            _storage = Ui.Text(_chrome.TopRight, "Storage", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
            UxId.Tag(_storage.gameObject, "breed.storage");
            Ui.Size(_storage, 200, 48);

            var left = Ui.Node("Left", _chrome.Body);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(0.55f, 1);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-Tokens.Space2, 0);
            var leftContent = Ui.ScrollV(left, Tokens.Space2, out _);
            _parents = Ui.Node("Parents", leftContent);
            Ui.Row(_parents, Tokens.Space2);
            // Tiêu đề danh sách và Gợi ý cặp chung một hàng để danh sách lộ ra nhiều hơn.
            var tools = leftContent;
            if (BottomCard.Beside)
            {
                tools = Ui.Node("Tools", leftContent);
                Ui.Row(tools, Tokens.Space2);
            }
            var heading = Ui.Text(tools, "Candidates", Loc.Get("ui.breed.candidates"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            var match = Ui.Button(tools, ButtonKind.Secondary, Loc.Get("ui.breed.match"), "breed.match");
            if (BottomCard.Beside)
            {
                Ui.Size(heading, 0, null, 1);
                Ui.FitWidth(match, 120);
            }
            else Ui.Size(match, null, Tokens.TouchMin);
            match.Clicked += Suggest;
            _filter = Ui.Text(leftContent, "Filter", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            _list = Ui.Node("List", leftContent);
            Ui.Column(_list, Tokens.Space1);
            UxId.Tag(_list.gameObject, "breed.candidates");

            var side = Ui.Panel(_chrome.Body, "Forecast", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(0.55f, 0);
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(Tokens.Space2, 0);
            srt.offsetMax = Vector2.zero;
            UxId.Tag(side.gameObject, "breed.forecast");
            var column = Ui.Stretch(Ui.Node("Body", srt), 12, 12, 12, 12);
            Ui.Column(column, Tokens.Space2);
            var sideArea = Ui.Node("List", column);
            Ui.Le(sideArea).flexibleHeight = 1;
            var sideContent = Ui.ScrollV(sideArea, Tokens.Space2, out _forecastScroll);
            _stageHost = Ui.Node("Pair", sideContent);
            Ui.Size(_stageHost, null, 120);
            UxId.Tag(_stageHost.gameObject, "breed.stage");
            _side = Ui.Node("Values", sideContent);
            Ui.Column(_side, Tokens.Space1);
            // Giá và thời gian ghim trên nút: thấy đủ trước khi bấm mà không phải cuộn dự báo.
            _summary = Ui.Node("Summary", column);
            Ui.Column(_summary, 2);
            UxId.Tag(_summary.gameObject, "breed.summary");
            _start = Ui.Button(column, ButtonKind.Primary, "", "breed.confirm");
            Ui.Size(_start, null, Tokens.TouchPrimary);
            _start.Clicked += Confirm;
        }

        public override void Refresh()
        {
            _vm = BreedPresenter.Screen(Ctx.State, _a, _b, Ctx.Now, Loc.Current, Ctx.Rules);
            _storage.text = _vm.StorageText;
            _filter.text = _vm.FilterText ?? "";
            ActionBinder.Apply(_start, _vm.Start);

            // Invalid deep-link IDs must not occupy an empty parent slot.
            _a = _vm.ParentA.DragonId;
            _b = _vm.ParentB.DragonId;
            SyncStage();
            string ParentKey(BreedParentVM p) => string.Join("|", p.DragonId, p.NameText, p.LevelText,
                p.RarityId, p.ElementId, Ctx.State.Dragon(p.DragonId)?.SpeciesId);
            string sig = ParentKey(_vm.ParentA) + ";" + ParentKey(_vm.ParentB);
            if (_parentsSignature != sig) { _parentsSignature = sig; BuildParents(); }

            var sb = new StringBuilder();
            foreach (var c in _vm.Candidates)
                sb.Append(c.DragonId).Append('|').Append(c.NameText).Append('|').Append(c.InfoText).Append('|')
                    .Append(c.ElementId).Append('|').Append(c.Eligible).Append('|').Append(c.Selected)
                    .Append('|').Append(c.ReasonText != null).Append(';');
            sig = sb.ToString();
            if (_candidatesSignature != sig) { _candidatesSignature = sig; BuildList(); }
            for (int i = 0; i < _reasonBindings.Count; i++)
                if (_reasonBindings[i] != null) _reasonBindings[i].text = _vm.Candidates[i].ReasonText;

            sb = new StringBuilder().Append(_vm.Running.Count).Append('|').Append(_vm.TimeText).Append('|')
                .Append(_vm.RestText).Append('|').Append(_vm.DisclaimerText).Append('|').Append(_vm.SureEggText);
            foreach (var job in Ctx.State.Jobs)
                if (job.Kind == JobKind.Breed)
                {
                    sb.Append('|').Append(job.Id).Append('|').Append(job.StartAt).Append('|').Append(job.EndAt)
                        .Append('|').Append(BreedingDetails.Pair(Ctx, job.ParentIds));
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                    sb.Append('|').Append(Ctx.CanSkipDemoJob(job.Id));
#endif
                }
            foreach (var egg in Ctx.State.Eggs)
                if (egg.Source == "breed" && egg.ParentIds?.Length == 2)
                    sb.Append('|').Append(egg.Id).Append('|').Append(BreedingDetails.Pair(Ctx, egg.ParentIds));
            foreach (string id in new[] { _a, _b })
            {
                var parent = Ctx.State.Dragon(id);
                if (parent == null) continue;
                sb.Append('|').Append(AppearanceKey(parent)).Append('|').Append(DragonPresenter.DisplayName(parent, Loc.Current));
            }
            foreach (var rows in new[] { _vm.Outcomes, _vm.Rarities, _vm.Elements })
            {
                sb.Append('#');
                foreach (var o in rows)
                    sb.Append(o.Id).Append('|').Append(o.NameText).Append('|').Append(o.ElementId)
                        .Append('|').Append(o.Value01).Append('|').Append(o.PercentText).Append(';');
            }
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            sb.Append('|').Append(Ctx.DemoRestDeadline);
#endif
            foreach (var c in _vm.Cost) sb.Append('|').Append(c.ResourceId);
            sig = sb.ToString();
            if (_forecastSignature != sig) { _forecastSignature = sig; BuildSide(); }
            for (int i = 0; i < _runningBindings.Count; i++)
            {
                var (job, time, bar) = _runningBindings[i];
                time.text = _vm.Running[i];
                bar.Set(job.EndAt <= job.StartAt ? 1 : Mathf.Clamp01((float)(Ctx.Now - job.StartAt) / (job.EndAt - job.StartAt)));
            }
            foreach (var c in _vm.Cost)
                if (_costBindings.TryGetValue(c.ResourceId, out var t)) BindCost(t, c);
        }

        void BuildParents()
        {
            Pve.Clear(_parents);
            AddParent(_vm.ParentA, "breed.parent_a", () => _a = null);
            var plus = Ui.Text(_parents, "Plus", "+", Tokens.TypeTitle, Tokens.TextSecondary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Size(plus, Mathf.Max(24, plus.preferredWidth), Tokens.TouchMin);
            AddParent(_vm.ParentB, "breed.parent_b", () => _b = null);
        }

        void AddParent(BreedParentVM p, string uxId, System.Action clear)
        {
            var card = Ui.Image(_parents, "Parent", Ui.CellFill(p.DragonId == null), Tokens.RadiusM, raycast: true);
            Ui.Size(card, Tokens.TouchMin, ParentH, 1);
            UxId.Tag(card.gameObject, uxId);
            var rt = card.rectTransform;
            var layout = Ui.Column(rt, Tokens.Space1);
            layout.padding = new RectOffset(8, 8, 8, 8);
            if (p.DragonId == null)
            {
                Ui.Text(rt, "Label", p.LabelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                Ui.Text(rt, "Empty", p.EmptyText, Tokens.TypeBody, Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                return;
            }
            // "Bỏ chọn" là viên phụ ở góc, không phải chữ trơ cạnh "Bố"; cả thẻ là vùng chạm.
            var head = Ui.Node("Head", rt);
            Ui.Row(head, Tokens.Space2);
            var side = Ui.Text(head, "Label", p.LabelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Size(side, 24, null, 1);
            var unpick = Ui.Image(head, "Unpick", Ui.Lifted, 12);
            UxId.Tag(unpick.gameObject, uxId + ".unpick");
            Ui.Ring(unpick.rectTransform, "Outline", Ui.SoftStroke, 12, 1.5f);
            Ui.Column(unpick.rectTransform, 0).padding = new RectOffset(8, 8, 3, 3);
            Ui.Text(unpick.rectTransform, "Text", Loc.Get("ui.breed.unpick") + " ×", Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, true);
            var portraitRow = Ui.Node("PortraitRow", rt);
            Ui.Row(portraitRow, 0, TextAnchor.MiddleCenter);
            var frame = Ui.Image(portraitRow, "PortraitFrame", Tokens.BgPanelOpaque, Tokens.RadiusM);
            Ui.Size(frame, 60, 60);
            Ui.Ring(frame.rectTransform, "Rarity", Tokens.Rarity(p.RarityId), Tokens.RadiusM, 2);
            var portrait = Ui.Image(frame.rectTransform, "Portrait", Color.clear);
            Ui.Stretch(portrait.rectTransform, 3, 3, 3, 3);
            portrait.preserveAspect = true;
            var dragon = Ctx.State.Dragon(p.DragonId);
            if (dragon != null)
                Ctx.Portraits?.Request(new PortraitRecipe
                {
                    SpeciesId = dragon.SpeciesId, Element = p.ElementId, Rarity = p.RarityId, SizePx = 96,
                }, portrait, urgent: true);
            Ui.Text(rt, "Name", p.NameText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            Ui.Text(rt, "Level", p.LevelText + " · " + p.ElementText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
            var chipHost = Ui.Node("Rarity", rt);
            Ui.Column(chipHost, 0);
            HatchScreen.RarityChip(chipHost, p.RarityId, p.RarityText);
            var btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { clear(); SelectPair(); });
        }

        void BuildList()
        {
            Pve.Clear(_list);
            _reasonBindings.Clear();
            foreach (var c in _vm.Candidates)
            {
                var row = Ui.Image(_list, "Cand_" + c.DragonId,
                    Ui.CellFill(c.Selected || !c.Eligible), Tokens.RadiusM, raycast: true);
                Ui.Size(row, null, RowH);
                UxId.Tag(row.gameObject, "breed.candidate");
                var rt = row.rectTransform;
                var layout = Ui.Row(rt, Tokens.Space2, TextAnchor.UpperLeft);
                layout.padding = new RectOffset(12, 12, 8, 8);
                if (c.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                var color = Tokens.Element(c.ElementId);
                if (!c.Eligible && !c.Selected) color.a = 0.45f;
                var dot = Ui.Image(rt, "Element", color, 12);
                Ui.Size(dot, 24, 24);
                Ui.ElementGlyph(dot.rectTransform, c.ElementId, 16);
                var info = Ui.Node("Info", rt);
                Ui.Size(info, 0, null, 1);
                Ui.Column(info, Tokens.Space1);
                Ui.Text(info, "Name", c.NameText, Tokens.TypeBody,
                    c.Eligible || c.Selected ? Tokens.TextPrimary : Tokens.TextSecondary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                Ui.Text(info, "Info", c.InfoText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                Text reason = null;
                if (c.ReasonText != null)
                    reason = Ui.Text(info, "Reason", c.ReasonText, Tokens.TypeCaption, Tokens.Warning, TextAnchor.MiddleLeft, true);
                _reasonBindings.Add(reason);
                string id = c.DragonId;
                var btn = row.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    var current = _vm.Candidates.Find(x => x.DragonId == id);
                    if (current != null) Pick(current);
                });
            }
        }

        void Pick(BreedCandidateVM c)
        {
            if (c.Selected)
            {
                if (_a == c.DragonId) _a = null;
                if (_b == c.DragonId) _b = null;
            }
            else if (!c.Eligible)
            {
                Ctx.Root.Toast(c.ReasonText, ToastKind.Info);
                return;
            }
            else if (_a == null) _a = c.DragonId;
            else _b = c.DragonId;
            SelectPair();
        }

        void SelectPair()
        {
            _celebrateJob = null;
            Refresh();
            _forecastScroll.StopMovement();
            _forecastScroll.content.anchoredPosition = Vector2.zero;
        }

        // A suggestion is local. Keep a single chosen parent, or cycle through compatible pairs.
        void Suggest()
        {
            var state = Ctx.State;
            if (BreedPresenter.EggUsed(state) >= BreedPresenter.EggCap(state))
            {
                Ctx.Root.Toast(Loc.Get("ui.breed.egg_full"), ToastKind.Info);
                return;
            }
            var dragons = state.Dragons;
            string fixedId = _a == null || _b == null ? _a ?? _b : null;
            string firstA = null, firstB = null;
            bool afterCurrent = false;
            for (int i = 0; i < dragons.Count; i++)
            for (int j = i + 1; j < dragons.Count; j++)
            {
                var a = dragons[i];
                var b = dragons[j];
                if (fixedId != null && fixedId != a.Id && fixedId != b.Id) continue;
                if (fixedId != null && (a.Id == _b || b.Id == _a)) (a, b) = (b, a);
                if (BreedPresenter.PairError(state, a, b, Ctx.Now, Ctx.Rules) != null) continue;
                if (firstA == null) { firstA = a.Id; firstB = b.Id; }
                if (fixedId != null || afterCurrent)
                {
                    _a = a.Id;
                    _b = b.Id;
                    SelectPair();
                    return;
                }
                afterCurrent = (a.Id == _a && b.Id == _b) || (a.Id == _b && b.Id == _a);
            }
            if (firstA == null)
            {
                Ctx.Root.Toast(Loc.Get("ui.breed.no_match"), ToastKind.Info);
                return;
            }
            _a = firstA;
            _b = firstB;
            SelectPair();
        }

        static string AppearanceKey(DragonState d)
        {
            if (d == null) return "";
            var key = new StringBuilder(d.Id).Append('|').Append(d.SpeciesId).Append('|')
                .Append(d.ElementPrimary).Append('|').Append(d.Age);
            foreach (var gene in d.KnownGenes)
                if (DragonTabsPresenter.IsAppearanceGene(gene.Key))
                    key.Append('|').Append(gene.Key).Append('=').Append(gene.Value);
            return key.ToString();
        }

        void SyncStage()
        {
            if (!isActiveAndEnabled) return;
            var state = Ctx.State;
            JobState job = null;
            if (_a == null && _b == null)
                job = state.Jobs.Find(j => j.Kind == JobKind.Breed && j.Id == _celebrateJob)
                    ?? state.Jobs.Find(j => j.Kind == JobKind.Breed);
            string[] parents = job?.ParentIds;
            var a = state.Dragon(parents?.Length == 2 ? parents[0] : _a);
            var b = state.Dragon(parents?.Length == 2 ? parents[1] : _b);
            string key = AppearanceKey(a) + "+" + AppearanceKey(b);
            bool celebrate = job != null && job.Id == _celebrateJob;
            if (_stageKey == key && celebrate == _celebrating) return;
            if (_stageKey != key)
            {
                ReleaseStage();
                _stageHost.gameObject.SetActive(a != null || b != null);
                _stageKey = key;
                if (a == null && b == null) return;
                _stage = new IslandPairStage(_stageHost, a?.SpeciesId, b?.SpeciesId,
                    a?.ElementPrimary, b?.ElementPrimary,
                    a?.Age.ToString().ToLowerInvariant(), b?.Age.ToString().ToLowerInvariant(),
                    a?.KnownGenes, b?.KnownGenes);
            }
            _elapsed = 0;
            _celebrating = celebrate;
            _stage?.Render(0, _celebrating);
        }

        void Update()
        {
            if (_stage == null) return;
            _elapsed += Time.unscaledDeltaTime;
            _stage.Render(_elapsed, _celebrating);
        }

        void OnEnable()
        {
            if (_vm != null) SyncStage();
        }

        void OnDisable() => ReleaseStage();

        void ReleaseStage()
        {
            _stage?.Dispose();
            _stage = null;
            _stageKey = null;
            _celebrating = false;
        }

        void BuildSide()
        {
            Pve.Clear(_side);
            Pve.Clear(_summary);
            _summary.gameObject.SetActive(_vm.Outcomes.Count > 0);
            _runningBindings.Clear();
            _costBindings.Clear();
            foreach (var job in Ctx.State.Jobs)
            {
                if (job.Kind != JobKind.Breed) continue;
                BreedingDetails.ParentLine(_side, Ctx, job.ParentIds, "breed.running.parents");
                var time = Ui.Text(_side, "Running", "", Tokens.TypeCaption, Tokens.Info, TextAnchor.MiddleLeft, true);
                var bar = Ui.Bar(_side, "Progress", Tokens.BrandPrimary, 8);
                Ui.Size(bar, null, 8);
                _runningBindings.Add((job, time, bar));
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                BreedingDetails.AddDemoSkip(_side, Ctx, job.Id, "breed.skip");
#endif
            }
            bool hasEgg = false;
            foreach (var egg in HatchPresenter.Sorted(Ctx.State, "newest", Ctx.Rules))
            {
                if (egg.Source != "breed" || egg.ParentIds?.Length != 2) continue;
                hasEgg = true;
                Ui.Text(_side, "Ready", Loc.Get("ui.breed.new_egg"), Tokens.TypeBody, Tokens.SuccessText,
                    TextAnchor.MiddleLeft, true, FontStyle.Bold);
                BreedingDetails.ParentLine(_side, Ctx, egg.ParentIds, "breed.egg.parents");
                var open = Ui.Button(_side, ButtonKind.Secondary, Loc.Get("ui.breed.to_nest"), "breed.open_egg");
                Ui.Size(open, null, Tokens.TouchMin);
                string id = egg.Id;
                open.Clicked += () =>
                {
                    if (Ctx.State.Egg(id) != null)
                        Ctx.Root.Open(new DeepLink("hatch", new Dictionary<string, string> { { "egg", id } }));
                };
            }
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            long rest = Ctx.DemoRestDeadline;
            if (rest > 0)
            {
                var skip = Ui.Button(_side, ButtonKind.Secondary, Loc.Get("ui.breed.demo_rest"), "breed.rest_skip");
                Ui.Size(skip, null, Tokens.TouchMin);
                skip.Clicked += () =>
                {
                    if (this != null && isActiveAndEnabled && skip != null && skip.gameObject.activeInHierarchy)
                        Ctx.Bus.AdvanceDemoRest(Ctx, rest);
                };
            }
#endif
            if (_vm.Outcomes.Count == 0)
            {
                Ui.Text(_side, "Hint", Loc.Get("ui.breed.need_pair"), Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                if (!hasEgg)
                {
                    var nest = Ui.Button(_side, ButtonKind.Secondary, Loc.Get("ui.breed.to_nest"), "breed.nest");
                    Ui.Size(nest, null, Tokens.TouchMin);
                    nest.Clicked += () => Ctx.Root.Open("hatch");
                }
                return;
            }
            foreach (var c in _vm.Cost) _costBindings[c.ResourceId] = CostLine(_summary, c);
            var duration = Ui.Text(_summary, "Time", _vm.TimeText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UxId.Tag(duration.gameObject, "breed.time");
            Ui.Text(_summary, "Rest", _vm.RestText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            Pve.Header(_side, Loc.Get("ui.breed.outcomes"), null);
            foreach (var o in _vm.Outcomes) Odds(_side, o, "breed.outcome");
            Pve.Header(_side, Loc.Get("ui.breed.rarity"), null);
            foreach (var o in _vm.Rarities) Odds(_side, o, "breed.rarity");
            Pve.Header(_side, Loc.Get("ui.breed.element"), null);
            foreach (var o in _vm.Elements) Odds(_side, o, "breed.element");
            var disc = Ui.Text(_side, "Disclaimer", _vm.DisclaimerText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            UxId.Tag(disc.gameObject, "breed.disclaimer");
            Ui.Text(_side, "Sure", _vm.SureEggText, Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.UpperLeft, true);
            BreedingDetails.ParentTraits(_side, Ctx, _a, _b);
        }

        static void Odds(RectTransform parent, OddsRowVM o, string uxId)
        {
            var row = Ui.Node("Odds_" + o.Id, parent);
            Ui.Column(row, Tokens.Space1);
            Ui.Size(row, null, 32);
            UxId.Tag(row.gameObject, uxId);
            var labels = Ui.Node("Labels", row);
            Ui.Row(labels, Tokens.Space2, TextAnchor.UpperLeft);
            var name = Ui.Text(labels, "Name", o.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Size(name, 0, null, 1);
            var pct = Ui.Text(labels, "Pct", o.PercentText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperRight, true, FontStyle.Bold);
            Ui.Size(pct, Mathf.Max(48, pct.preferredWidth), null);
            var bar = Ui.Bar(row, "Bar", o.ElementId != null ? Tokens.Element(o.ElementId) : Tokens.BrandPrimary, 6);
            Ui.Size(bar, null, 6);
            bar.Set(o.Value01);
        }

        static Text CostLine(RectTransform parent, CostLineVM c)
        {
            var line = Ui.Node("Cost_" + c.ResourceId, parent);
            Ui.Size(line, null, Mathf.Max(24, 22 * DisplaySettings.TextScale));
            Ui.Row(line, Tokens.Space2);
            var icon = ResourceIcon.Create(line, c.ResourceId, 18);
            Ui.Size(icon, 18, 18);
            // Cần / có; thiếu thì đỏ + ×, không chỉ dựa vào màu (C-16).
            var t = Ui.Text(line, "Amount", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Size(t, null, Mathf.Max(24, 22 * DisplaySettings.TextScale), 1);
            BindCost(t, c);
            return t;
        }

        static void BindCost(Text t, CostLineVM c)
        {
            t.text = c.NameText + "  " + c.NeedText + " / " + c.HaveText + (c.IsShort ? "  ×" : "");
            t.color = c.IsShort ? Tokens.DangerText : Tokens.TextPrimary;
        }

        /// <summary>confirm_cost (S37 §4): giá, thời gian bận/nghỉ, giữ 1 ô kho trứng.</summary>
        void Confirm()
        {
            var quote = _vm;
            if (quote?.Start == null || !quote.Start.Enabled || quote.Start.Pending) return;
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "breed_confirm",
                Title = Loc.Get("ui.breed.confirm_title"),
                PrimaryLabel = Loc.Get("ui.breed.start"),
                SecondaryLabel = Loc.Get("ui.btn.cancel"),
                BuildBody = (body, c) =>
                {
                    var pair = Ui.Text(body, "Pair", quote.ParentA.NameText + "  ×  " + quote.ParentB.NameText,
                        Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    UxId.Tag(pair.gameObject, "breed_confirm.parents");
                    foreach (var line in quote.Cost) CostLine(body, line);
                    foreach (var line in quote.ConfirmLines) Ui.Text(body, "Line", line, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                    Ui.Text(body, "Disclaimer", quote.DisclaimerText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                },
                OnPrimary = () => Commit(quote),
            });
        }

        void Commit(BreedScreenVM quote)
        {
            if (this == null || !isActiveAndEnabled) return;
            // Only submit the pair, preview and amounts the player saw in the dialog.
            Refresh();
            var start = _vm.Start;
            bool valid = start.Enabled && !start.Pending && start.Payload == quote.Start.Payload
                && _vm.TimeText == quote.TimeText && _vm.RestText == quote.RestText
                && _vm.Cost.Count == quote.Cost.Count;
            for (int i = 0; valid && i < quote.Cost.Count; i++)
                valid = _vm.Cost[i].ResourceId == quote.Cost[i].ResourceId && _vm.Cost[i].Need == quote.Cost[i].Need;
            if (!valid)
            {
                Ctx.Root.Toast(start.DisabledReasonText ?? Loc.Get("ui.breed.changed"), ToastKind.Info);
                return;
            }
            Ctx.Bus.Send(start.Endpoint, start.TargetId, start.PendingKey, r =>
            {
                if (!r.Accepted || r.StartedJob?.Kind != JobKind.Breed || this == null || !isActiveAndEnabled) return;
                Ctx.Root.Toast(Loc.Get("ui.toast.breed_started"), ToastKind.Success);
                if (_a != quote.ParentA.DragonId || _b != quote.ParentB.DragonId) return;
                _a = _b = null;
                _celebrateJob = r.StartedJob.Id;
                Refresh();
                _forecastScroll.StopMovement();
                _forecastScroll.content.anchoredPosition = Vector2.zero;
            }, start.Payload);
        }
    }
}
