using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.Core.Skin;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
#if UNITY_EDITOR
    // Only sample the QA capture window. This is main-thread allocation inside
    // the named calls, separate from the full-frame Unity Profiler counters.
    public readonly struct WorldAllocationSample : System.IDisposable
    {
        public enum Part { BuildingSync, DragonSync, DragonUpdate, IslandLate, BattleRender }
        static readonly long[] Bytes = new long[5];
        static bool _active;
        readonly Part _part;
        readonly long _start;
        public WorldAllocationSample(Part part)
        {
            _part = part;
            _start = _active ? System.GC.GetAllocatedBytesForCurrentThread() : -1;
        }
        public void Dispose()
        {
            if (_start >= 0) Bytes[(int)_part] += System.GC.GetAllocatedBytesForCurrentThread() - _start;
        }
        public static void Begin()
        {
            System.Array.Clear(Bytes, 0, Bytes.Length);
            _active = true;
        }
        public static void Resume() => _active = true;
        public static void Stop() => _active = false;
        public static long Total(Part part) => Bytes[(int)part];
    }
#endif

    /// <summary>
    /// Cảnh đảo 3D giữ chỗ (L0) cho camera 2.5D UX10: biển, đảo logic 64 × 64 ô, bờ tự nhiên và lưới đặt công trình theo ngữ cảnh,
    /// công trình, rồng và người là mô hình low-poly dựng bằng code (Core/Procedural), bóng đĩa dưới chân (UX10 §3),
    /// một đèn hướng từ trên–trái. Khi có art thì thay phần dựng mô hình trong <see cref="WorldBuilding"/>/<see cref="WorldDragon"/>.
    /// </summary>
    public sealed partial class IslandWorld : MonoBehaviour
    {
        public IslandCamera Camera { get; private set; }
        public bool SceneVisible { get; private set; } = true;
        public bool OverviewActive { get; private set; }
        public int OverviewMarkerCount => _icons != null && _icons.isActiveAndEnabled ? _icons.Count : 0;
        IslandUnitIcons _icons;
        GameObject _waves;
        OrganicIslandMesh _organic;
        GroundDetails _details;
        IslandAtmosphere _atmosphere;
        public IslandAtmosphere Atmosphere => _atmosphere;

        /// <summary>Suspend only presentation while a full-screen view covers the island.
        /// State synchronization and the day/night clock stay alive.</summary>
        public void SetSceneVisible(bool visible)
        {
            if (SceneVisible == visible) return;
            SceneVisible = visible;
            if (!visible)
            {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                StopTrip();
#endif
                ClearCelebrations();
            }
            _buildingRoot.gameObject.SetActive(visible);
            if (visible) RefreshBuildingBatch();
            _dragonRoot.gameObject.SetActive(visible);
            if (Leader != null) Leader.gameObject.SetActive(visible);
            if (_waves != null) _waves.SetActive(visible);
            if (_organic != null) _organic.SetVisible(visible);
            if (_atmosphere != null) _atmosphere.SetVisible(visible);
            UpdateDetailsVisibility();
            RefreshIcons();
            if (_ghost != null) _ghost.SetActive(visible);
            UpdateGrid();
            if (Camera != null)
            {
                Camera.InputEnabled = visible;
                Camera.enabled = visible;
                if (Camera.Cam != null) Camera.Cam.enabled = visible;
            }
        }

        // The camera owns both thresholds. Only presentation switches here:
        // leave actor roots, job timers, delivery routes and picking intact.
        void SetOverview(bool overview)
        {
            OverviewActive = overview;
            _organic.SetOverview(overview);
            UpdateDetailsVisibility();
            if (overview) ClearCelebrations();
            foreach (var actor in _dragons.Values) actor.SetOverview(overview);
            foreach (var building in _buildings.Values) building.SetOverview(overview);
            if (Leader != null) Leader.SetOverview(overview);
            RefreshIcons();
        }

        void ClearCelebrations()
        {
            // Do not resume an old burst when returning to the detailed view.
            for (int i = _buildingRoot.childCount - 1; i >= 0; --i)
            {
                var child = _buildingRoot.GetChild(i);
                if (!child.TryGetComponent<Confetti>(out _)) continue;
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            for (int i = _dragonRoot.childCount - 1; i >= 0; --i)
            {
                var child = _dragonRoot.GetChild(i);
                if (!child.TryGetComponent<Hearts>(out _)) continue;
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        void RefreshIcons()
        {
            bool show = SceneVisible && OverviewActive;
            if (show && _icons == null) _icons = IslandUnitIcons.Create(this);
            if (_icons == null) return;
            if (_icons.gameObject.activeSelf != show) _icons.gameObject.SetActive(show);
            if (show) _icons.Refresh();
        }

        internal void CollectIcons(IslandUnitIcons icons)
        {
            foreach (var b in _buildings.Values)
                if (b.Busy && b.isActiveAndEnabled) icons.Builder(b.WorkerPosition);
            WorldDragon selected = null;
            foreach (var d in _dragons.Values)
            {
                if (!d.isActiveAndEnabled) continue;
                if (d.Selected) selected = d;
                else icons.Dragon(d);
            }
            if (Leader != null && Leader.isActiveAndEnabled) icons.Leader(Leader.Middle);
            if (selected != null) icons.Dragon(selected);
        }

        /// <summary>Mẫu thủ lĩnh ("m"/"f") để chọn model thật <c>model.hum.leader.*</c> khi skin có.</summary>
        public string LeaderModel = "m";
        // Restricted server snapshot uses the same terrain/model renderer without demo occupancy or actors.
        bool _authoritative;

        readonly Dictionary<string, WorldBuilding> _buildings = new Dictionary<string, WorldBuilding>();
        readonly Dictionary<string, WorldDragon> _dragons = new Dictionary<string, WorldDragon>();
        readonly List<(Vector3 stand, Vector3 look, WorldDragon dragon)> _points = new List<(Vector3, Vector3, WorldDragon)>();
        Transform _buildingRoot;
        IslandBuildingBatch _buildingBatch;
        DragonContactBatch _contacts;
        readonly HashSet<string> _seenIds = new HashSet<string>();
        readonly List<string> _removedIds = new List<string>();
        readonly List<VisualClearance> _clearance = new List<VisualClearance>();
        bool _buildingBatchDirty;
        Transform _dragonRoot;
        string _selected;
        bool _ownsCamera;

        const int NatureSeed = 20261211;

        public static IslandWorld Create(bool authoritative = false)
        {
            var go = new GameObject("IslandWorld");
            var w = go.AddComponent<IslandWorld>();
            w._authoritative = authoritative;
            w.Build();
            return w;
        }

        void Build()
        {
            int size = BuildingCatalog.IslandSize;
            float half = size / 2f;
            var center = new Vector3(half, 0, half);

            // The logical square and raycast ground remain exactly unchanged.
            var ground = new GameObject("Ground");
            ground.transform.SetParent(transform, false);
            ground.transform.localPosition = new Vector3(half, -.25f, half);
            var collider = ground.AddComponent<BoxCollider>();
            collider.size = new Vector3(size, .5f, size);

            int open = _authoritative ? 0 : BuildingCatalog.UnlockedGrid;
            _organic = OrganicIslandMesh.Create(transform, size, open, NatureSeed);
            _waves = ShoreWaves.Create(transform, _organic.Geometry).gameObject;
            // Without authoritative unlock/occupancy fields, no demo forest,
            // unlock tint or placement grid may imply server-approved cells.
            if (!_authoritative)
            {
                _gridRenderer = _organic.CreateGrid(transform, open);
                _gridMaterial = _gridRenderer.sharedMaterial;
                _organic.CreateNature(transform, NatureShapes.Scatter(size, open, NatureSeed, organicEdge: true));
            }
            // In authoritative mode the detail distribution is neutral across the
            // logical map; it conveys no ownership/unlock/occupancy information.
            _details = GroundDetails.Create(transform, size, _authoritative ? size : open, NatureSeed + 23, _organic.LandMaterial);
            _buildingRoot = new GameObject("Buildings").transform;
            _buildingRoot.SetParent(transform, false);
            _buildingBatch = new IslandBuildingBatch(_buildingRoot);
            _dragonRoot = new GameObject("Dragons").transform;
            _dragonRoot.SetParent(transform, false);

            IslandAmbience.Create(this, _organic.TreeMaterial);
            SetupCamera(center);
        }

        /// <summary>Ánh sáng theo chu kỳ ngày đêm; nối đồng hồ bằng <see cref="DayNightLight.Bind"/>.</summary>
        public DayNightLight DayNight { get; private set; }
        void SetupCamera(Vector3 center)
        {
            var cam = MainAudioListener.GetOrCreate(out _ownsCamera);
            cam.enabled = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            Camera = cam.GetComponent<IslandCamera>();
            if (Camera == null) Camera = cam.gameObject.AddComponent<IslandCamera>();
            if (cam.GetComponent<WorldResolutionScaler>() == null) cam.gameObject.AddComponent<WorldResolutionScaler>();
            // Trượt trong toàn đảo; mặc định nhìn giữa vùng đã mở ở mức vừa.
            Camera.Init(new Rect(0, 0, BuildingCatalog.IslandSize, BuildingCatalog.IslandSize), center);
            Camera.MoveTo(center, IslandCamera.MidDistance, instant: true);
            Camera.OverviewChanged += SetOverview;
            _atmosphere = IslandAtmosphere.Attach(gameObject, Camera);
            DayNight = DayNightLight.Attach(gameObject, _atmosphere);
            if (_authoritative) DayNight.enabled = false; // No simulated day/night state; use neutral preview lighting.
        }

        void OnDestroy()
        {
            HideGhost();
            HideBush();
            _buildingBatch?.Dispose();
            _contacts?.Dispose();
            // OrganicIslandMesh owns the generated grid mesh/material.
            if (Camera != null)
            {
                Camera.OverviewChanged -= SetOverview;
                if (_ownsCamera) Destroy(Camera.gameObject);
                else
                {
                    // A borrowed Main Camera must not remain disabled after teardown.
                    if (Camera.Cam != null) Camera.Cam.enabled = true;
                    Destroy(Camera);
                }
            }
            if (_atmosphere != null) _atmosphere.SetVisible(false);
        }

        // ── Công trình ───────────────────────────────────────────────────────────

        string _buildingSkin, _dragonSkin, _builtLeader;

        public void Sync(List<SceneBuildingVM> vms, string selectedId,
            IReadOnlyDictionary<string, LocalBuilderRoute> routes = null, HashSet<string> starterFlags = null)
        {
#if UNITY_EDITOR
            using var allocation = new WorldAllocationSample(WorldAllocationSample.Part.BuildingSync);
#endif
            // Đổi skin (thanh Dev) hoặc mẫu thủ lĩnh thì dựng lại để dùng model mới.
            if (_buildingSkin != Skin.Id || _builtLeader != LeaderModel)
            {
                foreach (var b in _buildings.Values) { b.gameObject.SetActive(false); Destroy(b.gameObject); }
                _buildings.Clear();
                _buildingSkin = Skin.Id;
                _builtLeader = LeaderModel;
                if (Leader != null) Destroy(Leader.gameObject);
                Leader = null;
            }
            var seen = _seenIds;
            seen.Clear();
            foreach (var vm in vms)
            {
                seen.Add(vm.BuildingId);
                if (_buildings.TryGetValue(vm.BuildingId, out var prior) &&
                    (prior.TypeId != vm.TypeId || prior.Footprint != vm.Footprint))
                { prior.gameObject.SetActive(false); Destroy(prior.gameObject); _buildings.Remove(vm.BuildingId); }
                if (!_buildings.TryGetValue(vm.BuildingId, out var wb))
                {
                    var known = BuildingShapes.TryPalette(vm.TypeId, out var wall, out var roof);
                    string key = known ? vm.TypeId : "other";
                    wb = WorldBuilding.Create(_buildingRoot, vm, WorldKit.Pal("wall." + key, wall),
                        Tokens.Pal("building." + key, roof));
                    if (OverviewActive) wb.SetOverview(true);
                    _buildings[vm.BuildingId] = wb;
                    wb.Finished += b => { if (Leader != null) Leader.Cheer(b.Center); };
                }
                LocalBuilderRoute route = null;
                if (_authoritative && vm.Busy && vm.ServerAnchor && routes != null)
                    routes.TryGetValue(vm.BuildingId, out route);
                wb.Bind(vm, vm.BuildingId == selectedId, route);
            }
            var gone = _removedIds;
            gone.Clear();
            foreach (var kv in _buildings) if (!seen.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone)
            {
                _buildings[id].gameObject.SetActive(false);
                Destroy(_buildings[id].gameObject);
                _buildings.Remove(id);
            }
            _selected = selectedId;
            RefreshBuildingBatch();
            if (_details != null) _details.Starter(starterFlags);
            RefreshGroundDetails();
            FrameBuiltAreaOnce();

            // No leader world position exists in the slice; never spawn a demo leader.
            if (_authoritative) { RefreshIcons(); return; }
            // Thủ lĩnh đi dạo quanh đảo khi đã có Nhà chính (AN06 §2.1).
            WorldBuilding hq = null;
            foreach (var b in _buildings.Values) if (b.TypeId == BuildingCatalog.Hq) { hq = b; break; }
            if (hq == null)
            {
                if (Leader != null) Destroy(Leader.gameObject);
                Leader = null;
            }
            else
            {
                if (Leader == null)
                {
                    Leader = WorldLeader.Create(transform, this, LeaderModel);
                    if (OverviewActive) Leader.SetOverview(true);
                    Leader.gameObject.SetActive(SceneVisible);
                }
                Leader.Home = hq.Front(0.6f) + new Vector3(0.8f, 0, 0);
            }
            RefreshIcons();
        }

        internal void InvalidateBuildingBatch() => _buildingBatchDirty = true;
        void RefreshBuildingBatch()
        {
            if (!SceneVisible || _buildingBatch == null) return;
            _buildingBatchDirty = false;
            _buildingBatch.Refresh(_buildings.Values);
        }
        void LateUpdate()
        {
#if UNITY_EDITOR
            using var allocation = new WorldAllocationSample(WorldAllocationSample.Part.IslandLate);
#endif
            if (_buildingBatchDirty) RefreshBuildingBatch();
            FollowVisit();
            if (SceneVisible) _contacts?.Refresh(_dragons.Values, OverviewActive);
        }

        // Implemented in DragonVisitPreview.cs; the call compiles away where that file is excluded.
        partial void FollowVisit();

        bool _framedBuiltArea;

        /// <summary>
        /// Lần đầu có công trình: đưa camera vào giữa vùng đã xây ở mức gần hơn mức vừa, để màn đảo mở ra
        /// thấy ngay nhà cửa thay vì một chấm nhỏ giữa rừng. Chỉ chạy khi camera còn ở khung mặc định
        /// (người chơi hoặc luồng khác chưa di chuyển), và không ra xa hơn mức vừa.
        /// </summary>
        void FrameBuiltAreaOnce()
        {
            if (_framedBuiltArea || _buildings.Count == 0 || Camera == null || Camera.Cam == null) return;
            _framedBuiltArea = true;
            float half = BuildingCatalog.IslandSize / 2f;
            if (Camera.IsAnimating || Mathf.Abs(Camera.Distance - IslandCamera.MidDistance) > 0.01f ||
                (Camera.Focus - Camera.Clamped(new Vector3(half, 0, half), IslandCamera.MidDistance)).sqrMagnitude > 0.01f) return;
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            foreach (var b in _buildings.Values)
            {
                float r = b.Footprint / 2f;
                minX = Mathf.Min(minX, b.Center.x - r); maxX = Mathf.Max(maxX, b.Center.x + r);
                minZ = Mathf.Min(minZ, b.Center.z - r); maxZ = Mathf.Max(maxZ, b.Center.z + r);
            }
            var center = new Vector3((minX + maxX) / 2f, 0, (minZ + maxZ) / 2f);
            // Lưới xoay 45°: bề ngang trên màn của khung chữ nhật ≈ (rộng + sâu) / √2.
            float extent = (maxX - minX + maxZ - minZ) * 0.7071f;
            float verticalPerDistance = 2f * Mathf.Tan(IslandCamera.FieldOfView * 0.5f * Mathf.Deg2Rad);
            float visiblePerDistance = verticalPerDistance * Mathf.Max(.1f, Camera.Cam.aspect);
            // Fit both axes: tall/narrow or tablet windows must not crop the
            // cluster just because its horizontal projection fits.
            float projectedHeight = extent * Mathf.Sin(IslandCamera.Pitch * Mathf.Deg2Rad) + 3f;
            float fit = Mathf.Max(extent / (IslandCamera.BuiltAreaScreenShare * visiblePerDistance),
                projectedHeight / (.68f * verticalPerDistance));
            float distance = Mathf.Clamp(fit, IslandCamera.StartDistance, IslandCamera.MidDistance);
            // Cột lối tắt và hàng nút chính nằm bên phải: lùi tâm khung sang phải một chút để cụm nhà hiện
            // hơi lệch trái giữa màn (≈ 42% bề ngang), không dồn sát HUD phải.
            var right = Quaternion.Euler(0, IslandCamera.Yaw, 0) * Vector3.right;
            center += right * (IslandCamera.HudShiftShare * distance * visiblePerDistance);
            Camera.MoveTo(center, distance, instant: true);
        }

        void RefreshGroundDetails()
        {
            if (_details == null) return;
            var clearance = _clearance;
            clearance.Clear();
            foreach (var b in _buildings.Values)
                clearance.Add(new VisualClearance(b.Center.x, b.Center.z, b.Footprint / 2f));
            _details.Refresh(clearance);
            UpdateDetailsVisibility();
        }

        /// <summary>Chi tiết trang trí chỉ hiện ở mức gần–vừa và khi không đặt công trình.</summary>
        internal bool ShowsDetail => SceneVisible && !OverviewActive && !_gridEmphasis && _ghost == null;

        void UpdateDetailsVisibility()
        {
            if (_details != null) _details.gameObject.SetActive(ShowsDetail);
        }

        internal void CollectAmbience(IslandAmbience view)
        {
            foreach (var b in _buildings.Values)
            {
                if (b.Chimney.HasValue) view.Chimney(b.Chimney.Value);
                if (b.HarvestFull) view.Harvest(b.Center, b.Footprint * .46f, b.Top.y - .6f);
            }
        }

        /// <summary>Thủ lĩnh trên đảo, null khi chưa có Nhà chính.</summary>
        public WorldLeader Leader { get; private set; }

        /// <summary>
        /// Điểm thú vị cho thủ lĩnh dạo (AN06 §2.1): trước Nhà chính, trước công trình đang xây, cạnh rồng đang rảnh.
        /// Mỗi điểm gồm chỗ đứng và chỗ nhìn. Danh sách dùng lại: chỉ đọc trước lần gọi sau.
        /// </summary>
        public List<(Vector3 stand, Vector3 look, WorldDragon dragon)> PointsOfInterest()
        {
            var list = _points;
            list.Clear();
            foreach (var b in _buildings.Values)
            {
                if (b.TypeId == BuildingCatalog.Hq) list.Add((b.Front(0.6f) + new Vector3(0.8f, 0, 0), b.Center, null));
                else if (b.Busy) list.Add((b.Front(0.7f) + new Vector3(0.6f, 0, 0), b.Center, null));
            }
            foreach (var d in _dragons.Values)
                if (!d.Working) list.Add((d.PetSpot(), d.transform.localPosition, d));
            return list;
        }

        /// <summary>Thủ lĩnh dưới điểm chạm (bán kính 24 dp quanh thân, như rồng).</summary>
        public bool PickLeader(Vector2 screen)
        {
            if (Leader == null || Camera == null || Camera.Cam == null) return false;
            float radius = 24f * Dravio.Core.ScreenFit.PixelsPerUnit(Screen.width, Screen.height, 768f, 432f);
            var sp = Camera.Cam.WorldToScreenPoint(Leader.Middle);
            return sp.z > 0 && ((Vector2)sp - screen).sqrMagnitude <= radius * radius;
        }

        /// <summary>Điểm trên nóc công trình (để neo bong bóng, nhãn), null nếu không có.</summary>
        public Vector3? TopOf(string buildingId) =>
            _buildings.TryGetValue(buildingId, out var wb) ? wb.Top : (Vector3?)null;

        /// <summary>Công trình dưới điểm chạm; null nếu chạm nền.</summary>
        public string Pick(Vector2 screen)
        {
            var ray = Camera.Cam.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out var hit, 1000f)) return null;
            var wb = hit.collider.GetComponentInParent<WorldBuilding>();
            return wb != null ? wb.Id : null;
        }

        // ── Rồng ─────────────────────────────────────────────────────────────────

        public void SyncDragons(List<SceneDragonVM> vms, string selectedId)
        {
#if UNITY_EDITOR
            using var allocation = new WorldAllocationSample(WorldAllocationSample.Part.DragonSync);
#endif
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_authoritative) _visitModels = vms;
#endif
            if (_dragonSkin != Skin.Id)
            {
                foreach (var d in _dragons.Values) { d.gameObject.SetActive(false); Destroy(d.gameObject); }
                _dragons.Clear();
                _dragonSkin = Skin.Id;
            }
            var seen = _seenIds;
            seen.Clear();
            foreach (var vm in vms)
            {
                seen.Add(vm.DragonId);
                if (!_dragons.TryGetValue(vm.DragonId, out var wd) || !wd.MatchesAppearance(vm))
                {
                    if (wd != null) { wd.gameObject.SetActive(false); Destroy(wd.gameObject); }
                    wd = WorldDragon.Create(_dragonRoot, vm);
                    if (_contacts == null) _contacts = new DragonContactBatch(_dragonRoot);
                    wd.BatchContact();
                    if (OverviewActive) wd.SetOverview(true);
                    _dragons[vm.DragonId] = wd;
                }
                wd.Bind(vm, vm.DragonId == selectedId);
            }
            var gone = _removedIds;
            gone.Clear();
            foreach (var kv in _dragons) if (!seen.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone)
            {
                _dragons[id].gameObject.SetActive(false);
                Destroy(_dragons[id].gameObject);
                _dragons.Remove(id);
            }
            RefreshIcons();
        }

        /// <summary>
        /// Phản hồi sau khi máy chủ xác nhận cho ăn (GAME_FEEL_SPECS §3): rồng vui một lúc và tim bay trên đầu.
        /// Không đổi chỉ số; rồng đang làm việc hay đang ngủ chỉ có tim.
        /// </summary>
        public bool Fed(string dragonId)
        {
            if (!SceneVisible || !_dragons.TryGetValue(dragonId, out var wd) || wd == null) return false;
            wd.Fed(Fed_HappySeconds);
            return !OverviewActive && Hearts.Burst(_dragonRoot, _dragonRoot.InverseTransformPoint(wd.Top)) != null;
        }

        public const float Fed_HappySeconds = 2.2f;

        const float GreetSeconds = 1.1f, GreetGap = 1.2f;
        float _nextGreet;

        /// <summary>
        /// Người chơi chạm vào rồng: rồng nhún vui, nghiêng đầu nhìn camera và một trái tim nhỏ bay lên. Rồng đói thì xin ăn,
        /// rồng ngủ hoặc đang làm việc chỉ có tim. Không gửi lệnh và không đổi chỉ số.
        /// </summary>
        public void Greet(string dragonId)
        {
            if (DisplaySettings.ReducedMotion || !SceneVisible || OverviewActive || Time.unscaledTime < _nextGreet ||
                dragonId == null || !_dragons.TryGetValue(dragonId, out var wd) || wd == null || !wd.isActiveAndEnabled) return;
            _nextGreet = Time.unscaledTime + GreetGap;
            var forward = Quaternion.Euler(0, IslandCamera.Yaw, 0) * Vector3.forward;
            if (!wd.Happy) wd.Petted(wd.transform.localPosition - forward, GreetSeconds);
            if (!wd.Hungry) Hearts.Burst(_dragonRoot, _dragonRoot.InverseTransformPoint(wd.Top), 1);
        }

#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        // Called only for the inline receipt animation. This is a gesture,
        // never a feed, work assignment, or source of harvest rewards.
        public void ReactToHarvest(string buildingId, IReadOnlyList<SceneDragonVM> actors)
        {
            if (!_authoritative || !SceneVisible || DisplaySettings.ReducedMotion || TripActive ||
                Dravio.UI.Kit.NightBorder.Level > .6f || Camera == null || Camera.Cam == null ||
                actors == null || string.IsNullOrEmpty(buildingId)) return;
            if (!_buildings.TryGetValue(buildingId, out var building) || building == null || !building.isActiveAndEnabled) return;
            var pick = new LocalHarvestObserver();
            foreach (var model in actors)
            {
                if (model?.DragonId == null || !_dragons.TryGetValue(model.DragonId, out var actor) ||
                    actor == null || !actor.CanWatchHarvest) continue;
                var screen = Camera.Cam.WorldToScreenPoint(actor.Middle);
                if (screen.z <= 0 || !Screen.safeArea.Contains(screen)) continue;
                var delta = building.Center - actor.transform.localPosition;
                pick.Consider(model, delta.x, delta.z);
            }
            if (pick.DragonId != null) _dragons[pick.DragonId].WatchHarvest(building.Center);
        }
#endif

        // Read the actor once per frame. Top follows the walking root, never
        // the bobbing model, and the animation owns all gesture lifetimes.
        public IslandDragonMood ReadDragonMood(SceneDragonVM model, out Vector3 top)
        {
            top = default;
            if (!_authoritative || !SceneVisible || OverviewActive || model?.DragonId == null) return IslandDragonMood.None;
            if (!_dragons.TryGetValue(model.DragonId, out var actor)) return IslandDragonMood.None;
            if (actor == null || !actor.isActiveAndEnabled || actor.Working) return IslandDragonMood.None;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (actor.IsCourier) return IslandDragonMood.None;
#endif
            top = actor.Top;
            return IslandDragonMoods.Resolve(model, Dravio.UI.Kit.NightBorder.Level > 0.6f,
                actor.Eating, actor.Happy, actor.Playing, DisplaySettings.ReducedMotion);
        }

        /// <summary>Điểm trên đầu rồng để neo huy hiệu C-21.</summary>
        public Vector3? DragonTop(string dragonId) =>
            _dragons.TryGetValue(dragonId, out var wd) ? wd.Top : (Vector3?)null;

        /// <summary>
        /// Rồng gần điểm chạm nhất trong bán kính 24 dp quanh thân trên màn hình (vùng chạm ≥ 48 dp, UX08 C1,
        /// island.scene.dragon). Rồng nhỏ nên đo trên màn hình thay vì tia chạm collider.
        /// </summary>
        public string PickDragon(Vector2 screen)
        {
            if (Camera == null || Camera.Cam == null) return null;
            float radius = 24f * Dravio.Core.ScreenFit.PixelsPerUnit(Screen.width, Screen.height, 768f, 432f);
            string best = null;
            float bestD = radius * radius;
            foreach (var kv in _dragons)
            {
                var sp = Camera.Cam.WorldToScreenPoint(kv.Value.Middle);
                if (sp.z <= 0) continue;
                float d = ((Vector2)sp - screen).sqrMagnitude;
                if (d <= bestD) { bestD = d; best = kv.Key; }
            }
            return best;
        }

        /// <summary>Vị trí màn hình của thân rồng (kiểm thử và neo UI).</summary>
        public Vector2? DragonScreen(string dragonId)
        {
            if (!_dragons.TryGetValue(dragonId, out var wd)) return null;
            var sp = Camera.Cam.WorldToScreenPoint(wd.Middle);
            return sp.z > 0 ? (Vector2)sp : (Vector2?)null;
        }

        /// <summary>Đưa rồng vào khoảng 1/4 trên tâm màn ở mức gần–vừa khi mở panel rồng.</summary>
        public void FocusDragon(string dragonId)
        {
            if (!_dragons.TryGetValue(dragonId, out var wd)) return;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            // Tapping the delivery card after panning explicitly resumes follow.
            if (CourierActive && wd == _visitor)
            {
                if (_visitCameraGesture != Camera.ManualViewChange)
                {
                    _visitReturnFocus = Camera.Focus;
                    _visitReturnDistance = Camera.Distance;
                    _visitCameraGesture = Camera.ManualViewChange;
                }
                FrameVisit();
                return;
            }
#endif
            float d = Mathf.Min(Camera.Distance, IslandCamera.MidDistance);
            var forward = Quaternion.Euler(0, IslandCamera.Yaw, 0) * Vector3.forward;
            if (_authoritative)
            {
                if (!DisplaySettings.ReducedMotion && !wd.Happy)
                    wd.Petted(wd.transform.localPosition - forward, 0.65f);
                FocusBesidePanel(wd.transform.localPosition, Mathf.Min(d, 32f));
                return;
            }
            Camera.MoveTo(wd.Home - forward * (0.12f * d), d);
        }

        // ── Bóng công trình khi đặt (place.ghost) ─────────────────────────────

        GameObject _ghost;
        GameObject _ghostPlate;
        Material _ghostMat, _plateMat;
        int _ghostFootprint;
        string _ghostType;
        float _ghostHeight;
        Renderer _gridRenderer;
        Material _gridMaterial;
        bool _gridEmphasis;

        /// <summary>Hiện khối bán trong suốt tại ô (x, y): lục khi hợp lệ, đỏ khi không (UX08 B7).</summary>
        public void ShowGhost(int footprint, int x, int y, int rotation, bool valid, float height, string typeId = null, Color? previewTint = null)
        {
            if (_ghost == null || _ghostFootprint != footprint || _ghostType != typeId)
            {
                HideGhost();
                _ghostFootprint = footprint;
                _ghostType = typeId;
                _ghost = new GameObject("Ghost");
                _ghost.transform.SetParent(transform, false);
                _plateMat = null;
                var plate = WorldKit.Flat("Plate", _ghost.transform, new Vector3(0, 0.04f, 0), footprint, Color.white,
                    _authoritative ? WorldKit.PlacementTexture() : WorldKit.RingTexture());
                _ghostPlate = plate;
                _ghostMat = WorldKit.TransparentMaterial(Color.white);
                // Use the same cached procedural geometry as the placed
                // building, with a single validity tint across its submeshes.
                // Preview is decorative and never participates in raycasts.
                if (!string.IsNullOrEmpty(typeId))
                {
                    var model = MeshKit.Spawn("Body", _ghost.transform, "bld:" + typeId + ":" + footprint + ":1",
                        () => BuildingShapes.Build(typeId, footprint, 1), _ => Color.white);
                    model.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                    var mesh = model.GetComponent<MeshFilter>().sharedMesh;
                    var mats = new Material[mesh.subMeshCount];
                    for (int i = 0; i < mats.Length; i++) mats[i] = _ghostMat;
                    model.sharedMaterials = mats;
                    _ghostHeight = mesh.bounds.max.y;
                }
                else if (_authoritative) _ghostHeight = 0f; // Anchor ring only when no model is available.
                else
                {
                    var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    body.name = "Body";
                    var collider = body.GetComponent<Collider>();
                    if (collider != null) { collider.enabled = false; Destroy(collider); }
                    body.transform.SetParent(_ghost.transform, false);
                    body.transform.localScale = new Vector3(footprint - 0.5f, height, footprint - 0.5f);
                    body.transform.localPosition = new Vector3(0, height / 2f, 0);
                    body.GetComponent<Renderer>().sharedMaterial = _ghostMat;
                    _ghostHeight = height;
                }
                _plateMat = plate.GetComponent<Renderer>().sharedMaterial;
            }
            // Both routes supply the lower-left cell. Models pivot at the centre.
            _ghost.transform.localPosition = new Vector3(x + footprint / 2f, 0, y + footprint / 2f);
            _ghost.transform.localRotation = Quaternion.Euler(0, rotation, 0);
            var c = _authoritative ? (previewTint ?? new Color(0.42f, 0.82f, 1f))
                : valid ? WorldKit.Pal("place_ok", "#6FD39A") : WorldKit.Pal("place_bad", "#FF8A73");
            _ghostMat.color = new Color(c.r, c.g, c.b, 0.55f);
            _plateMat.color = new Color(c.r, c.g, c.b, 0.95f);
            _ghost.SetActive(SceneVisible);
            UpdateGrid();
            UpdateDetailsVisibility();
        }

        public void HideGhost()
        {
            if (_ghost != null)
            {
                _ghost.SetActive(false);
                Destroy(_ghost);
            }
            if (_ghostMat != null) Destroy(_ghostMat);
            if (_plateMat != null) Destroy(_plateMat);
            _ghost = null;
            _ghostPlate = null;
            _ghostMat = _plateMat = null;
            UpdateGrid();
            UpdateDetailsVisibility();
        }

        public Vector3? GhostTop => _ghost != null ? _ghost.transform.position + Vector3.up * (_ghostHeight + 0.5f) : (Vector3?)null;

        /// <summary>Contextual grid: only visible around the current placement ghost.</summary>
        public void SetGridEmphasis(bool on)
        {
            _gridEmphasis = on;
            UpdateGrid();
            UpdateDetailsVisibility();
        }

        void UpdateGrid()
        {
            if (_gridMaterial == null || _gridRenderer == null) return;
            bool visible = SceneVisible && _gridEmphasis && _ghost != null && !_authoritative;
            _gridRenderer.enabled = visible;
            if (!visible) return;
            var p = _ghost.transform.localPosition;
            _gridMaterial.SetVector("_Center", new Vector4(p.x, p.z, 0, 0));
            _gridMaterial.SetFloat("_Radius", IslandVisualGeometry.GridRadius(_ghostFootprint));
        }

        /// <summary>Tâm chân công trình (neo lỗ sáng hướng dẫn), null nếu không có.</summary>
        public Vector3? CenterOf(string buildingId) =>
            _buildings.TryGetValue(buildingId, out var wb) ? wb.Center : (Vector3?)null;

        /// <summary>Đưa một điểm vào giữa khung ở mức vừa.</summary>
        public void FocusPoint(Vector3 point)
        {
            float distance = Mathf.Min(Camera.Distance, IslandCamera.MidDistance);
            if (_authoritative) FocusBesidePanel(point, distance);
            else Camera.MoveTo(point, distance);
        }

        void FocusBesidePanel(Vector3 point, float distance)
        {
            // Aim at ~66% of screen width so the left-hand panel leaves the target visible.
            var right = Quaternion.Euler(0, IslandCamera.Yaw, 0) * Vector3.right;
            float width = 2f * distance * Mathf.Tan(IslandCamera.FieldOfView * Mathf.Deg2Rad / 2) * Camera.Cam.aspect;
            Camera.MoveTo(point - right * (width * .16f), distance, instant: DisplaySettings.ReducedMotion);
        }

        GameObject _bush;
        Material _bushGlow;

        void HideBush()
        {
            if (_bush != null)
            {
                _bush.SetActive(false);
                Destroy(_bush);
            }
            if (_bushGlow != null) Destroy(_bushGlow);
            _bush = null;
            _bushGlow = null;
        }

        /// <summary>Bụi cây phát sáng có trứng ở bước "Tìm trứng" (giữ chỗ, chưa có art); null = ẩn.</summary>
        public void SetBush((int X, int Y)? cell)
        {
            if (cell == null)
            {
                HideBush();
                return;
            }
            var pos = new Vector3(cell.Value.X + 0.5f, 0, cell.Value.Y + 0.5f);
            if (_bush != null && _bush.transform.localPosition == pos) return;
            HideBush();
            _bush = new GameObject("TutorialBush");
            _bush.transform.SetParent(transform, false);
            _bush.transform.localPosition = pos;
            var glow = WorldKit.Flat("Glow", _bush.transform, new Vector3(0, 0.03f, 0), 3.2f,
                WorldKit.Pal("glow", "#F2C94C", 0.36f), WorldKit.SoftDisc());
            _bushGlow = glow.GetComponent<Renderer>().sharedMaterial;
            MeshKit.Spawn("Leaves", _bush.transform, "tutorial:egg-bush-v2", () =>
            {
                var m = new ProcMesh();
                m.Ellipsoid("bush", new V3(0, 0.48f, 0.20f), new V3(0.78f, 0.52f, 0.66f), 7, 4);
                m.Ellipsoid("leaf", new V3(-0.52f, 0.30f, 0.12f), new V3(0.45f, 0.34f, 0.47f), 6, 3, 20);
                m.Ellipsoid("leaf2", new V3(0.48f, 0.36f, -0.12f), new V3(0.47f, 0.39f, 0.40f), 6, 3, 40);
                m.Ellipsoid("leaf", new V3(0.12f, 0.66f, 0.23f), new V3(0.52f, 0.40f, 0.49f), 7, 3, 15);
                // Place the egg on the camera-facing side, not hidden behind leaves.
                m.Ellipsoid("egg", new V3(-0.44f, 0.31f, -0.65f), new V3(0.27f, 0.34f, 0.27f), 8, 4, 12);
                m.Ellipsoid("straw", new V3(-0.44f, 0.06f, -0.65f), new V3(0.43f, 0.08f, 0.39f), 8, 2);
                return m;
            }, key => key == "egg" ? WorldKit.Pal("egg", "#F4F1E8") :
                key == "straw" ? WorldKit.Pal("mat.straw", "#E3C26B") : MeshKit.Nature(key), islandShadow: true);
        }

        /// <summary>Đưa một công trình vào giữa khung ở mức vừa (khi mở panel từ ô thợ hoặc todo).</summary>
        public void Focus(string buildingId)
        {
            if (!_buildings.TryGetValue(buildingId, out var wb)) return;
            float d = Mathf.Min(Camera.Distance, IslandCamera.MidDistance);
            // Panel K2 che 45% dưới màn: đặt công trình ở khoảng 1/4 trên tâm màn bằng cách kéo điểm nhìn về phía camera.
            var forward = Quaternion.Euler(0, IslandCamera.Yaw, 0) * Vector3.forward;
            Camera.MoveTo(wb.Center - forward * (0.12f * d), d);
        }
    }

    /// <summary>
    /// Một công trình: model thật của skin (<c>model.building.&lt;loại&gt;</c>) nếu đã duyệt, không thì mô hình low-poly theo loại
    /// và cấp (<see cref="BuildingShapes"/>); mặt chính quay về phía camera,
    /// bóng đĩa, giàn giáo và thợ xây khi đang nâng, thủ lĩnh đứng trước Nhà chính, tấm chọn vàng.
    /// </summary>
    public sealed class WorldBuilding : MonoBehaviour
    {
        public string Id { get; private set; }
        public Vector3 Center { get; private set; }
        public Vector3 Top => Center + Vector3.up * (_top + 0.6f);

        string _type;
        int _footprint;
        float _top = 1.5f;
        Transform _model;
        MeshRenderer _procModel, _staticContact;
        IslandWorld _world;
        // Pop animation remains independent until its original pose is restored.
        internal MeshRenderer StaticBatchModel => _pop <= 0 ? _procModel : null;
        internal MeshRenderer StaticContact => _staticContact;
        ModelView _builderModel;
        BoxCollider _hit;
        GameObject _scaffold;
        Transform _builder, _builderShadow;
        Vector3 _workSpot, _shadowSpot, _shadowSize;
        Quaternion _workFacing;
        BuilderRig _rig;
        LocalBuilderRoute _route;
        float _walkTime;
        bool _walking;
        public bool BuilderWalking => _walking;
        internal Vector3 WorkerPosition => _builder.position + Vector3.up * .45f;
        bool _overview;

        internal void SetOverview(bool overview)
        {
            _overview = overview;
            _builder.gameObject.SetActive(!overview);
            _builderShadow.gameObject.SetActive(!overview);
        }
        GameObject _select;
        Color _wall, _roof;
        int _level = -1;
        bool _selected;
        float _phase;

        /// <summary>Mặt chính (+z của mô hình) quay về −z thế giới: camera nhìn từ góc −x −z (yaw 45°) thấy mặt tiền và hông trái.</summary>
        static readonly Quaternion Facing = Quaternion.Euler(0, 180f, 0);
        static readonly Quaternion FaceCamera = Quaternion.Euler(0, IslandCamera.Yaw + 180f, 0);

        public string TypeId => _type;
        public int Footprint => _footprint;
        public bool Busy { get; private set; }
        /// <summary>Kho đệm đã đầy và chưa có lệnh thu hoạch đang chờ.</summary>
        public bool HarvestFull { get; private set; }
        V3? _chimney;
        /// <summary>Miệng ống khói trong thế giới; null khi công trình không có ống khói dựng bằng code.</summary>
        public Vector3? Chimney => _chimney.HasValue
            ? transform.TransformPoint(Facing * new Vector3(_chimney.Value.X, _chimney.Value.Y, _chimney.Value.Z)) : (Vector3?)null;

        /// <summary>Điểm đứng trước mặt tiền (phía −z, hướng camera) cách mép chân <paramref name="gap"/> m.</summary>
        public Vector3 Front(float gap) => Center + new Vector3(0, 0, -(_footprint / 2f + gap));

        public static WorldBuilding Create(Transform parent, SceneBuildingVM vm, Color wall, Color roof)
        {
            var go = new GameObject("Bld_" + vm.BuildingId);
            go.transform.SetParent(parent, false);
            var wb = go.AddComponent<WorldBuilding>();
            wb._world = parent.GetComponentInParent<IslandWorld>();
            wb.Id = vm.BuildingId;
            wb._type = vm.TypeId;
            wb._footprint = vm.Footprint;
            wb._wall = wall;
            wb._roof = roof;
            wb._phase = (vm.BuildingId.GetHashCode() & 0xFF) / 40f;
            float f = vm.Footprint;
            wb.Center = new Vector3(vm.X + f / 2f, 0, vm.Y + f / 2f);
            go.transform.localPosition = wb.Center;

            // Bóng đĩa rộng hơn chân một chút, lệch theo hướng nắng.
            wb._staticContact = WorldKit.ContactShadow(go.transform, new Vector2(0.30f, -0.30f), new Vector2(f * 1.35f, f * 1.2f)).GetComponent<MeshRenderer>();
            wb._select = WorldKit.BuildingSelection(go.transform, f + 0.6f);

            // Collider cả khối theo chân công trình để chạm dễ (≥ 48 dp ở zoom xa), không theo từng mảnh mô hình.
            wb._hit = go.AddComponent<BoxCollider>();

            float e = (f - 0.5f) / 2f + 0.25f;
            wb._scaffold = new GameObject("Scaffold");
            wb._scaffold.transform.SetParent(go.transform, false);
            var pole = WorldKit.Pal("pole", "#F2C94C");
            foreach (var (x, z) in new[] { (-e, -e), (e, -e), (-e, e), (e, e) })
            {
                var p = WorldKit.Box("Pole", wb._scaffold.transform, Vector3.zero, new Vector3(0.12f, 1, 0.12f), pole);
                IslandAtmosphere.Caster(p.GetComponent<Renderer>(), true);
                p.transform.localPosition = new Vector3(x, 0, z);
                Object.Destroy(p.GetComponent<Collider>());
            }
            var skin = Skin.Model("model.hum.builder");
            if (vm.ServerAnchor && skin == null)
            {
                // Build the articulated fallback only once work actually starts.
                wb._builder = new GameObject("Builder").transform;
                wb._builder.SetParent(wb._scaffold.transform, false);
            }
            else wb._builderModel = Person(wb._scaffold.transform, "Builder", skin, "hum:builder", CharacterShapes.Builder, true, "hammer", out wb._builder);
            wb._builder.localPosition = new Vector3(-e + 0.35f, 0, -e - 0.05f);
            wb._builder.localRotation = FaceCamera;
            var builderShadow = WorldKit.ContactShadow(wb._scaffold.transform, new Vector2(-e + .35f, -e - .05f), new Vector2(.7f, .85f));
            builderShadow.name = "BuilderShadow";
            wb._workSpot = wb._builder.localPosition;
            wb._workFacing = FaceCamera;
            wb._builderShadow = builderShadow.transform;
            wb._shadowSpot = wb._builderShadow.localPosition;
            wb._shadowSize = wb._builderShadow.localScale;
            return wb;
        }

        /// <summary>Người (thợ xây, thủ lĩnh): model skin đã duyệt và phát clip, không thì người chibi dựng bằng code.</summary>
        internal static ModelView Person(Transform parent, string name, SkinModel model, string cacheKey, System.Func<ProcMesh> build, bool builder, string clip, out Transform t)
        {
            ModelView view = null;
            if (model != null)
            {
                view = ModelView.Spawn(model, parent, name, ModelFit.Height, SkinCatalog.Get(model.Slot).SizeM, islandShadow: parent.GetComponentInParent<IslandWorld>() != null);
                view.Play(clip);
                t = view.transform;
            }
            else t = MeshKit.Spawn(name, parent, cacheKey, build, k => MeshKit.Human(k, builder), islandShadow: parent.GetComponentInParent<IslandWorld>() != null).transform;
            return view;
        }

        void Rebuild(int level)
        {
            _level = level;
            if (_model != null) { _model.gameObject.SetActive(false); Destroy(_model.gameObject); }
            _procModel = null;
            _chimney = null;
            int lv = Mathf.Clamp(level, 1, 12);
            string type = _type;
            int fp = _footprint;
            var skin = Skin.Model("model.building." + type);
            if (skin != null)
            {
                var view = ModelView.Spawn(skin, transform, "Model", ModelFit.Footprint, fp - 0.5f, islandShadow: true);
                _model = view.transform;
                _top = view.Height;
            }
            else
            {
                _procModel = MeshKit.Spawn("Model", transform, "bld:" + type + ":" + fp + ":" + lv, () => BuildingShapes.Build(type, fp, lv), Tint, islandShadow: true);
                _model = _procModel.transform;
                _top = _procModel.GetComponent<MeshFilter>().sharedMesh.bounds.max.y;
                if (type == BuildingCatalog.Hq) _chimney = BuildingShapes.HallChimney(fp, lv);
            }
            _model.localRotation = Facing;
            float inner = _footprint - 0.5f;
            _hit.size = new Vector3(inner, _top, inner);
            _hit.center = new Vector3(0, _top / 2f, 0);
            foreach (Transform pole in _scaffold.transform)
            {
                if (pole.name != "Pole") continue;
                pole.localScale = new Vector3(0.12f, _top + 0.4f, 0.12f);
                pole.localPosition = new Vector3(pole.localPosition.x, (_top + 0.4f) / 2f, pole.localPosition.z);
            }
        }

        Color Tint(string key)
        {
            var c = MeshKit.Building(key, _wall, _roof);
            return _selected ? MeshKit.Highlight(c) : c;
        }

        public void Bind(SceneBuildingVM vm, bool selected, LocalBuilderRoute route = null)
        {
            int level = int.TryParse(vm.LevelText, out var l) ? l : 1;
            bool repaint = selected != _selected;
            _selected = selected;
            bool levelUp = _level > 0 && level > _level;
            if (level != _level || _model == null) Rebuild(level);
            if (vm.ServerAnchor)
            {
                Center = new Vector3(vm.X + vm.Footprint / 2f, 0, vm.Y + vm.Footprint / 2f);
                transform.localPosition = Center;
                // Relative to existing model-facing convention; presentation only.
                transform.localRotation = Quaternion.Euler(0, vm.ServerRotation, 0);
            }
            if (levelUp) Celebrate();
            else if (repaint && _procModel != null) MeshKit.Paint(_procModel, Tint);
            if (Busy != vm.Busy || (_route == null ? route != null : !_route.SameWalk(route)))
            {
                _route = route;
                if (vm.ServerAnchor && vm.Busy)
                {
                    if (_builderModel == null && _rig == null) _rig = new BuilderRig(_builder);
                    // Without a confirmed path keep the worker at this scaffold.
                    _workSpot = route == null
                        ? new Vector3(-_footprint * .5f + .35f, 0, -_footprint * .5f + .05f)
                        : LocalPoint(route.Destination);
                    _shadowSpot = _workSpot + Vector3.up * _shadowSpot.y;
                    _workFacing = Quaternion.LookRotation(-_workSpot);
                }
                ResetBuilderPose();
                if (vm.Busy && route?.Depart == true && gameObject.activeInHierarchy && !DisplaySettings.ReducedMotion &&
                    (_builderModel == null || !_builderModel.HasClips ||
                        (_builderModel.Play("hammer") && (_builderModel.Play("carry") || _builderModel.Play("walk")))))
                {
                    _walking = true;
                    Walk(0);
                }
            }
            _scaffold.SetActive(vm.Busy);
            Busy = vm.Busy;
            HarvestFull = vm.BubbleFull && !vm.BubblePending;
            _select.SetActive(selected);
        }

        /// <summary>Công trình vừa lên cấp (AN06 §3: build_finish): nảy mô hình, pháo giấy, thủ lĩnh gần đó reo mừng.</summary>
        public event System.Action<WorldBuilding> Finished;
        float _pop;

        void Celebrate()
        {
            if (!gameObject.activeInHierarchy) return;
            _pop = 0.6f;
            if (!_overview && !DisplaySettings.ReducedMotion) Confetti.Burst(transform.parent, Center + Vector3.up * (_top * 0.8f), 28);
            Finished?.Invoke(this);
        }

        void Update()
        {
            if (Dravio.Core.SimulationGate.Frozen) return;
            if (_pop > 0 && _model != null)
            {
                _pop -= Time.deltaTime;
                float k = DisplaySettings.ReducedMotion ? 0 : Mathf.Sin(Mathf.Clamp01(1f - _pop / 0.6f) * Mathf.PI) * 0.12f;
                _model.localScale = new Vector3(1f - k * 0.4f, 1f + k, 1f - k * 0.4f);
                if (_pop <= 0)
                {
                    _model.localScale = Vector3.one;
                    _world?.InvalidateBuildingBatch();
                }
            }
            if (!_scaffold.activeSelf) return;
            if (DisplaySettings.ReducedMotion) { ResetBuilderPose(); return; }
            if (_walking)
            {
                _walkTime += Time.deltaTime;
                if (_walkTime < _route.Seconds) { Walk(_walkTime); return; }
                ResetBuilderPose();
            }
            if (_overview) return;
            if (_rig != null) { _rig.Hammer(Mathf.Repeat(Time.time + _phase, 1f)); return; }
            if (_builderModel != null && _builderModel.HasClips) return;
            // A small lean and rebound suggest a hammer stroke in the static mesh.
            float cycle = (Mathf.Sin(Time.time * 5f + _phase) + 1f) * 0.5f;
            float y = 0.05f * cycle;
            _builder.localPosition = new Vector3(_builder.localPosition.x, y, _builder.localPosition.z);
            _builder.localRotation = _workFacing * Quaternion.Euler(12f * (1f - cycle), 0, 0);
        }

        // Route coordinates are in island space. The scaffold is a child of a
        // translated and potentially rotated building.
        Vector3 LocalPoint(V3 p) => Quaternion.Inverse(transform.localRotation) *
            (new Vector3(p.X, 0, p.Z) - Center);

        void Walk(float elapsed)
        {
            float scale = _route.Sample(elapsed, out var p, out var forward);
            var foot = LocalPoint(p);
            var facing = Quaternion.Inverse(transform.localRotation) *
                Quaternion.LookRotation(new Vector3(forward.X, 0, forward.Z));
            float lift = _rig != null ? .03f * Mathf.Abs(Mathf.Sin(elapsed * (2 * Mathf.PI / .8f))) : 0;
            _builder.localPosition = foot + Vector3.up * lift;
            _builder.localScale = Vector3.one * scale;
            _builderShadow.localPosition = foot + Vector3.up * _shadowSpot.y;
            _builderShadow.localScale = _shadowSize * scale;
            _builder.localRotation = Quaternion.Slerp(facing, _workFacing,
                Mathf.InverseLerp(.22f, 0, _route.Seconds - elapsed));
            if (!_overview) _rig?.Walk(elapsed);
        }

        void OnDisable()
        {
            // Don't leave a partly scaled upgrade pose in the suspended scene.
            if (_pop > 0 && _model != null)
            {
                _model.localScale = Vector3.one;
                _world?.InvalidateBuildingBatch();
            }
            _pop = 0;
            ResetBuilderPose();
        }

        void ResetBuilderPose()
        {
            if (_builder == null) return;
            if (_walking) _builderModel?.Play("hammer");
            _walking = false;
            _walkTime = 0;
            _rig?.Reset();
            _builder.localPosition = _workSpot;
            _builder.localScale = Vector3.one;
            if (_builderShadow != null)
            {
                _builderShadow.localPosition = _shadowSpot;
                _builderShadow.localScale = _shadowSize;
            }
            _builder.localRotation = _workFacing;
        }
    }
}

