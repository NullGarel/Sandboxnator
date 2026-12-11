// Human reviewed*
using System;
using Godot;
using NullGarel.Sandboxnator.Item;
namespace NullGarel.Sandboxnator.Entity;

/// <summary>
/// One line of the inventory list (InventorySlotRow.tscn): the slot itself plus its hotbar and trash buttons.
/// </summary>
public partial class InventorySlotRow : Control
{
    [Export] private ItemSlotButton _slotButton;
    [Export] private Button _bookmarkButton;
    [Export] private Button _trashButton;

    [ExportCategory("Texts")]
    [Export] private string _notBookmarkedText = "+";
    /// <summary>
    /// {0} is replaced by the hotbar position (1-9).
    /// </summary>
    [Export] private string _bookmarkedTextFormat = "#{0}";

    public int SlotIndex { get; private set; } = Inventory.NoSlot;

    public event Action<int> OnSelectPressed;
    public event Action<int> OnBookmarkPressed;
    public event Action<int> OnTrashPressed;
    /// <summary>
    /// (from, to) slot indices.
    /// </summary>
    public event Action<int, int> OnSwapRequested;

    public override void _Ready()
    {
        _slotButton.Pressed += () => OnSelectPressed?.Invoke(SlotIndex);
        _slotButton.OnSwapRequested += (from, to) => OnSwapRequested?.Invoke(from, to);
        _bookmarkButton.Pressed += () => OnBookmarkPressed?.Invoke(SlotIndex);
        _trashButton.Pressed += () => OnTrashPressed?.Invoke(SlotIndex);
    }

    public void Setup(int slotIndex)
    {
        SlotIndex = slotIndex;
        _slotButton.SlotIndex = slotIndex;
        _slotButton.DragEnabled = true;
        _slotButton.SetSlotNumberText((slotIndex + 1).ToString());
    }

    /// <param name="hotbarIndex">0-based hotbar position, or -1 when not bookmarked.</param>
    public void Display(ItemStack stack, bool isSelected, int hotbarIndex)
    {
        bool hasItem = stack != null && !stack.IsEmpty;

        _slotButton.SetStack(stack);
        _slotButton.SetSelected(hasItem && isSelected);

        _bookmarkButton.Disabled = !hasItem;
        _bookmarkButton.Text = hotbarIndex >= 0 ? string.Format(_bookmarkedTextFormat, hotbarIndex + 1) : _notBookmarkedText;
        _bookmarkButton.TooltipText = hotbarIndex >= 0 ? "Remove from the hotbar" : "Add to the hotbar";
        _trashButton.Disabled = !hasItem;
    }
}
