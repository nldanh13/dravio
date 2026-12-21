using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Lớp UI bám cảnh 3D (L0): mỗi công trình có nhãn tên + cấp và thanh tiến độ khi đang nâng, bong bóng thu hoạch
    /// khi đệm ≥ 50% (H03 §1, UX08 B1, C-20). Vị trí chiếu từ nóc công trình trong <see cref="IslandWorld"/> mỗi frame.
    /// Ở mức toàn đảo chỉ giữ cấp và bong bóng để không rối. Chạm bong bóng gửi <c>UI_building_collect</c>;
    /// chạm công trình do camera đảo bắt (UiRoot), không qua lớp này.
    /// </summary>
    public sealed class IslandScene : ViewBase
    {
        static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            { "BLD_001", "#C0563B" }, { "BLD_003", "#7E5BB5" }, { "BLD_004", "#9CBF4E" }, { "BLD_005", "#6E4A2A" },
            { "BLD_006", "#6F7A83" }, { "BLD_007", "#D9A93A" }, { "BLD_008", "#4F7C93" },
        };

        public static Color ColorOf(string typeId) =>
            Colors.TryGetValue(typeId, out var hex) ? Tokens.Pal("building." + typeId, hex) : Tokens.Pal("building.other", "#7A7A7A");

        sealed class Item
        {
            public string Id;
            public RectTransform Root;
            public Text Name;
            public RectTransform Pill;
            public string TypeId;
            public Text Level;
            public RectTransform LevelChip;
            public float LabelHeight, FullWidth, CompactWidth;
            public ProgressBar JobBar;
            public RectTransform Bubble;
            public Image BubbleBg;
            public GameObject FullMark;
        }

        readonly Dictionary<string, Item> _items = new Dictionary<string, Item>();
        readonly Dictionary<string, (RectTransform root, Image bg, Text text, CanvasGroup group)> _dragonBadges =
            new Dictionary<string, (RectTransform, Image, Text, CanvasGroup)>();
        IslandWorld _world;
        RectTransform _rect;
        float _bubbleTimer;
        readonly List<Item> _ordered = new List<Item>();
        readonly List<Rect> _labelBounds = new List<Rect>();

        public void Attach(IslandWorld world) => _world = world;

        protected override void Build() => _rect = (RectTransform)transform;

        public override void Tick()
        {
            // Bong bóng đổi chậm (H03 §1: mỗi 5 giây); khi có việc đang chạy thì cập nhật thanh mỗi giây.
            _bubbleTimer += 1f;
            if (_bubbleTimer < 5f && !AnyBusy()) return;
            _bubbleTimer = 0f;
            Refresh();
        }

        bool AnyBusy()
        {
            foreach (var j in Ctx.State.Jobs)
                if (j.TargetId != null) return true;
            return false;
        }

        /// <summary>Dựng lại toàn bộ (đổi ngôn ngữ, phóng chữ).</summary>
        public void Rebuild()
        {
            foreach (var it in _items.Values) if (it.Root != null) Destroy(it.Root.gameObject);
            _items.Clear();
            foreach (var b in _dragonBadges.Values) if (b.root != null) Destroy(b.root.gameObject);
            _dragonBadges.Clear();
            Refresh();
        }

        public override void Refresh()
        {
            if (_world == null) return;
            var vms = BuildingPresenter.Scene(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules.Buildings);
            var link = Ctx.Root.OpenPanelLink;
            string selected = link != null && link.ScreenId == "building" ? link.Arg("id") : null;
            _world.LeaderModel = Ctx.State.Account.LeaderModel ?? "m";
            _world.Sync(vms, selected);
            foreach (var vm in vms)
            {
                if (!_items.TryGetValue(vm.BuildingId, out var it))
                {
                    it = Create(vm);
                    _items[vm.BuildingId] = it;
                }
                Bind(it, vm);
            }

            var dragons = DragonPresenter.Scene(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules);
            string dragonSel = link != null && link.ScreenId == "dragon_panel" ? link.Arg("id") : null;
            if (Ctx.Campaign) _world.SyncCampaignDragons(Ctx.State, Ctx.Now, Ctx.Rules, dragons, dragonSel);
            else _world.SyncDragons(dragons, dragonSel);
            var seen = new HashSet<string>();
            foreach (var d in dragons)
            {
                seen.Add(d.DragonId);
                if (!_dragonBadges.TryGetValue(d.DragonId, out var b))
                {
                    b = CreateBadge(d.DragonId);
                    _dragonBadges[d.DragonId] = b;
                }
                b.root.gameObject.SetActive(d.BadgeText != null);
                if (d.BadgeText == null) continue;
                b.text.text = d.BadgeText;
                b.bg.color = d.Badge == DragonBadge.Done || d.Badge == DragonBadge.Evolving ? Tokens.SuccessBg : Tokens.DangerBg;
                float badgeWidth = Mathf.Max(40, b.text.preferredWidth + 16);
                b.bg.rectTransform.sizeDelta = new Vector2(badgeWidth, Ui.TextHeight(b.text, badgeWidth - 16, 16) + 8);
            }
            var gone = new List<string>();
            foreach (var k in _dragonBadges.Keys) if (!seen.Contains(k)) gone.Add(k);
            foreach (var k in gone)
            {
                Destroy(_dragonBadges[k].root.gameObject);
                _dragonBadges.Remove(k);
            }
            // Keep a stable priority: selected building, HQ, then ID.
            _ordered.Clear();
            _ordered.AddRange(_items.Values);
            _ordered.Sort((a, b) =>
            {
                int pa = a.Id == selected ? 0 : a.TypeId == "BLD_001" ? 1 : 2;
                int pb = b.Id == selected ? 0 : b.TypeId == "BLD_001" ? 1 : 2;
                return pa != pb ? pa.CompareTo(pb) : string.CompareOrdinal(a.Id, b.Id);
            });
            LateUpdate();
        }

        bool Covered(Vector3 sp) => Ctx != null && Ctx.Root != null && Ctx.Root.CoversScene(new Vector2(sp.x, sp.y));

        void LateUpdate()
        {
            if (_world == null || _world.Camera == null || _world.Camera.Cam == null || _rect == null) return;
            var cam = _world.Camera.Cam;
            bool overview = _world.Camera.Overview;
            _labelBounds.Clear();
            foreach (var it in _ordered)
            {
                var top = _world.TopOf(it.Id);
                var sp = top.HasValue ? cam.WorldToScreenPoint(top.Value) : Vector3.zero;
                // Keep the existing root/bubble visibility rule. Collision handling
                // applies only to the decorative nameplate, never its harvest action.
                bool visible = top.HasValue && sp.z > 0 && !Covered(sp);
                if (it.Root.gameObject.activeSelf != visible) it.Root.gameObject.SetActive(visible);
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, sp, null, out var local);
                it.Root.anchoredPosition = local;
                bool name = !overview && CanPlaceLabel(local, it.FullWidth, it.LabelHeight);
                float width = name ? it.FullWidth : it.CompactWidth;
                bool show = name || CanPlaceLabel(local, width, it.LabelHeight);
                it.Pill.sizeDelta = new Vector2(width, it.LabelHeight);
                if (it.Name.gameObject.activeSelf != name) it.Name.gameObject.SetActive(name);
                if (it.Pill.gameObject.activeSelf != show) it.Pill.gameObject.SetActive(show);
                if (show) _labelBounds.Add(LabelBounds(local, width, it.LabelHeight));
            }
            foreach (var kv in _dragonBadges)
            {
                if (!kv.Value.root.gameObject.activeSelf) continue;
                // The overview batch already draws a small status mark. The
                // full label would cover several neighbouring units at this zoom.
                if (overview) { kv.Value.group.alpha = 0f; continue; }
                var top = _world.DragonTop(kv.Key);
                if (!top.HasValue) continue;
                var sp = cam.WorldToScreenPoint(top.Value);
                if (sp.z <= 0) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, sp, null, out var local);
                kv.Value.root.anchoredPosition = local;
                bool covered = Covered(sp);
                kv.Value.group.alpha = covered ? 0f : 1f;
            }
        }

        static Rect LabelBounds(Vector2 at, float width, float height) =>
            new Rect(at.x - width * 0.5f - 2, at.y - 2, width + 4, height + 4);

        bool CanPlaceLabel(Vector2 at, float width, float height)
        {
            var bounds = LabelBounds(at, width, height);
            if (!_rect.rect.Contains(bounds.min) || !_rect.rect.Contains(bounds.max)) return false;
            foreach (var occupied in _labelBounds)
                if (occupied.Overlaps(bounds)) return false;
            // Check the extents, not just the building's projected anchor.
            return !Covered(RectTransformUtility.WorldToScreenPoint(null, _rect.TransformPoint(new Vector3(bounds.xMin, bounds.yMax, 0)))) &&
                   !Covered(RectTransformUtility.WorldToScreenPoint(null, _rect.TransformPoint(new Vector3(bounds.xMax, bounds.yMax, 0))));
        }

        /// <summary>
        /// Huy hiệu rồng C-21 (island.scene.dragon_icon): một trạng thái ưu tiên, chữ ngắn trên nền màu (chưa có
        /// icon art). Không nhận chạm: chạm rồng do camera bắt qua <see cref="IslandWorld.PickDragon"/>.
        /// </summary>
        (RectTransform, Image, Text, CanvasGroup) CreateBadge(string dragonId)
        {
            var root = Ui.Node("Drg_" + dragonId, _rect);
            // Own the group from creation: Unity's missing-component objects do not
            // use CLR null semantics, so GetComponent ?? AddComponent is unsafe.
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(10, 10);
            root.SetAsFirstSibling(); // nằm dưới nhãn công trình và bong bóng
            UxId.Tag(root.gameObject, "island.scene.dragon_icon");
            var bg = Ui.Image(root, "Bg", Tokens.DangerBg, 12);
            Ui.Place(bg.rectTransform, Ui.BottomCenter, Vector2.zero, new Vector2(40, 24));
            var t = Ui.Text(bg.rectTransform, "Text", "", Tokens.TypeCaption, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(t.rectTransform, 8, 8, 4, 4);
            return (root, bg, t, group);
        }

        Item Create(SceneBuildingVM vm)
        {
            var it = new Item { Id = vm.BuildingId, TypeId = vm.TypeId };
            it.Root = Ui.Node("Bld_" + vm.BuildingId, _rect);
            it.Root.anchorMin = it.Root.anchorMax = new Vector2(0.5f, 0.5f);
            it.Root.pivot = new Vector2(0.5f, 0f);
            it.Root.sizeDelta = new Vector2(10, 10);
            UxId.Tag(it.Root.gameObject, "island.scene.building");

            // Nhãn: chip cấp màu theo loại + tên trên nền tối (không nhận chạm để không che công trình).
            var pill = Ui.Image(it.Root, "Pill", Tokens.BgPanel, 11);
            it.Pill = pill.rectTransform;
            Ui.Place(pill.rectTransform, Ui.BottomCenter, Vector2.zero, new Vector2(10, 22));
            var chip = Ui.Image(pill.rectTransform, "LevelChip", ColorOf(vm.TypeId), 8);
            it.LevelChip = chip.rectTransform;
            it.Level = Ui.Text(chip.rectTransform, "Level", vm.LevelText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(it.Level.rectTransform, 4, 4, 0, 0);
            it.Name = Ui.Text(pill.rectTransform, "Name", vm.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft);

            it.JobBar = Ui.Bar(it.Root, "Job", Tokens.BrandPrimary, 5);
            Ui.Place((RectTransform)it.JobBar.transform, Ui.BottomCenter, new Vector2(0, -8), new Vector2(56, 5));

            // Bong bóng C-20: 40 dp, vùng chạm 48, nằm trên nhãn.
            it.Bubble = Ui.Node("Bubble", it.Root);
            Ui.Place(it.Bubble, Ui.BottomCenter, new Vector2(0, 24), new Vector2(48, 48));
            var hit = Ui.Image(it.Bubble, "Hit", new Color(0, 0, 0, 0), 0, raycast: true);
            Ui.Stretch(hit.rectTransform);
            it.BubbleBg = Ui.Image(it.Bubble, "Bg", Tokens.TextPrimary, 20);
            Ui.Place(it.BubbleBg.rectTransform, Ui.Center, Vector2.zero, new Vector2(40, 40));
            var shadow = it.BubbleBg.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.35f);
            shadow.effectDistance = new Vector2(0, -2);
            if (vm.BubbleResource != null)
            {
                var icon = ResourceIcon.Create(it.BubbleBg.rectTransform, vm.BubbleResource, 26);
                Ui.Place(icon, Ui.Center, Vector2.zero, new Vector2(26, 26));
            }
            var markBg = Ui.Image(it.Bubble, "FullBg", Tokens.BrandPrimary, 9);
            Ui.Place(markBg.rectTransform, Ui.TopRight, new Vector2(-2, -2), new Vector2(18, 18));
            var mark = Ui.Text(markBg.rectTransform, "Full", "!", Tokens.TypeCaption, Tokens.On(Tokens.BrandPrimary, Tokens.TextOnBrand), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            float markWidth = Mathf.Max(18, mark.preferredWidth + 6);
            markBg.rectTransform.sizeDelta = new Vector2(markWidth, Ui.TextHeight(mark, markWidth - 6, 14) + 4);
            Ui.Stretch(mark.rectTransform, 3, 3, 2, 2);
            it.FullMark = markBg.gameObject;
            UxId.Tag(it.Bubble.gameObject, "island.scene.bubble");
            var id = vm.BuildingId;
            var tap = hit.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() =>
            {
                var a = new ActionVM { Endpoint = BuildingPresenter.CollectEndpoint, TargetId = id, PendingKey = "collect:" + id };
                ActionBinder.Run(Ctx, a);
            });
            return it;
        }

        static void Bind(Item it, SceneBuildingVM vm)
        {
            it.Level.text = vm.LevelText;
            it.Name.text = vm.NameText;
            float levelWidth = Mathf.Max(22, Mathf.Ceil(it.Level.preferredWidth) + 8);
            float nameWidth = Mathf.Ceil(it.Name.preferredWidth);
            float textHeight = Mathf.Max(Ui.TextHeight(it.Level, levelWidth - 8, 16), Ui.TextHeight(it.Name, nameWidth, 16));
            it.LabelHeight = textHeight + 6;
            it.CompactWidth = 3 + levelWidth + 8;
            it.FullWidth = it.CompactWidth + 4 + nameWidth;
            Ui.Place(it.LevelChip, Ui.MiddleLeft, new Vector2(3, 0), new Vector2(levelWidth, textHeight));
            Ui.Place(it.Name.rectTransform, Ui.MiddleLeft, new Vector2(3 + levelWidth + 4, 0), new Vector2(nameWidth, textHeight));
            Ui.Place(it.Bubble, Ui.BottomCenter, new Vector2(0, it.LabelHeight + 2), new Vector2(48, 48));
            it.JobBar.gameObject.SetActive(vm.Busy);
            if (vm.Busy) it.JobBar.Set(vm.Job01);
            it.Bubble.gameObject.SetActive(vm.Bubble);
            if (!vm.Bubble) return;
            it.BubbleBg.color = vm.BubblePending ? Tokens.TextDisabled : Tokens.TextPrimary;
            // Đầy: thêm dấu, không đổi sang màu cảnh báo (D11.47).
            it.FullMark.SetActive(vm.BubbleFull);
        }
    }
}