namespace Dravio.UI.World
{
    /// <summary>
    /// Rồng: model thật của skin (<c>model.dragon.&lt;họ&gt;</c>, phát clip idle/work) nếu đã duyệt, không thì rồng low-poly
    /// theo họ (<see cref="DragonShapes"/>, dáng AN01) và tuổi, màu theo nguyên tố chính; bóng đĩa, vòng chọn.
    /// Nghỉ thì nhún chậm, vỗ cánh nhẹ và vẫy đuôi; đang làm việc thì nhanh hơn; giảm chuyển động thì đứng yên.
    /// </summary>
    public sealed partial class WorldDragon : MonoBehaviour
    {
        public Vector3 Home { get; private set; }
        public bool Working => _working;
        public Vector3 Middle => transform.position + Vector3.up * (_middleY * _scale);
        public Vector3 Top => transform.position + Vector3.up * (_headY * _scale + 0.35f);

        /// <summary>Bán kính đi dạo quanh chỗ nghỉ (m); rồng có việc thì đứng tại chỗ làm.</summary>
        public const float WanderRadius = 1.2f;
        const float WalkSpeed = 0.55f;

        System.Random _rng;
        Vector3 _target;
        float _wait;
        bool _placed, _moving;

        static readonly Dictionary<string, DragonModel> Shapes = new Dictionary<string, DragonModel>();

