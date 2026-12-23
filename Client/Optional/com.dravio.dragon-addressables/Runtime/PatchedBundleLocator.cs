using System;
using Dravio.Core.Patching;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace Dravio.DragonAddressables
{
    /// <summary>
    /// Points a remote AssetBundle location at the copy that PatchDownloader already fetched with
    /// HTTP Range resume and verified by SHA-256. Addressables then loads from disk and never starts
    /// its own non-resumable download. A bundle that is not verified yet keeps its original id.
    /// </summary>
    static class PatchedBundleLocator
    {
        static Func<IResourceLocation, string> _previous;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            _previous = Addressables.InternalIdTransformFunc;
            Addressables.InternalIdTransformFunc = Transform;
            Application.quitting -= Uninstall;
            Application.quitting += Uninstall;
        }

        static void Uninstall()
        {
            if (Addressables.InternalIdTransformFunc == (Func<IResourceLocation, string>)Transform)
                Addressables.InternalIdTransformFunc = _previous;
        }

        static string Transform(IResourceLocation location)
        {
            string id = _previous != null ? _previous(location) : location.InternalId;
            if (id == null || !id.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return id;
            return PatchedFiles.TryLocal(PatchedFiles.FileName(id), out var local) ? local : id;
        }
    }
}
