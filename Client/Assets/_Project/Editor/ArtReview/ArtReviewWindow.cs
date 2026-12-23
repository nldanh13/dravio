using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Dravio.Core.Procedural;
using Dravio.UI.World;
using UnityEditor;
using UnityEngine;

namespace Dravio.ArtReview
{
    /// <summary>Bảng điều khiển phòng duyệt: kéo model vào, xem đúng ánh sáng đảo, chạy kiểm tra rồi đánh dấu cho Alpha.</summary>
    public sealed class ArtReviewWindow : EditorWindow
    {
        const string ReviewerKey = "dravio.art.reviewer";
        static readonly int[] Footprints = { 1, 2, 3, 5 };
        static readonly string[] FootprintNames = { "1 × 1", "2 × 2", "3 × 3", "5 × 5" };
        static readonly float[] Distances = { ArtReviewRoom.InspectDistance, IslandCamera.NearDistance, IslandCamera.StartDistance, IslandCamera.MidDistance };
        static readonly string[] DistanceNames = { "Soi gần", "Gần", "Mở màn", "Vừa" };
        static readonly string[] LodNames = { "Tự động", "LOD0", "LOD1", "LOD2" };
        static readonly string[] FitNames = { "Như trong game", "Đúng như trong tệp" };

        [SerializeField] GameObject _asset;
        [SerializeField] int _item, _footprint = 2, _distance = 1, _lod, _fit, _turns;
        [SerializeField] bool _night;
        readonly ArtReviewRoom _room = new ArtReviewRoom();
        List<AnimationClip> _clips = new List<AnimationClip>();
        ArtReport _report;
        string _overview, _notice;
        Vector2 _scroll;

        [MenuItem("Dravio/Kiểm thử/Mở phòng duyệt Art", false, 1)]
        static void OpenRoom()
        {
            var window = GetWindow<ArtReviewWindow>("Duyệt Art");
            window.minSize = new Vector2(380, 480);
            if (window._room.Open()) window.ShowRoom();
        }

        [MenuItem("Dravio/Kiểm thử/Mở phòng duyệt Art", true)]
        static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Dravio/Kiểm thử/Kiểm tra toàn bộ Art Alpha", false, 2)]
        static void CheckAllMenu() => Debug.Log(CheckAll());

        AlphaArtItem Item => AlphaArtSpec.Items[Mathf.Clamp(_item, 0, AlphaArtSpec.Items.Count - 1)];
        string AssetPath => _asset == null ? null : AssetDatabase.GetAssetPath(_asset);

        void OnEnable()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            EditorApplication.delayCall += Reattach;
        }