        float _middleY, _headY, _headZ, _sleep, _hold, _happy;
        const float EatSeconds = 0.8f, BegSeconds = 1.6f, PlaySeconds = 1.5f;
        DragonIdleStyle _style;
        float _eat, _beg, _play, _playIn;
        float _motionPhase, _poseHop, _poseTail, _poseWing, _poseBreath;
        float _poseDt;
        double _poseNext;
        public bool Moving => _moving;
        public bool Eating => _eat > 0;
        internal bool Hungry => _style == DragonIdleStyle.Hungry;
        public bool Playing => _play > 0;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        public bool Happy => (_happy > 0 || _harvestLeft > 0) && !Eating;
        float _harvestLeft;
        const float HarvestSeconds = 1.6f;
        Quaternion _harvestFrom, _harvestFacing;
        internal bool CanWatchHarvest => _placed && isActiveAndEnabled && !Visiting && !_working &&
            _style == DragonIdleStyle.Playful && _hold <= 0 && !Happy && !Eating && !Playing && _sleep <= .01f;

        internal void WatchHarvest(Vector3 site)
        {
            _moving = false;
            _harvestLeft = HarvestSeconds;
            _harvestFrom = transform.localRotation;
            _harvestFacing = Quaternion.LookRotation(site - transform.localPosition);
        }

