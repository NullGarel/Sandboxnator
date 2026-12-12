using Godot;
namespace NullGarel.Sandboxnator.Item;

/// <summary>
/// Item data for a single dye colour. Every dye shares the same item scene and base properties,
/// only the id, name, icon and <see cref="DyeColor"/> differ.
/// Dyes are not meant to be authored one by one, see <see cref="Registry.GameRegistries.RegisterDye"/>.
/// </summary>
[GlobalClass]
public partial class DyeItemData : ItemData
{
    [ExportCategory("Dye")]
    [Export] public Color DyeColor { get; private set; } = Colors.White;

    /// <summary>
    /// Creates a copy of this dye data (used as a template) with its own identity and colour.
    /// </summary>
    public DyeItemData CreateVariant(string itemId, string itemName, Color color, Texture2D icon)
    {
        DyeItemData variant = (DyeItemData)Duplicate();
        variant.ItemId = itemId;
        variant.ItemName = itemName;
        variant.ItemIcon = icon;
        variant.DyeColor = color;
        return variant;
    }
}
