using System.Collections.Generic;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>
    /// Cảnh đảo 3D giữ chỗ (L0) cho camera 2.5D UX10: biển, đảo 64 × 64 ô, vùng đã mở 32 × 32 có lưới thoi,
    /// công trình là khối theo footprint, bóng đĩa dưới chân (UX10 §3), một đèn hướng từ trên–trái.
    /// Chưa có art: khi có mô hình thì thay phần dựng khối trong <see cref="WorldBuilding"/>, giữ id và vị trí ô.
    /// </summary>
    public sealed class IslandWorld : MonoBehaviour
    {
        public IslandCamera Camera { get; private set; }

        readonly Dictionary<string, WorldBuilding> _buildings = new Dictionary<string, WorldBuilding>();
        Transform _buildingRoot;
        string _selected;
        bool _ownsCamera;
        Light _ownLight;

        static readonly Dictionary<string, (string body, string roof, float height)> Looks =
            new Dictionary<string, (string, string, float)>
            {
                { "BLD_001", ("#E8D3A8", "#C0563B", 3.2f) }, // Nhà chính
                { "BLD_003", ("#CFC4E6", "#7E5BB5", 1.6f) }, // Tổ rồng
                { "BLD_004", ("#E9DDB8", "#9CBF4E", 1.4f) }, // Nông trại
                { "BLD_005", ("#C99A67", "#6E4A2A", 1.8f) }, // Xưởng gỗ
                { "BLD_006", ("#B9C1C7", "#6F7A83", 1.6f) }, // Mỏ đá
                { "BLD_007", ("#E5D6A6", "#D9A93A", 1.6f) }, // Mỏ vàng
                { "BLD_008", ("#D7C9A9", "#4F7C93", 2.0f) }, // Kho
            };

        public static IslandWorld Create()
        {
            var go = new GameObject("IslandWorld");
            var w = go.AddComponent<IslandWorld>();
            w.Build();
            return w;
        }

        void Build()
        {
            int size = BuildingCatalog.IslandSize;
            float half = size / 2f;
            var center = new Vector3(half, 0, half);

            // Biển: mặt phẳng lớn dưới mép đảo; nền camera cùng màu để không thấy chân trời.
            var sea = WorldKit.Box("Sea", transform, new Vector3(half, -0.6f, half), new Vector3(900, 0.2f, 900), WorldKit.Hex("#2E7FB8"));
            Destroy(sea.GetComponent<Collider>());
            var shallow = WorldKit.Flat("Shallow", transform, new Vector3(half, -0.48f, half), size + 18, WorldKit.Hex("#5FB3D9", 0.55f),
                WorldKit.SoftDisc());
            shallow.name = "Shallow";

            // Bờ cát và thân đảo (mặt trên ở y = 0 để tia chạm đất khớp).
            var sand = WorldKit.Box("Sand", transform, new Vector3(half, -0.45f, half), new Vector3(size + 4, 0.7f, size + 4), WorldKit.Hex("#E8D9A8"));
            Destroy(sand.GetComponent<Collider>());
            WorldKit.Box("Ground", transform, new Vector3(half, -0.25f, half), new Vector3(size, 0.5f, size), WorldKit.Hex("#5E9E4A"));

            // Vùng đã mở (Nhà chính 1–4: 32 × 32 ở giữa): cỏ sáng hơn + lưới ô.
            int open = BuildingCatalog.UnlockedGrid;
            var lawn = WorldKit.Box("Lawn", transform, new Vector3(half, -0.015f, half), new Vector3(open, 0.07f, open), WorldKit.Hex("#7CC25E"));
            Destroy(lawn.GetComponent<Collider>());
            WorldKit.Flat("Grid", transform, new Vector3(half, 0.025f, half), open, new Color(1, 1, 1, 0.22f), WorldKit.GridTexture(), tiles: open);

            _buildingRoot = new GameObject("Buildings").transform;
            _buildingRoot.SetParent(transform, false);

            SetupLight();
            SetupCamera(center);
        }

        void SetupLight()
        {
            Light sun = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.SetParent(transform, false);
                _ownLight = sun;
            }
            // Từ trên–trái màn hình (camera nhìn theo hướng 45°), bóng thật tắt: dùng bóng đĩa (UX10 §3).
            sun.transform.rotation = Quaternion.Euler(55f, IslandCamera.Yaw - 55f, 0f);
            sun.intensity = 1.05f;
            sun.color = WorldKit.Hex("#FFF4E0");
            sun.shadows = LightShadows.None;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = WorldKit.Hex("#9DB4C8");
        }

        void SetupCamera(Vector3 center)
        {
            var cam = UnityEngine.Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<UnityEngine.Camera>();
                cam.tag = "MainCamera";
                _ownsCamera = true;
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WorldKit.Hex("#2E7FB8");
            Camera = cam.GetComponent<IslandCamera>();
            if (Camera == null) Camera = cam.gameObject.AddComponent<IslandCamera>();
            // Trượt trong toàn đảo; mặc định nhìn giữa vùng đã mở ở mức vừa.
            Camera.Init(new Rect(4, 4, BuildingCatalog.IslandSize - 8, BuildingCatalog.IslandSize - 8), center);
            Camera.MoveTo(center, IslandCamera.MidDistance, instant: true);
        }

        void OnDestroy()
        {
            if (Camera != null)
            {
                if (_ownsCamera) Destroy(Camera.gameObject);
                else Destroy(Camera);
            }
            if (_ownLight != null) Destroy(_ownLight.gameObject);
        }

        // ── Công trình ───────────────────────────────────────────────────────────

        public void Sync(List<SceneBuildingVM> vms, string selectedId)
        {
            var seen = new HashSet<string>();
            foreach (var vm in vms)
            {
                seen.Add(vm.BuildingId);
                if (!_buildings.TryGetValue(vm.BuildingId, out var wb))
                {
                    var look = Looks.TryGetValue(vm.TypeId, out var l) ? l : ("#CCCCCC", "#888888", 1.5f);
                    wb = WorldBuilding.Create(_buildingRoot, vm, WorldKit.Hex(look.Item1), WorldKit.Hex(look.Item2), look.Item3);
                    _buildings[vm.BuildingId] = wb;
                }
                wb.Bind(vm, vm.BuildingId == selectedId);
            }
            var gone = new List<string>();
            foreach (var kv in _buildings) if (!seen.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone)
            {
                Destroy(_buildings[id].gameObject);
                _buildings.Remove(id);
            }
            _selected = selectedId;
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

        // ── Bóng công trình khi đặt (place.ghost) ─────────────────────────────

        GameObject _ghost;
        GameObject _ghostPlate;
        Material _ghostMat, _plateMat;
        int _ghostFootprint;

        /// <summary>Hiện khối bán trong suốt tại ô (x, y): lục khi hợp lệ, đỏ khi không (UX08 B7).</summary>
        public void ShowGhost(int footprint, int x, int y, int rotation, bool valid, float height)
        {
            if (_ghost == null || _ghostFootprint != footprint)
            {
                HideGhost();
                _ghostFootprint = footprint;
                _ghost = new GameObject("Ghost");
                _ghost.transform.SetParent(transform, false);
                _plateMat = null;
                var plate = WorldKit.Flat("Plate", _ghost.transform, new Vector3(0, 0.04f, 0), footprint, Color.white, WorldKit.RingTexture());
                _ghostPlate = plate;
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(_ghost.transform, false);
                body.transform.localScale = new Vector3(footprint - 0.5f, height, footprint - 0.5f);
                body.transform.localPosition = new Vector3(0, height / 2f, 0);
                _ghostMat = WorldKit.TransparentMaterial(Color.white);
                body.GetComponent<Renderer>().sharedMaterial = _ghostMat;
                _plateMat = plate.GetComponent<Renderer>().sharedMaterial;
            }
            _ghost.transform.localPosition = new Vector3(x + footprint / 2f, 0, y + footprint / 2f);
            _ghost.transform.localRotation = Quaternion.Euler(0, rotation, 0);
            var c = valid ? WorldKit.Hex("#6FD39A") : WorldKit.Hex("#FF8A73");
            _ghostMat.color = new Color(c.r, c.g, c.b, 0.55f);
            _plateMat.color = new Color(c.r, c.g, c.b, 0.95f);
        }

        public void HideGhost()
        {
            if (_ghost != null) Destroy(_ghost);
            _ghost = null;
            _ghostPlate = null;
        }

        public Vector3? GhostTop => _ghost != null ? _ghost.transform.position + Vector3.up * 2.5f : (Vector3?)null;

        /// <summary>Lưới ô rõ hơn khi đặt công trình (S24 §2.1: lưới mờ trên toàn vùng đã mở).</summary>
        public void SetGridEmphasis(bool on)
        {
            var grid = transform.Find("Grid");
            if (grid != null) grid.GetComponent<Renderer>().sharedMaterial.color = new Color(1, 1, 1, on ? 0.55f : 0.22f);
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

    /// <summary>Một công trình giữ chỗ: thân, mái, bóng đĩa, giàn giáo khi đang nâng, tấm chọn vàng.</summary>
    public sealed class WorldBuilding : MonoBehaviour
    {
        public string Id { get; private set; }
        public Vector3 Center { get; private set; }
        public Vector3 Top => Center + Vector3.up * (_height + 0.9f);

        float _height;
        float _baseHeight;
        Transform _body;
        Transform _roof;
        GameObject _scaffold;
        GameObject _select;
        Renderer _bodyRenderer;
        Color _bodyColor;
        int _level = -1;

        public static WorldBuilding Create(Transform parent, SceneBuildingVM vm, Color body, Color roof, float height)
        {
            var go = new GameObject("Bld_" + vm.BuildingId);
            go.transform.SetParent(parent, false);
            var wb = go.AddComponent<WorldBuilding>();
            wb.Id = vm.BuildingId;
            float f = vm.Footprint;
            wb.Center = new Vector3(vm.X + f / 2f, 0, vm.Y + f / 2f);
            go.transform.localPosition = wb.Center;
            wb._height = wb._baseHeight = height;
            wb._bodyColor = body;

            // Bóng đĩa rộng hơn chân một chút, lệch theo hướng nắng.
            WorldKit.Flat("Shadow", go.transform, new Vector3(0.35f, 0.02f, -0.35f), f * 1.25f, new Color(0, 0, 0, 0.35f), WorldKit.SoftDisc());
            wb._select = WorldKit.Flat("Select", go.transform, new Vector3(0, 0.03f, 0), f + 0.6f, WorldKit.Hex("#F2C94C", 0.85f), WorldKit.RingTexture());

            // Thân chừa 0,25 ô mỗi bên để thấy lưới; collider cả khối để chạm dễ (≥ 48 dp ở zoom xa).
            float inner = f - 0.5f;
            var bodyGo = WorldKit.Box("Body", go.transform, Vector3.zero, new Vector3(inner, height, inner), body);
            wb._body = bodyGo.transform;
            wb._bodyRenderer = bodyGo.GetComponent<Renderer>();
            var roofGo = WorldKit.Box("Roof", go.transform, Vector3.zero, new Vector3(inner + 0.3f, 0.45f, inner + 0.3f), roof);
            Object.Destroy(roofGo.GetComponent<Collider>());
            wb._roof = roofGo.transform;

            wb._scaffold = new GameObject("Scaffold");
            wb._scaffold.transform.SetParent(go.transform, false);
            var pole = WorldKit.Hex("#F2C94C");
            float e = inner / 2f + 0.25f;
            foreach (var (x, z) in new[] { (-e, -e), (e, -e), (-e, e), (e, e) })
            {
                var p = WorldKit.Box("Pole", wb._scaffold.transform, new Vector3(x, height / 2f + 0.4f, z), new Vector3(0.15f, height + 0.8f, 0.15f), pole);
                Object.Destroy(p.GetComponent<Collider>());
            }
            wb.Layout();
            return wb;
        }

        void Layout()
        {
            _body.localPosition = new Vector3(0, _height / 2f, 0);
            _body.localScale = new Vector3(_body.localScale.x, _height, _body.localScale.z);
            _roof.localPosition = new Vector3(0, _height + 0.2f, 0);
        }

        public void Bind(SceneBuildingVM vm, bool selected)
        {
            if (int.TryParse(vm.LevelText, out int level) && level != _level)
            {
                // Cấp cao thì nhà cao thêm chút để thấy thay đổi khi chưa có mô hình theo cấp.
                _level = level;
                _height = _baseHeight + (level - 1) * 0.06f;
                Layout();
                foreach (Transform pole in _scaffold.transform)
                {
                    pole.localScale = new Vector3(0.15f, _height + 0.8f, 0.15f);
                    pole.localPosition = new Vector3(pole.localPosition.x, _height / 2f + 0.4f, pole.localPosition.z);
                }
            }
            _scaffold.SetActive(vm.Busy);
            _select.SetActive(selected);
            _bodyRenderer.material.color = selected ? Color.Lerp(_bodyColor, Color.white, 0.25f) : _bodyColor;
        }
    }
}
