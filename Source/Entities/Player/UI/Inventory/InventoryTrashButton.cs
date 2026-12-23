/*
*   202612231530 (YMDHM)
*   DISCLAIMER: CLANKER GENERATED/MODIFIED/ASSISTED. POTENTIALLY SLOPPY CODE.
*   AGENT: CLAUDE CODE OPUS 5.6
*/
using System;
using Godot;
namespace NullGarel.Sandboxnator.Entity;

/// <summary>
/// A button that also accepts inventory slots (<see cref="ItemSlotButton"/>) dropped onto it.
/// </summary>
public partial class InventoryTrashButton : Button
{
    public event Action<int> OnSlotDropped;

    public override bool _CanDropData(Vector2 atPosition, Variant data)
        => ItemSlotButton.TryGetDraggedSlot(data, out _);

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (ItemSlotButton.TryGetDraggedSlot(data, out int slot))
            OnSlotDropped?.Invoke(slot);
    }
}