        void EndHarvestGesture()
        {
            if (_harvestLeft <= 0) return;
            _harvestLeft = 0;
            if (_hold <= 0) transform.localRotation = FaceCamera(0);
        }

        bool WatchHarvestTick(float dt)
        {
            if (_harvestLeft <= 0) return false;
            if (_hold > 0 || DisplaySettings.ReducedMotion || Dravio.UI.Kit.NightBorder.Level > .6f)
            {
                EndHarvestGesture();
                return false;
            }
            // Turn towards the producer, pause there, then gently face the player again.
            _harvestLeft = Mathf.Max(0, _harvestLeft - dt);
            const float turn = .38f;
            transform.localRotation = _harvestLeft < turn
                ? Quaternion.Slerp(FaceCamera(0), _harvestFacing, Mathf.SmoothStep(0, 1, _harvestLeft / turn))
                : Quaternion.Slerp(_harvestFrom, _harvestFacing, Mathf.SmoothStep(0, 1, (HarvestSeconds - _harvestLeft) / turn));
            return true;
        }
#else
        public bool Happy => _happy > 0 && !Eating;
#endif
        /// <summary>Mức nằm nghỉ 0 … 1 (ban đêm hoặc khi mệt).</summary>
        public float Sleep => _sleep;
        DragonVisual _view;
        Transform _model, _wingL, _wingR, _tail, _head, _jaw;
        MeshRenderer[] _renderers;
        GameObject _select, _shadow;
        internal Transform Contact { get; private set; }
        internal void BatchContact()
        {
            Contact = _shadow.transform;
            _shadow.GetComponent<MeshRenderer>().enabled = false;
        }
        Material _selectionMaterial;
        Color _main;
        float _scale = 1f;
        float _phase;
        bool _working, _selected;
        bool _overview;
        internal bool Selected => _selected;
        internal Color IconColor => _main;
        internal DragonBadge Badge { get; private set; }

