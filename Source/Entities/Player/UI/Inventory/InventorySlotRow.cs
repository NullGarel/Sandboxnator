// Human reviewed*
using System;
using Godot;
using NullGarel.Sandboxnator.Item;
namespace NullGarel.Sandboxnator.Entity;

/// <summary>
/// One line of the inventory list (InventorySlotRow.tscn): the slot itself plus its trash button.
/// </summary>
public partial class InventorySlotRow : Control
{
    [Export] private ItemSlotButton _slotButton;
    [Export] private Button _trashButton;
    /// <summary>
    /// Optional, only visible on the rows that are part of the hotbar (slots 1-9).
    /// </summary>
    [Export] private Control _hotbarMarker;

    public int SlotIndex { get; private set; } = Inventory.NoSlot;

    public event Action<int> OnSelectPressed;
    public event Action<int> OnTrashPressed;
    /// <summary>
    /// (from, to) slot indices.
    /// </summary>
    public event Action<int, int> OnSwapRequested;

    public override void _Ready()
    {
        _slotButton.Pressed += () => OnSelectPressed?.Invoke(SlotIndex);
        _slotButton.OnSwapRequested += (from, to) => OnSwapRequested?.Invoke(from, to);
        _trashButton.Pressed += () => OnTrashPressed?.Invoke(SlotIndex);
    }

    public void Setup(int slotIndex)
    {
        SlotIndex = slotIndex;
        _slotButton.SlotIndex = slotIndex;
        _slotButton.DragEnabled = true;
        _slotButton.SetSlotNumberText((slotIndex + 1).ToString());

        if (_hotbarMarker != null)
            _hotbarMarker.Visible = Inventory.IsHotbarSlot(slotIndex);
    }

    /// <param name="isSelected">Whether this is the selected slot, highlighted even when empty (empty hand).</param>
    public void Display(ItemStack stack, bool isSelected)
    {
        bool hasItem = stack != null && !stack.IsEmpty;

        _slotButton.SetStack(stack);
        _slotButton.SetSelected(isSelected);
        _trashButton.Disabled = !hasItem;
    }
}
