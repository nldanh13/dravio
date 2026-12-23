using System.Collections.Generic;
using Dravio.Core.Skin;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Theme
{
    /// <summary>
    /// Lớp skin: màn và bộ dựng UI chỉ hỏi slot (<c>button.primary</c>, <c>icon.res.gold</c>…), không biết ảnh nào.
    /// Skin <c>placeholder</c> = hình tạm vẽ bằng code. Skin khác đọc <c>Resources/Skins/&lt;id&gt;/skin.txt</c> + PNG theo tên slot;
    /// chỉ ảnh đã duyệt (dòng <c>approve</c> khớp kích thước) mới được dùng, còn lại rơi về hình tạm và ghi vào <see cref="Rejected"/>.
    /// Đổi skin: <see cref="Load"/> rồi UiRoot.RebuildAll. Danh mục slot: Core/Skin/SkinCatalog, tài liệu Client/SKINS.md.
    /// </summary>
    public static class Skin
    {
        public const string PrefKey = "dravio.skin";

        public static string Id { get; private set; } = SkinCatalog.Placeholder;
        public static SkinManifest Manifest { get; private set; } = new SkinManifest();
        /// <summary>Hiện mã slot lên mọi chỗ thay được art (cho người làm art); áp khi dựng lại UI.</summary>
        #if UNITY_EDITOR
        public static bool ShowSlotNames;
        #else
        public static bool ShowSlotNames { get => false; set { } }
        #endif
        /// <summary>Ảnh có trong skin nhưng bị từ chối: "slot: lý do".</summary>
        public static readonly List<string> Rejected = new List<string>();

        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, SkinModel> Models = new Dictionary<string, SkinModel>();
        static System.Func<string, SkinApproval, SkinModel> _modelProvider;
        static readonly Dictionary<string, Color> Colors = new Dictionary<string, Color>();
        static readonly Dictionary<string, Font> Fonts = new Dictionary<string, Font>();

        public static bool IsPlaceholder => Id == SkinCatalog.Placeholder;

        /// <summary>placeholder + các id trong Resources/Skins/index.txt.</summary>
        public static List<string> Available()
        {
            var list = new List<string> { SkinCatalog.Placeholder };
            var index = Resources.Load<TextAsset>("Skins/index");
            if (index == null) return list;
            foreach (var raw in index.text.Split('\n'))
            {
                string id = raw.Trim();
                if (id.Length > 0 && id[0] != '#' && !list.Contains(id)) list.Add(id);
            }
            return list;
        }

        /// <summary>Gọi một lần lúc khởi động, trước khi dựng UI.</summary>
        public static void Init() => Load(PlayerPrefs.GetString(PrefKey, SkinCatalog.Placeholder), save: false);

#if UNITY_EDITOR
        const string V2Menu = "Dravio/Skin/Use Dravio V2";

        [UnityEditor.MenuItem(V2Menu, true)]
        static bool CanSelectV2() => !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Chọn dravio_v2 cho Editor; chỉ lưu khi mọi ảnh đã duyệt đều nạp được.</summary>
        [UnityEditor.MenuItem(V2Menu)]
        static void SelectV2()
        {
            if (!CanSelectV2()) return;
            string previous = Id;
            Load("dravio_v2", save: false);
            var missing = new List<string>();
            foreach (var slot in Manifest.Approvals.Keys)
                if (SkinCatalog.Get(slot)?.Kind != SlotKind.Model && Sprite(slot) == null) missing.Add(slot);
            int count = Manifest.Approvals.Count;
            if (Id != "dravio_v2" || count == 0 || missing.Count > 0 || Manifest.Errors.Count > 0)
            {
                Debug.LogWarning("[Dravio Skin] Preview unavailable. Slots: " + count +
                    ", missing: " + string.Join(", ", missing) + ", manifest errors: " + Manifest.Errors.Count);
                Load(previous, save: false);
                return;
            }
            PlayerPrefs.SetString(PrefKey, Id);
            PlayerPrefs.Save();
            Debug.Log("[Dravio Skin] dravio_v2: " + count + " approvals. Press Play to preview.");
        }
#endif

        public static void Load(string id, bool save = true)
        {
            Sprites.Clear();
            ClearModels();
            Colors.Clear();
            Fonts.Clear();
            Rejected.Clear();
            Id = string.IsNullOrEmpty(id) ? SkinCatalog.Placeholder : id;
            Manifest = new SkinManifest();
            if (!IsPlaceholder)
            {
                var text = Resources.Load<TextAsset>("Skins/" + Id + "/skin");
                if (text == null)
                {
                    Debug.LogWarning("[Skin] Không có Skins/" + Id + "/skin.txt, dùng hình tạm.");
                    Id = SkinCatalog.Placeholder;
                }
                else
                {
                    Manifest = SkinManifest.Parse(text.text);
                    foreach (var e in Manifest.Errors) Debug.LogWarning("[Skin " + Id + "] skin.txt dòng " + e);
                }
            }
            if (save)
            {
                PlayerPrefs.SetString(PrefKey, Id);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Ảnh đã duyệt của slot, hoặc null (dùng hình tạm).</summary>
        public static Sprite Sprite(string slot)
        {
            if (IsPlaceholder || slot == null) return null;
            if (Sprites.TryGetValue(slot, out var cached)) return cached;
            var sp = Resources.Load<Sprite>("Skins/" + Id + "/" + slot);
            if (sp != null)
            {
                string why = Manifest.Review(slot, (int)sp.rect.width, (int)sp.rect.height);
                if (why != null)
                {
                    Rejected.Add(slot + ": " + why);
                    Debug.LogWarning("[Skin " + Id + "] Bỏ " + slot + " (" + why + "), dùng hình tạm.");
                    sp = null;
                }
            }
            Sprites[slot] = sp;
            return sp;
        }

        /// <summary>Nguồn tùy chọn cho model đã duyệt ngoài Resources. Trả nguồn cũ để khôi phục khi kết thúc thử nghiệm.</summary>
        public static System.Func<string, SkinApproval, SkinModel> SetModelProvider(System.Func<string, SkinApproval, SkinModel> provider)
        {
            var previous = _modelProvider;
            ClearModels();
            _modelProvider = provider;
            return previous;
        }

        /// <summary>Drop cache-only assets under OS pressure. Live model views retain their own handles.
        /// Missing/rejected entries remain cached so this does not repeatedly probe rejected art.</summary>
        public static void TrimUnused()
        {
            var idle = new List<string>();
            foreach (var pair in Models)
                if (pair.Value != null && pair.Value.CacheOnly) idle.Add(pair.Key);
            foreach (string key in idle)
            {
                var model = Models[key];
                Models.Remove(key);
                model.Release();
            }
            idle.Clear();
            foreach (var pair in Sprites)
                if (pair.Value != null) idle.Add(pair.Key);
            foreach (string key in idle) Sprites.Remove(key);
        }

        static void ClearModels()
        {
            foreach (var model in Models.Values) model?.Release();
            Models.Clear();
        }

        /// <summary>FBX cục bộ được ưu tiên. Lỗi tải, sai slot hoặc sai ngân sách đều quay về mô hình dựng bằng code.</summary>
        public static SkinModel Model(string slot)
        {
            if (IsPlaceholder || slot == null || SkinCatalog.Get(slot)?.Kind != SlotKind.Model) return null;
            if (Models.TryGetValue(slot, out var cached)) return cached;
            SkinModel m = null;
            string path = "Skins/" + Id + "/" + slot;
            var prefab = Resources.Load<GameObject>(path);
            if (prefab != null)
                m = new SkinModel { Slot = slot, Prefab = prefab, Clips = Resources.LoadAll<AnimationClip>(path) };
            else if (_modelProvider != null && Manifest.Approvals.TryGetValue(slot, out var approval))
            {
                try { m = _modelProvider(Id, approval); }
                catch (System.Exception e) { RejectModel(slot, e.Message); }
            }
            if (m != null)
            {
                m.Retain();
                m.Tris = m.Prefab != null ? SkinModel.CountTris(m.Prefab) : 0;
                string why = m.Slot == slot ? Manifest.ReviewModel(slot, m.Tris) : "wrong_slot";
                if (why != null)
                {
                    RejectModel(slot, why + " (" + m.Tris + " tam giác LOD0)");
                    m.Release();
                    m = null;
                }
            }
            Models[slot] = m;
            return m;
        }

        static void RejectModel(string slot, string reason)
        {
            Rejected.Add(slot + ": " + reason);
            Debug.LogWarning("[Skin " + Id + "] Bỏ model " + slot + " (" + reason + "), dùng mô hình dựng bằng code.");
        }

        /// <summary>Font của skin (<c>font.*</c>, tệp trong Resources/Fonts), hoặc null (dùng font tạm).</summary>
        public static Font Font(string key)
        {
            if (Fonts.TryGetValue(key, out var cached)) return cached;
            Font font = null;
            if (Manifest.Fonts.TryGetValue(key, out var name))
            {
                font = Resources.Load<Font>("Fonts/" + name);
                if (font == null) Debug.LogWarning("[Skin " + Id + "] Không có Resources/Fonts/" + name + ", dùng font tạm.");
            }
            Fonts[key] = font;
            return font;
        }

        /// <summary>Cỡ chữ sp của skin (<c>size.*</c>), hoặc token mặc định.</summary>
        public static int Size(string key, int fallback) => Manifest.Sizes.TryGetValue(key, out int sp) ? sp : fallback;

        /// <summary>Màu trong bảng màu của skin (<c>color.*</c>, <c>tint.*</c>), hoặc mặc định của bản tạm.</summary>
        public static Color Palette(string key, Color fallback)
        {
            if (IsPlaceholder) return fallback;
            if (Colors.TryGetValue(key, out var c)) return c;
            c = Manifest.Palette.TryGetValue(key, out var hex) && ColorUtility.TryParseHtmlString(hex, out var parsed) ? parsed : fallback;
            Colors[key] = c;
            return c;
        }

        /// <summary>
        /// Gắn ảnh của slot vào Image nếu skin có (9-slice khi có border, giữ tỉ lệ với icon/chân dung), tô theo
        /// <c>tint.&lt;slot&gt;</c>. Trả false khi dùng hình tạm (người gọi giữ hình vẽ bằng code).
        /// </summary>
        public static bool Apply(Image img, string slot)
        {
            if (img == null) return false;
            if (ShowSlotNames) SlotLabel.Attach(img.rectTransform, slot);
            var sp = Sprite(slot);
            if (sp == null) return false;
            img.sprite = sp;
            bool sliced = sp.border != Vector4.zero;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            var kind = SkinCatalog.Get(slot)?.Kind;
            img.preserveAspect = !sliced && kind != SlotKind.Background;
            img.color = Palette("tint." + slot, Color.white);
            return true;
        }
    }

    /// <summary>Model 3D đã duyệt của một slot skin: prefab nhập từ FBX, số tam giác LOD0 và các clip đi kèm.</summary>
    public sealed class SkinModel
    {
        public string Slot;
        public GameObject Prefab;
        public int Tris;
        public AnimationClip[] Clips;

        // Cache và mỗi ModelView giữ một tham chiếu. Đổi skin khi view cũ còn sống không được nhả bundle sớm.
        public System.Action OnRelease;
        int _users;
        internal bool CacheOnly => _users == 1;
        internal void Retain() => _users++;
        internal void Release()
        {
            if (_users == 0 || --_users != 0) return;
            var release = OnRelease;
            OnRelease = null;
            release?.Invoke();
        }

        /// <summary>Clip có tên kết thúc bằng <paramref name="suffix"/> (<c>QWL@idle</c>, <c>idle</c>…), hoặc null.</summary>
        public AnimationClip Clip(string suffix)
        {
            if (Clips == null) return null;
            foreach (var c in Clips)
                if (c != null && !c.name.StartsWith("__preview", System.StringComparison.Ordinal)
                    && c.name.EndsWith(suffix, System.StringComparison.OrdinalIgnoreCase)) return c;
            return null;
        }

        /// <summary>Tam giác của LOD0 (cả mesh thường và skinned); không cần bật Read/Write khi nhập.</summary>
        public static int CountTris(GameObject root) => CountTris(LevelZero(root));

        // Đếm cả phần không thuộc nhóm LOD, kể cả khi FBX có nhiều nhóm rời.
        internal static HashSet<Renderer> LevelZero(GameObject root)
        {
            var renderers = new HashSet<Renderer>(root.GetComponentsInChildren<Renderer>(true));
            var first = new HashSet<Renderer>();
            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                if (!group.enabled || group.lodCount == 0) continue;
                var levels = group.GetLODs();
                first.UnionWith(levels[0].renderers);
                foreach (var level in levels) renderers.ExceptWith(level.renderers);
            }
            renderers.UnionWith(first);
            renderers.Remove(null);
            return renderers;
        }

        internal static int CountTris(IEnumerable<Renderer> renderers)
        {
            long n = 0;
            foreach (var r in renderers)
            {
                Mesh mesh = null;
                if (r is SkinnedMeshRenderer smr) mesh = smr.sharedMesh;
                else if (r != null) { var mf = r.GetComponent<MeshFilter>(); if (mf != null) mesh = mf.sharedMesh; }
                if (mesh == null) continue;
                for (int i = 0; i < mesh.subMeshCount; i++)
                    if (mesh.GetTopology(i) == MeshTopology.Triangles) n += mesh.GetIndexCount(i) / 3;
            }
            return (int)System.Math.Min(n, int.MaxValue);
        }
    }

    /// <summary>Nhãn mã slot (chế độ "Slot" của thanh Dev): chữ nhỏ vàng trên nền đen, không chặn chạm, không chiếm layout.</summary>
    public sealed class SlotLabel : MonoBehaviour
    {
        public string Slot;

        public static void Attach(RectTransform target, string slot)
        {
            if (target.Find("SkinSlot") != null) return;
            var go = new GameObject("SkinSlot", typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(target, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = Vector2.zero;
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            go.AddComponent<SlotLabel>().Slot = slot;
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.75f);
            bg.raycastTarget = false;
            var tgo = new GameObject("Text", typeof(RectTransform));
            tgo.layer = 5;
            var trt = (RectTransform)tgo.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(2, 0);
            trt.offsetMax = new Vector2(-2, 0);
            var t = tgo.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 9;
            t.color = new Color(1f, 0.87f, 0.3f);
            t.text = slot;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            rt.sizeDelta = new Vector2(t.preferredWidth + 4, 12);
        }
    }
}