        internal void SetOverview(bool overview)
        {
            _overview = overview;
            // Never disable the WorldDragon itself: OnDisable ends an active trip.
            _model.gameObject.SetActive(!overview);
            _shadow.SetActive(!overview);
            SyncSelectionRing();
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_trail != null) _trail.gameObject.SetActive(!overview);
#endif
        }

        AgeSize _size;
        string _family, _element;
        bool _poseable, _islandShadow;
        internal bool MatchesAppearance(SceneDragonVM vm)
            => _size == vm.Size && _family == vm.FamilyId && _element == vm.ElementId &&
                _poseable == (vm.IdleStyle != DragonIdleStyle.Default);

        public static WorldDragon Create(Transform parent, SceneDragonVM vm)
        {
            var go = new GameObject("Drg_" + vm.DragonId);
            go.transform.SetParent(parent, false);
            var wd = go.AddComponent<WorldDragon>();
            wd._size = vm.Size;
            wd._family = vm.FamilyId;
            wd._element = vm.ElementId;
            wd._poseable = vm.IdleStyle != DragonIdleStyle.Default;
            wd._islandShadow = parent.GetComponentInParent<IslandWorld>(true) != null;
            int age = vm.Size == AgeSize.Small ? 0 : vm.Size == AgeSize.Medium ? 1 : 2;
            wd._scale = vm.Size == AgeSize.Small ? 0.55f : vm.Size == AgeSize.Medium ? 0.78f : 1f;
            wd._phase = (vm.DragonId.GetHashCode() & 0xFF) / 40f;
            wd._main = Tokens.Element(vm.ElementId);

            string fam = vm.FamilyId ?? "FAM_001";

            float s = wd._scale;
            wd._shadow = WorldKit.ContactShadow(go.transform, Vector2.zero, new Vector2(1.4f * s, 1.75f * s));

            wd._model = new GameObject("Model").transform;
            wd._model.SetParent(go.transform, false);
            wd._model.localScale = Vector3.one * s;
            var rs = new List<MeshRenderer>();
            wd._view = DragonVisual.Spawn(wd._model, fam, wd._main, wd._islandShadow);
            if (wd._view != null)
            {
                wd._headY = wd._view.Height;
                wd._middleY = wd._view.Height * .5f;
                wd._headZ = wd._view.Length * .45f;
            }
            else
            {
                string key = "drg:" + fam + ":" + age;
                string shapeKey = wd._poseable ? key + ":pose" : key;
                if (!Shapes.TryGetValue(shapeKey, out var shape)) Shapes[shapeKey] = shape = DragonShapes.Build(fam, age, wd._poseable);
                wd._headY = shape.HeadTop.Y;
                wd._middleY = shape.Middle.Y;
                wd._headZ = shape.HeadTop.Z;
                rs.Add(MeshKit.Spawn("Body", wd._model, shapeKey + ":body", () => shape.Body, wd.Tint, islandShadow: wd._islandShadow));
                if (shape.Head != null)
                {
                    wd._head = wd.Part("Head", shapeKey + ":head", shape.Head, shape.HeadPivot, rs);
                    wd._jaw = wd.Part("Jaw", shapeKey + ":jaw", shape.Jaw, shape.JawPivot, rs, wd._head);
                }
                wd._tail = wd.Part("Tail", key + ":tail", shape.Tail, shape.TailPivot, rs);
                if (shape.WingL != null)
                {
                    wd._wingL = wd.Part("WingL", key + ":wingL", shape.WingL, shape.WingLPivot, rs);
                    wd._wingR = wd.Part("WingR", key + ":wingR", shape.WingR, shape.WingRPivot, rs);
                }
            }
            // Keep the animated colour pass and contact shadows. One combined
            // rest silhouette follows the actor instead of casting per joint.
            if (wd._islandShadow && rs.Count > 1) MeshKit.BatchShadow(wd._model, rs);
            wd._renderers = rs.ToArray();
            return wd;
        }

