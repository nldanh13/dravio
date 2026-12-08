using System.Collections.Generic;
using UnityEngine;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Mã phần tử UX08 trên node lá (H08 §10). Kiểm thử tự động tìm node theo mã này,
    /// không theo tên GameObject hay đường dẫn cây. Phần tử lặp thêm chỉ số: hatch.slot[2].
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UxId : MonoBehaviour
    {
        [SerializeField] string value;

        public string Value
        {
            get => value;
            set => this.value = value;
        }

        public static UxId Find(Transform root, string id)
        {
            foreach (var u in root.GetComponentsInChildren<UxId>(true))
                if (u.value == id) return u;
            return null;
        }

        public static List<UxId> All(Transform root, bool includeInactive = false)
        {
            return new List<UxId>(root.GetComponentsInChildren<UxId>(includeInactive));
        }

        public static void Tag(GameObject go, string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            var u = go.GetComponent<UxId>();
            if (u == null) u = go.AddComponent<UxId>();
            u.value = id;
        }
    }
}
