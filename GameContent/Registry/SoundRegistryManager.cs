// CLANKER GENERATED. POTENTIALLY SLOPPY CODE.
// Generated: 202612231508
// Agent/model: Claude Opus 5.6
using NullGarel.Sandboxnator.Item;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Util;
using NullGarel.Util.Log;

namespace NullGarel.Sandboxnator.Audio;

/// <summary>
/// Registers the sounds that can be played through the network, so only their IDs need to be sent.
/// </summary>
public class SoundRegistryManager : IRegistryManager
{
    public const string PlacementSuffix = "Placement";

    public void Register()
    {
        foreach (ItemData itemData in GameRegistries.Instance.ContentDatabase.Items)
        {
            if (itemData is not PlaceableItemData placeable || placeable.PlacementSound == null)
                continue;

            string soundId = GetPlacementSoundId(placeable.ItemId);
            NcLogger.Log($"Registering sound {soundId}", NcLogger.LogType.Register);
            GameRegistries.Instance.SoundRegistry.Register(soundId, placeable.PlacementSound);
        }
    }

    /// <summary>
    /// The item "Cube" has its placement sound registered as "CubePlacement".
    /// </summary>
    public static string GetPlacementSoundId(string itemId) => itemId + PlacementSuffix;
}
