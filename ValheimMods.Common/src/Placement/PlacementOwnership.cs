using System.Collections.Generic;
using UnityEngine;

namespace ValheimMods.Common.Placement;

internal static class PlacementOwnership
{
    private const float ReclaimDelay = 2f;

    private static readonly Dictionary<ZNetView, float> _lastClaims = new Dictionary<ZNetView, float>();

    /// <summary>
    /// Returns whether the object is locally owned, first claiming it like vanilla interactions do
    /// (<c>Fireplace.Interact</c>, <c>CookingStation.CookItem</c>). Valheim leaves ownership with whichever peer
    /// loaded the area first, often another connected player or the dedicated server, so only claiming lets this
    /// client run the transfer. Callers must exclude objects another player is actively using, such as open
    /// containers, before calling. Background (hover/preview) claims of the same object are throttled so two
    /// players at one station do not trade ownership every frame; an explicit interaction always claims.
    /// </summary>
    internal static bool TryAcquire(ZNetView networkView, bool interaction = false)
    {
        if (networkView == null || !networkView.IsValid())
        {
            return false;
        }

        if (networkView.IsOwner())
        {
            return true;
        }

        if (networkView.GetZDO() == null)
        {
            return false;
        }

        float now = Time.realtimeSinceStartup;

        if (!interaction && _lastClaims.TryGetValue(networkView, out float last) && now - last < ReclaimDelay)
        {
            return false;
        }

        if (_lastClaims.Count > 200)
        {
            _lastClaims.Clear();
        }

        _lastClaims[networkView] = now;
        networkView.ClaimOwnership();

        return networkView.IsOwner();
    }
}