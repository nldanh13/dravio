using System;
using Dravio.Core.Skin;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]

namespace Dravio.DragonAddressables
{
    /// <summary>Một địa chỉ cho cả FBX và các clip con, không phụ thuộc vào tên clip khi tải.</summary>
    public sealed class DragonModelPack : ScriptableObject
    {
        public string SkinId, Slot, Sha256;
        public GameObject Prefab;
        public AnimationClip[] Clips;
        public static string Key(string skin, string slot) => "dravio/skins/" + skin + "/" + slot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            Skin.SetModelProvider(Load);
            Application.quitting -= Uninstall;
            Application.quitting += Uninstall;
        }

        static void Uninstall() => Skin.SetModelProvider(null);

        static bool Local(IResourceLocation location)
        {
            string path = Addressables.ResourceManager.TransformInternalId(location);
            if (Uri.TryCreate(path, UriKind.Absolute, out var uri) && !uri.IsFile
                && !path.StartsWith("jar:file:", StringComparison.OrdinalIgnoreCase)) return false;
            if (location.HasDependencies)
                foreach (var dependency in location.Dependencies)
                    if (!Local(dependency)) return false;
            return true;
        }

        // Skin.Model đồng bộ. Chỉ đọc bundle đã đóng kèm game hoặc Asset Database trong Editor.
        static SkinModel Load(string skin, SkinApproval approval)
        {
            if (!approval.Slot.StartsWith("model.dragon.", StringComparison.Ordinal)) return null;
            string key = Key(skin, approval.Slot);
            var lookup = Addressables.LoadResourceLocationsAsync(key, typeof(DragonModelPack));
            try
            {
                var locations = lookup.WaitForCompletion();
                if (locations == null || locations.Count != 1 || !Local(locations[0]))
                    throw new InvalidOperationException("Thiếu hoặc trùng địa chỉ cục bộ " + key);
                var handle = Addressables.LoadAssetAsync<DragonModelPack>(locations[0]);
                try
                {
                    var pack = handle.WaitForCompletion();
                    if (pack == null || pack.SkinId != skin || pack.Slot != approval.Slot || pack.Sha256 != approval.Sha256)
                        throw new InvalidOperationException("Gói không khớp bản duyệt " + key);
                    return new SkinModel {
                        Slot = pack.Slot, Prefab = pack.Prefab, Clips = pack.Clips,
                        OnRelease = () => { if (handle.IsValid()) Addressables.Release(handle); }
                    };
                }
                catch
                {
                    if (handle.IsValid()) Addressables.Release(handle);
                    throw;
                }
            }
            finally { if (lookup.IsValid()) Addressables.Release(lookup); }
        }
    }
}