        void OnDisable()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            EditorApplication.delayCall -= Reattach;
            _room.StopClip();
        }

        void Reattach()
        {
            if (_room.Reattach()) ShowRoom();
        }

        // Dọn phòng trước khi Play để camera và đèn duyệt không lẫn vào game.
        void PlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) _room.Dispose();
            Repaint();
        }

        void Tick() => _room.Tick();

        void ShowRoom()
        {
            _room.Night(_night, Distances[_distance]);
            Place();
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            Focus();
        }

        void Select(GameObject asset)
        {
            string path = asset == null ? null : AssetDatabase.GetAssetPath(asset);
            if (asset != null && (string.IsNullOrEmpty(path) || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null))
            {
                _notice = "Hãy kéo prefab hoặc FBX từ cửa sổ Project, không phải từ Hierarchy.";
                return;
            }
            _asset = path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
            _notice = null;
            var match = AlphaArtSpec.FromPath(path);
            for (int i = 0; i < AlphaArtSpec.Items.Count; i++) if (AlphaArtSpec.Items[i] == match) SetItem(i);
            Place();
        }

        void SetItem(int index)
        {
            _item = index;
            _footprint = Array.IndexOf(Footprints, Item.Footprint);
        }

        void Place()
        {
            _report = null;
            _clips = _asset == null ? new List<AnimationClip>() : ArtProbe.Clips(AssetPath);
            _room.Show(AssetPath, Item, Footprints[_footprint], _fit == 0, _turns, _lod - 1);
        }

        void OnGUI()
        {
            HandleDrop();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("Phòng duyệt chỉ dùng khi không Play.", MessageType.Info);
                return;
            }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (!_room.Ready)
            {
                EditorGUILayout.HelpBox("Phòng duyệt chưa mở. Mở phòng sẽ thay scene hiện tại bằng một scene tạm (Unity hỏi lưu trước). Scene này không được lưu và không vào bản build.", MessageType.Info);
                if (GUILayout.Button("Mở phòng duyệt", GUILayout.Height(28)) && _room.Open()) { ShowRoom(); Redraw(); }
            }
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                EditorGUILayout.HelpBox("Dự án không ở Linear Color Space, màu ở đây sẽ sai.", MessageType.Error);

            ModelSection();
            if (_room.Ready) ViewSection();
            if (_asset != null && _clips.Count + (Item.Kind == ArtKind.Dragon ? 1 : 0) > 0) ClipSection();
            GateSection();
            OverviewSection();
            EditorGUILayout.EndScrollView();
        }

        void ModelSection()
        {
            EditorGUILayout.LabelField("Model", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var asset = (GameObject)EditorGUILayout.ObjectField("Prefab hoặc FBX", _asset, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck()) { Select(asset); Redraw(); }
            EditorGUI.BeginChangeCheck();
            int item = EditorGUILayout.Popup("Duyệt theo mục", _item, AlphaArtSpec.Items.Select(i => i.Id + " " + i.NameVi).ToArray());
            if (EditorGUI.EndChangeCheck()) { SetItem(item); Place(); Redraw(); }
            if (GUILayout.Button("Lấy tệp của mục này trong " + Item.Folder))
            {
                string file = ArtProbe.FindFile(Item);
                if (file == null) _notice = "Chưa có tệp " + Item.Id + " trong " + Item.Folder;
                else Select(AssetDatabase.LoadAssetAtPath<GameObject>(file));
                Redraw();
            }
            if (_notice != null) EditorGUILayout.HelpBox(_notice, MessageType.Warning);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel("Màu chuẩn");
                Swatch(Item.Base);
                Swatch(Item.Accent);
            }
        }

        static void Swatch(string hex)
        {
            var rect = GUILayoutUtility.GetRect(90, 18, GUILayout.ExpandWidth(false));
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, 22, rect.height), WorldKit.Hex(hex));
            GUI.Label(new Rect(rect.x + 26, rect.y, rect.width - 26, rect.height), hex);
        }

        void ViewSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Góc nhìn đảo", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            _fit = GUILayout.Toolbar(_fit, FitNames);
            _footprint = GUILayout.Toolbar(_footprint, FootprintNames);
            _lod = GUILayout.Toolbar(_lod, LodNames);
            if (GUILayout.Button("Xoay 90°")) _turns = (_turns + 1) % 4;
            if (EditorGUI.EndChangeCheck()) { Place(); Redraw(); }
            EditorGUI.BeginChangeCheck();
            _distance = GUILayout.Toolbar(_distance, DistanceNames);
            _night = GUILayout.Toggle(_night, "Ban đêm");
            if (EditorGUI.EndChangeCheck()) _room.Night(_night, Distances[_distance]);
            string shadow = _room.Shadows.Tier == IslandShadowTier.Blob ? "chỉ bóng tiếp xúc" : _room.Shadows.Tier == IslandShadowTier.Hard ? "bóng cứng" : "bóng mềm";
            EditorGUILayout.HelpBox("Khung vàng là ô đất đang chọn, khung trắng là 1 × 1, 2 × 2, 3 × 3. Dấu đỏ là pivot, vạch xanh là hướng +Z của lưới, cọc trắng cao 1 m. Mức đồ họa "
                + QualitySettings.names[QualitySettings.GetQualityLevel()] + ": " + shadow + ".", MessageType.None);
        }

        void ClipSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Clip", EditorStyles.boldLabel);
            if (Item.Kind == ArtKind.Dragon)
                using (new EditorGUILayout.HorizontalScope())
                    foreach (string name in AlphaArtSpec.RequiredClips)
                        ClipButton(_clips.Find(c => AlphaArtSpec.IsClip(c.name, name)), CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name));
            foreach (var clip in _clips)
                if (Item.Kind != ArtKind.Dragon || !AlphaArtSpec.RequiredClips.Any(n => AlphaArtSpec.IsClip(clip.name, n))) ClipButton(clip, clip.name);
            if (_room.Playing != null && GUILayout.Button("Dừng, về tư thế gốc")) { Place(); Redraw(); }
        }

        void ClipButton(AnimationClip clip, string label)
        {
            using (new EditorGUI.DisabledScope(clip == null || clip.legacy || !_room.Ready))
            {
                bool on = clip != null && clip == _room.Playing;
                if (GUILayout.Toggle(on, label, "Button") && !on) { _room.Play(clip); Redraw(); }
            }
        }

        void GateSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Kiểm tra trước khi duyệt", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(_asset == null))
                if (GUILayout.Button("Kiểm tra " + Item.Id, GUILayout.Height(26)))
                {
                    _report = ArtProbe.Review(Item, AssetPath);
                    Print(_report);
                    Redraw();
                }
            if (_report == null) return;
            foreach (var row in _report.Rows)
                using (new EditorGUILayout.HorizontalScope())
                {
                    var old = GUI.contentColor;
                    GUI.contentColor = row.Result == GateResult.Pass ? new Color(.45f, .8f, .45f) : row.Result == GateResult.Warn ? new Color(1f, .8f, .3f) : new Color(1f, .45f, .4f);
                    GUILayout.Label(ArtGate.Label(row.Result), EditorStyles.boldLabel, GUILayout.Width(42));
                    GUI.contentColor = old;
                    GUILayout.Label(row.Check, GUILayout.Width(130));
                    GUILayout.Label(row.Detail, EditorStyles.wordWrappedLabel);
                }
            string reviewer = EditorPrefs.GetString(ReviewerKey, "");
            EditorGUI.BeginChangeCheck();
            reviewer = EditorGUILayout.TextField("Người duyệt", reviewer);
            if (EditorGUI.EndChangeCheck()) EditorPrefs.SetString(ReviewerKey, reviewer);
            using (new EditorGUI.DisabledScope(!_report.Passed || string.IsNullOrWhiteSpace(reviewer)))
                if (GUILayout.Button("Đánh dấu đưa vào Alpha", GUILayout.Height(26)))
                {
                    _report = AlphaMarks.Approve(Item, AssetPath, reviewer);
                    Print(_report);
                    _overview = CheckAll();
                    Redraw();
                }
            if (!_report.Passed) EditorGUILayout.HelpBox("Còn mục FAIL nên chưa thể đánh dấu.", MessageType.Warning);
        }

        void OverviewSection()
        {
            EditorGUILayout.Space();
            if (GUILayout.Button("Kiểm tra toàn bộ " + AlphaArtSpec.Items.Count + " model Alpha"))
            {
                _overview = CheckAll();
                Debug.Log(_overview);
                Redraw();
            }
            if (_overview != null) EditorGUILayout.TextArea(_overview, EditorStyles.wordWrappedLabel);
            if (AlphaMarks.Get(Item) != null && GUILayout.Button("Bỏ dấu Alpha của " + Item.Id))
            {
                AlphaMarks.Remove(Item);
                _overview = CheckAll();
                Redraw();
            }
        }

        static void Print(ArtReport report)
        {
            if (report.Passed) Debug.Log("[Dravio] " + report.Table());
            else Debug.LogWarning("[Dravio] " + report.Table());
        }

        /// <summary>Bảng một dòng cho mỗi model trong danh sách Alpha.</summary>
        static string CheckAll()
        {
            int ready = 0;
            var lines = new List<string>();
            foreach (var item in AlphaArtSpec.Items)
            {
                var mark = AlphaMarks.Get(item);
                string file = mark != null && AssetDatabase.LoadAssetAtPath<GameObject>(mark.path) != null ? mark.path : ArtProbe.FindFile(item);
                string state;
                if (file == null) state = "FAIL | chưa có tệp trong " + item.Folder;
                else
                {
                    var report = ArtProbe.Review(item, file);
                    bool current = AlphaMarks.IsCurrent(mark);
                    if (report.Passed && current) ready++;
                    state = (report.Passed ? "PASS" : "FAIL") + " | " + file + " | "
                        + (mark == null ? "chưa đánh dấu" : current ? "đã đánh dấu bởi " + mark.by + " " + mark.on : "đã sửa sau khi duyệt, cần duyệt lại");
                    if (!report.Passed)
                        state += " | " + string.Join(", ", report.Rows.Where(r => r.Result == GateResult.Fail).Select(r => r.Check));
                }
                lines.Add(item.Id + " " + item.NameVi + " | " + state);
            }
            return "[Dravio] Art Alpha: " + ready + "/" + AlphaArtSpec.Items.Count + " model đạt và đã đánh dấu\n" + string.Join("\n", lines);
        }

        // Số ô điều khiển vừa đổi giữa chừng: dừng lượt vẽ này để IMGUI không báo lệch layout.
        void Redraw()
        {
            Repaint();
            GUIUtility.ExitGUI();
        }

        void HandleDrop()
        {
            var e = Event.current;
            if (e.type != EventType.DragUpdated && e.type != EventType.DragPerform) return;
            var model = DragAndDrop.objectReferences.OfType<GameObject>().FirstOrDefault();
            if (model == null) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (e.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                Select(model);
            }
            e.Use();
        }
    }
}
