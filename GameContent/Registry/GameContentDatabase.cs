using Godot;
using Godot.Collections;
using NullGarel.Sandboxnator.Entity.PlayerCosmetics;
using NullGarel.Sandboxnator.Item;

namespace NullGarel.Sandboxnator.Registry;

[GlobalClass]
public partial class GameContentDatabase : Resource
{
    [Export] public Array<ItemData> Items { get; private set; }
    [Export] public Array<PlayerFaceData> PlayerFaces { get; private set; }
    [Export] public Texture2D BuildingPallete { get; private set; }
    /// <summary>
    /// Base data every dye is copied from, see <see cref="GameRegistries.RegisterDye"/>.
    /// Keep it out of <see cref="Items"/> so it doesn't get registered as an item itself.
    /// </summary>
    [Export] public DyeItemData DyeTemplate { get; private set; }
}