        Transform Part(string name, string cacheKey, ProcMesh mesh, V3 pivot, List<MeshRenderer> rs, Transform parent = null)
        {
            var r = MeshKit.Spawn(name, parent ?? _model, cacheKey, () => mesh, Tint, islandShadow: _islandShadow);
            r.transform.localPosition = new Vector3(pivot.X, pivot.Y, pivot.Z);
            rs.Add(r);
            return r.transform;
        }

        Color Tint(string key)
        {
            var c = MeshKit.Dragon(key, _main);
            return _selected ? MeshKit.Highlight(c) : c;
        }

        public void Bind(SceneDragonVM vm, bool selected)
        {
            Badge = vm.Badge;
            var home = new Vector3(vm.X, 0, vm.Z);
            bool moved = !_placed || (home - Home).sqrMagnitude > 0.01f || vm.Working != _working;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            // Changes in stock or mood on a fresh read do not revoke a route.
            // A new home or a different authoritative activity always does.
            if (moved || (!IsCourier && _style != vm.IdleStyle))
            {
                EndVisit();
                EndHarvestGesture();
            }
#endif
            Home = home;
            _working = vm.Working;
            if (_rng == null) _rng = new System.Random(vm.DragonId.GetHashCode());
            if (_style != vm.IdleStyle || moved)
            {
                _style = vm.IdleStyle;
                _beg = _play = 0;
                if (_style == DragonIdleStyle.Playful) _playIn = 5f + (float)_rng.NextDouble() * 4f;
                if (_style == DragonIdleStyle.Rest) _moving = false;
                if (moved) _eat = 0;
            }

            if (selected != _selected)
            {
                _selected = selected;
                foreach (var r in _renderers) MeshKit.Paint(r, Tint);
                SyncSelectionRing();
            }
            if (!moved) return;
            // Chỗ nghỉ mới hoặc đổi việc: về đúng chỗ, quay mặt về phía camera (xuống–trái màn) để thấy đầu;
            // rồng có việc quay về công trình (trái).
            _placed = true;
            ResetRoutine();
            _moving = false;
            _hold = _happy = 0;
            _target = Home;
            _wait = 1.5f + (float)_rng.NextDouble() * 3f;
            transform.localRotation = FaceCamera(vm.Working ? -60f : 0f);
            transform.localPosition = Home;
        }

