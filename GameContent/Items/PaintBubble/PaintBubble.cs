using Godot;
using NullGarel.Sandboxnator.Placeables;
using NullGarel.Util.GodotHelpers;
using NullGarel.Util.Log;
using System.Linq;

namespace NullGarel.Sandboxnator.Item;

/// <summary>
/// An item that paints <see cref="Placeable"/> items with the <see cref="Paintable"/> component.
/// Each colour is its own item, the colour comes from the held item's <see cref="DyeItemData"/>.
/// </summary>
public partial class PaintBubble : BaseItem
{
    [Export] private MeshInstance3D _bubble;

    private Color DyeColor => itemData is DyeItemData dye ? dye.DyeColor : Colors.White;

    public override void _EnterTree()
    {
        _bubble.ChangeMeshColor(DyeColor);
    }

    public override void UseItem(ItemUsageArgs args)
    {
        if (!args.IsPrimaryUse)
            return;

        var hitObject = ItemUser.rayCast.GetCollider();
        if (hitObject is not Placeable hitPlaceable)
            return;

        var paintable = hitPlaceable.componentHolder
            .GetChildren()
            .OfType<Paintable>()
            .FirstOrDefault();

        if (paintable == null)
        {
            NcLogger.Log($"Missing paintable component in {hitPlaceable.Name}");
            return;
        }

        paintable.TriggerPaint(DyeColor);
    }
}
