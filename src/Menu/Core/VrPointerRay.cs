using UnityEngine;

namespace NonsenseMenu.Menu
{
    /// <summary>
    /// Shared VR laser ray. Built from the hand/controller transform only, so
    /// curling the index finger (trigger press) never shifts the pointer.
    /// </summary>
    internal static class VrPointerRay
    {
        internal static void Get(Transform hand, bool left, float playerScale,
            out Vector3 origin, out Vector3 direction)
        {
            float scale = Mathf.Max(0.05f, playerScale);
            origin = hand.position + hand.forward * (0.04f * scale);
            direction = hand.forward;
        }
    }
}