        static Quaternion FaceCamera(float extra) => Quaternion.Euler(0, IslandCamera.Yaw + 180f + extra, 0);

        /// <summary>
        /// Rồng nghỉ đi dạo chậm quanh chỗ nghỉ: đứng 2–5 giây, đi tới một điểm ngẫu nhiên trong <see cref="WanderRadius"/>,
        /// rồi quay mặt lại phía camera. Đang làm việc hoặc bật giảm chuyển động thì đứng yên tại chỗ.
        /// </summary>
        /// <summary>Đỉnh đầu (m, theo tuổi) để thủ lĩnh chọn kiểu vuốt ve thấp/vừa/cao (AN06 §4.1).</summary>
        public float HeadHeight => _headY * _scale;

        /// <summary>Đứng chờ tại chỗ <paramref name="seconds"/> giây (thủ lĩnh đang đi tới).</summary>
        public void Hold(float seconds)
        {
            if (_working || Dravio.UI.Kit.NightBorder.Level > 0.6f) return;
            _hold = Mathf.Max(_hold, seconds);
            _moving = false;
        }

        /// <summary>Chỗ thủ lĩnh đứng để vuốt đầu rồng: trước đầu 0,6 m × tuổi, theo hướng rồng đang quay.</summary>
        public Vector3 PetSpot()
        {
            var fwd = transform.localRotation * Vector3.forward;
            return transform.localPosition + fwd * ((_headZ + 0.6f) * _scale);
        }

        /// <summary>Chỉ phát động tác ăn trên đảo local sau khi xác nhận. Làm việc hay ban đêm thì giữ nguyên.</summary>
        public void Fed(float seconds)
        {
            if (_working || Dravio.UI.Kit.NightBorder.Level > 0.6f || seconds <= 0) return;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            EndVisit();
#endif
            // The local island calls Fed only on a new committed feed receipt.
            // A tap, a change of appetite or an idle gesture cannot start eating.
            if (_poseable)
            {
                if (DisplaySettings.ReducedMotion || !isActiveAndEnabled) return;
                _eat = Mathf.Min(seconds, EatSeconds);
                _beg = _play = 0;
            }
            _moving = false;
            transform.localRotation = FaceCamera(0f);
            _happy = Mathf.Max(_happy, seconds);
            _hold = Mathf.Max(_hold, seconds + 0.5f);
        }

        /// <summary>Được thủ lĩnh vuốt ve: quay về phía thủ lĩnh và vui (nhún hai lần, model thật phát happy).</summary>
        public void Petted(Vector3 leaderPos, float seconds)
        {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (IsCourier) return;
#endif
            if (_working || Dravio.UI.Kit.NightBorder.Level > 0.6f || seconds <= 0) return;
            if (_poseable && (DisplaySettings.ReducedMotion || Eating || _style == DragonIdleStyle.Rest)) return;
            _moving = false;
            var to = leaderPos - transform.localPosition;
            to.y = 0;
            if (to.sqrMagnitude > 0.01f) transform.localRotation = Quaternion.LookRotation(to);
            _play = 0;
            if (_style == DragonIdleStyle.Hungry)
            {
                _beg = BegSeconds;
                _hold = Mathf.Max(_hold, BegSeconds);
                return;
            }
            _happy = seconds;
            _hold = Mathf.Max(_hold, seconds + 1f);
        }

        void SyncSelectionRing()
        {
            // Flat creates a private material. Never allocate one for a hidden
            // or never-selected actor. Body materials and meshes remain shared.
            if (!_overview && _selected && _select == null && isActiveAndEnabled)
            {
                _select = WorldKit.Flat("Select", transform, new Vector3(0, 0.03f, 0), 1.9f * _scale,
                    WorldKit.Pal("select", "#F2C94C", 0.85f), WorldKit.RingTexture());
                _selectionMaterial = _select.GetComponent<Renderer>().sharedMaterial;
            }
            if (_select != null) _select.SetActive(_selected && !_overview);
        }

        void OnEnable() => SyncSelectionRing();

        void OnDestroy()
        {
            if (_selectionMaterial != null) Destroy(_selectionMaterial);
        }

        void OnDisable()
        {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            EndVisit();
            EndHarvestGesture();
#endif
            ResetRoutine();
            // Do not resume the tail of a feed celebration after a full-screen visit.
            if (!_poseable) return;
            _hold = _happy = _eat = _beg = _play = 0;
            _poseHop = _poseWing = _poseTail = _poseBreath = 0;
            if (_head != null) _head.localRotation = Quaternion.identity;
            if (_jaw != null) _jaw.localRotation = Quaternion.identity;
        }

