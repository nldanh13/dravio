using System;
using System.IO;
using UnityEngine;

namespace Dravio.App.Patching
{
    /// <summary>Bytes available to this app at <paramref name="path"/>, or -1 when the OS will not say.</summary>
    static class FreeSpace
    {
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern long DravioFreeDiskBytes(string path);
#endif

        public static long Bytes(string path)
        {
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                using (var stat = new AndroidJavaObject("android.os.StatFs", path))
                    return stat.Call<long>("getAvailableBytes");
#elif UNITY_IOS && !UNITY_EDITOR
                return DravioFreeDiskBytes(path);
#else
                var root = Path.GetPathRoot(Path.GetFullPath(path));
                return string.IsNullOrEmpty(root) ? -1 : new DriveInfo(root).AvailableFreeSpace;
#endif
            }
            catch (Exception)
            {
                return -1;
            }
        }
    }
}
