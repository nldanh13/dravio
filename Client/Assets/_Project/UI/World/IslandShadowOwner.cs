using UnityEngine;

namespace Dravio.UI.World
{
    internal sealed class IslandShadowOwner : MonoBehaviour
    {
        internal Mesh Owned;
        void OnDestroy() { if (Owned != null) Destroy(Owned); }
    }
}