        void Wander()
        {
            // Work and night take precedence over a previous pet/hold.
            bool night = Dravio.UI.Kit.NightBorder.Level > 0.6f;
            if (_working || night || DisplaySettings.ReducedMotion)
            {
                if (_working || night || _poseable) _hold = _happy = _eat = _beg = _play = 0;
                if (_moving || (transform.localPosition - Home).sqrMagnitude > 1e-4f)
                {
                    _moving = false;
                    transform.localPosition = Home;
                    transform.localRotation = FaceCamera(_working ? -60f : 0f);
                }
                return;
            }
            if (_hold > 0)
            {
                _hold -= Time.deltaTime;
                if (_hold <= 0)
                {
                    _wait = 1.5f;
                    transform.localRotation = FaceCamera(0);
                }
                return;
            }
            if (_style == DragonIdleStyle.Rest) return;
            if (_style == DragonIdleStyle.Playful)
            {
                _playIn -= Time.deltaTime;
                if (_playIn <= 0 && !_moving)
                {
                    // A short pair of hops in place. Never add horizontal root motion.
                    _play = _hold = PlaySeconds;
                    _playIn = 8f + (float)_rng.NextDouble() * 6f;
                    return;
                }
            }
            if (!_moving)
            {
                _wait -= Time.deltaTime;
                if (_wait > 0) return;
                double a = _rng.NextDouble() * Mathf.PI * 2, r = (0.4 + 0.6 * _rng.NextDouble()) * WanderRadius;
                _target = Home + new Vector3((float)System.Math.Cos(a) * (float)r, 0, (float)System.Math.Sin(a) * (float)r);
                // Nửa số lần đi về chỗ nghỉ để không trôi ra mép vòng.
                if (_rng.NextDouble() < 0.4) _target = Home;
                _moving = true;

            }
            var pos = transform.localPosition;
            var to = _target - pos;
            float step = WalkSpeed * _scale * Time.deltaTime + 0.15f * Time.deltaTime;
            if (_style == DragonIdleStyle.Hungry) step *= 0.75f;
            if (to.magnitude <= step)
            {
                transform.localPosition = _target;
                _moving = false;
                _wait = 2f + (float)_rng.NextDouble() * 3f;
                transform.localRotation = FaceCamera(0);

                return;
            }
            transform.localPosition = pos + to.normalized * step;
            var look = Quaternion.LookRotation(new Vector3(to.x, 0, to.z), Vector3.up);
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, look, 240f * Time.deltaTime);
        }

        void Update()
        {
#if UNITY_EDITOR
            using var allocation = new WorldAllocationSample(WorldAllocationSample.Part.DragonUpdate);
#endif
            if (Dravio.Core.SimulationGate.Frozen) return;
            if (!_placed || _model == null) return;
            float dt = Time.deltaTime;
            bool workPose = _working;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (Visiting)
            {
                _harvestLeft = 0;
                if (!ReturnForCourier(dt)) AdvanceVisit(dt);
                workPose = OnSite;
            }
            else if (!WatchHarvestTick(dt))
#endif
            {
                if (_routineWorld != null) workPose = AdvanceRoutine(dt);
                else Wander();
            }
            bool reduced = DisplaySettings.ReducedMotion;
            // Advance transient state even when an approved skin owns animation.
            _happy = Mathf.Max(0, _happy - dt);
            _eat = Mathf.Max(0, _eat - dt);
            _beg = Mathf.Max(0, _beg - dt);
            _play = Mathf.Max(0, _play - dt);
            bool tired = !workPose && !_moving && _style == DragonIdleStyle.Rest && !Eating && !Happy;
            bool sleep = !workPose && (_routineWorld == null || !_moving) &&
                (Dravio.UI.Kit.NightBorder.Level > 0.6f || Sheltered);
            float lying = sleep || tired ? 1f : 0f;
            _sleep = reduced ? lying : Mathf.MoveTowards(_sleep, lying, dt * (Eating ? 5f : 0.8f));
            if (_overview) return;
            if (_view != null)
            {
                var desired = workPose ? DragonPose.Work : sleep ? DragonPose.Sleep : Eating ? DragonPose.Eat :
                    tired ? DragonPose.Tired : _beg > 0 ? DragonPose.BegFood : Happy || Playing ? DragonPose.Happy :
                    _moving ? DragonPose.Walk : DragonPose.Idle;
                if (_view.Play(desired))
                {
                    // Clear any root bounce left by procedural motion on a partial rig.
                    _model.localPosition = Vector3.zero;
                    _model.localScale = Vector3.one * _scale;
                    return;
                }
            }

            // Animation LOD: no procedural posing off screen, 15 Hz when the camera is far.
            // Elapsed time is carried over, so the pose keeps its real speed.
            _poseDt += dt;
            if (!IslandCamera.InView(transform.position, 2f + 2f * _scale) ||
                !Dravio.Core.AnimationLod.Due(ref _poseNext, Time.timeAsDouble, _phase / (Mathf.PI * 2f))) return;
            dt = _poseDt;
            _poseDt = 0;

            // The phase remains continuous when speed changes. Blend pose
            // parameters rather than switching transforms at state boundaries.
            float speed = workPose ? 6f : _moving ? 9f : Happy ? 8f : 2f;
            _motionPhase = Mathf.Repeat(_motionPhase + dt * speed, Mathf.PI * 2f);
            float t = Time.time + _phase;
            float hop = Mathf.Abs(Mathf.Sin(_motionPhase + _phase)) *
                (workPose ? 0.12f : _moving ? 0.045f : Happy ? 0.14f : 0.035f);
            float tail = Mathf.Sin(t * (workPose ? 3f : Happy ? 8f : 1.3f)) * (Happy ? 25f : 14f);
            float wing = 10f + Mathf.Sin(t * (workPose ? 7f : 2.2f)) * (workPose ? 28f : 14f);
            if (Playing)
            {
                // Launch, land, pause and repeat. Body height follows a ballistic arc.
                float u = Mathf.Clamp01((Mathf.Repeat(PlaySeconds - _play, PlaySeconds * 0.5f) - 0.12f) / 0.46f);
                float arc = 4f * u * (1f - u);
                hop = 0.29f * arc;
                wing = 8f + 42f * arc;
                tail = Mathf.Sin(_play * 12f) * 30f;
            }
            if (reduced) { hop = tail = wing = 0; }
            float blend = reduced ? 1f : 1f - Mathf.Exp(-dt * 10f);
            if (_head != null) PoseHead(t, reduced, blend);
            _poseHop = Mathf.Lerp(_poseHop, hop, blend);
            _poseTail = Mathf.Lerp(_poseTail, tail, blend);
            _poseWing = Mathf.Lerp(_poseWing, wing, blend);

            float awake = 1f - _sleep;
            // Standing still, the chest swells and settles about every three seconds.
            // Walking, work and gestures already move the body, so breathing fades out.
            float breath = workPose || _moving || Happy || Playing || Eating ? 0 : Mathf.Lerp(0.024f, 0.02f, _sleep);
            _poseBreath = reduced ? 0 : Mathf.Lerp(_poseBreath, breath, blend);
            float breathe = _poseBreath * Mathf.Sin(t * Mathf.Lerp(2.1f, 1.2f, _sleep));
            // Compress toward the feet instead of lowering the entire mesh
            // through the ground; wake-up restores the original age scale.
            _model.localPosition = Vector3.up * (_poseHop * _scale * awake);
            float girth = _scale * (1f + 0.45f * breathe);
            _model.localScale = new Vector3(girth, _scale * (1f - 0.25f * _sleep + breathe), girth);
            if (_tail != null) _tail.localRotation = Quaternion.Euler(0, _poseTail * awake + 40f * _sleep, 0);
            if (_wingL != null)
            {
                float angle = -_poseWing * awake + 25f * _sleep;
                _wingL.localRotation = Quaternion.Euler(0, 0, angle);
                _wingR.localRotation = Quaternion.Euler(0, 0, -angle);
            }
        }

        // The feet and selection ring stay grounded. Each actor turns its own
        // head and jaw around their pivots, leaving the shared meshes intact.
        void PoseHead(float t, bool reduced, float blend)
        {
            float pitch = 0, yaw = 0, jaw = 0, roll = 0;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (OnSite && !reduced)
            {
                // Two short rooting motions with a pause, feet planted.
                float beat = Mathf.Repeat((_visitTime - _visit.WalkSeconds) * 2f, 3f);
                float nod = beat < 2f ? Mathf.Sin(beat * Mathf.PI) : 0f;
                pitch = 6f + 28f * nod * nod;
                yaw = 9f * Mathf.Sin(beat * Mathf.PI * 2f / 3f);
            }
            else
#endif
            if (Eating)
            {
                // AN02 bite at 0.3s, then two smaller chews before the happy pose.
                float time = EatSeconds - _eat;
                if (time <= 0.3f)
                {
                    pitch = Mathf.SmoothStep(-10f, 38f, time / 0.3f);
                    jaw = 30f * Mathf.Sin(Mathf.PI * time / 0.3f);
                }
                else
                {
                    float chew = (time - 0.3f) / (EatSeconds - 0.3f);
                    jaw = 16f * Mathf.Abs(Mathf.Sin(chew * Mathf.PI * 2f));
                    pitch = Mathf.SmoothStep(38f, -12f, chew) + 0.45f * jaw;
                }
            }
            else if (_beg > 0)
            {
                float pulse = Mathf.Sin((BegSeconds - _beg) * Mathf.PI * 2f / BegSeconds);
                jaw = 22f * pulse * pulse;
                pitch = -20f - 0.5f * jaw;
                yaw = 10f * pulse;
            }
            else if (!reduced)
            {
                pitch = _sleep * 22f + (Happy || Playing ? -16f :
                    _style == DragonIdleStyle.Hungry ? 16f + 7f * Mathf.Sin(4f * t) : 3f * Mathf.Sin(t));
                if (!_moving) yaw = 13f * Mathf.Sin(t * 0.9f) * (1f - _sleep);
                // A pleased head tilt with a slightly open mouth.
                if (Happy) { roll = 11f * Mathf.Sin(t * 5f); jaw = 7f; }
            }
            _head.localRotation = Quaternion.Slerp(_head.localRotation, Quaternion.Euler(pitch, yaw, roll), blend);
            _jaw.localRotation = Quaternion.Euler(jaw, 0, 0);
        }
    }
}
