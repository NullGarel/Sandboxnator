// Human reviewed*
using System;
using Godot;
using Godot.Collections;
using NullGarel.Sandboxnator.Item;
using NullGarel.Sandboxnator.Registry;
namespace NullGarel.Sandboxnator.Entity;

/// <summary>
/// A clickable/tappable item cell. The layout lives in the scene (ItemSlotRow.tscn, HotbarSlot.tscn),
/// this script only fills it with data. Labels left empty in the inspector are simply not used.
/// </summary>
public partial class ItemSlotButton : Button
{
    private const string DragSlotKey = "InventorySlot";

    [ExportCategory("Nodes")]
    [Export] private TextureRect _icon;
    [Export] private Label _nameLabel;
    [Export] private Label _idLabel;
    [Export] private Label _amountLabel;
    /// <summary>
    /// The slot number in the inventory, or the key number in the hotbar. Hidden when it has no text.
    /// </summary>
    [Export] private Label _slotNumberLabel;

    [ExportCategory("Looks")]
    /// <summary>
    /// Replaces the normal/hover styles while this slot holds the equipped item.
    /// </summary>
    [Export] private StyleBox _selectedStyle;
    [Export(PropertyHint.Range, "0,1")] private float _emptyOpacity = 0.45f;
    [Export] private string _emptyName = "-";

    public int SlotIndex { get; set; } = Inventory.NoSlot;

    /// <summary>
    /// Allows dragging this slot onto another one to swap them.
    /// </summary>
    public bool DragEnabled { get; set; }

    /// <summary>
    /// (from, to) slot indices, raised when another slot is dropped onto this one.
    /// </summary>
    public event Action<int, int> OnSwapRequested;

    private bool _hasItem;

    /// <summary>
    /// Shows an inventory stack, or an empty cell when <paramref name="stack"/> is null.
    /// </summary>
    public void SetStack(ItemStack stack)
    {
        if (stack == null || stack.IsEmpty)
        {
            SetItem(null, 0);
            return;
        }

        SetItem(stack.ItemId, stack.Amount);
    }

    /// <summary>
    /// Shows an item from the registry, the amount is hidden when it's 1 or less.
    /// </summary>
    public void SetItem(string itemId, int amount)
    {
        _hasItem = !string.IsNullOrEmpty(itemId) && GameRegistries.Instance.ItemRegistry.Contains(itemId);
        ItemData data = _hasItem ? GameRegistries.Instance.ItemRegistry.Get(itemId) : null;

        SelfModulate = new Color(1, 1, 1, _hasItem ? 1f : _emptyOpacity);
        TooltipText = _hasItem ? $"{Inventory.GetDisplayName(itemId)} ({itemId})" : string.Empty;

        if (_icon != null)
            _icon.Texture = data?.ItemIcon;

        if (_amountLabel != null)
            _amountLabel.Text = _hasItem && amount > 1 ? $"x{amount}" : string.Empty;

        if (_nameLabel != null)
            _nameLabel.Text = _hasItem ? Inventory.GetDisplayName(itemId) : _emptyName;

        if (_idLabel != null)
            _idLabel.Text = _hasItem ? itemId : string.Empty;
    }

    public void SetSlotNumberText(string text)
    {
        if (_slotNumberLabel == null) return;

        _slotNumberLabel.Text = text;
        _slotNumberLabel.Visible = !string.IsNullOrEmpty(text);
    }

    public void SetSelected(bool selected)
    {
        if (selected && _selectedStyle != null)
        {
            AddThemeStyleboxOverride("normal", _selectedStyle);
            AddThemeStyleboxOverride("hover", _selectedStyle);
        }
        else
        {
            RemoveThemeStyleboxOverride("normal");
            RemoveThemeStyleboxOverride("hover");
        }
    }

    #region Drag and drop
    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (!DragEnabled || !_hasItem || SlotIndex == Inventory.NoSlot)
            return default;

        if (_icon != null)
        {
            Vector2 size = _icon.Size;
            TextureRect preview = new()
            {
                Texture = _icon.Texture,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = size,
                Position = -size / 2f,
            };
            Control previewRoot = new();
            previewRoot.AddChild(preview);
            SetDragPreview(previewRoot);
        }

        return new Dictionary { { DragSlotKey, SlotIndex } };
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        return DragEnabled && TryGetDraggedSlot(data, out _);
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (TryGetDraggedSlot(data, out int fromSlot) && fromSlot != SlotIndex)
            OnSwapRequested?.Invoke(fromSlot, SlotIndex);
    }

    /// <summary>
    /// Reads the slot index out of a drag started by <see cref="_GetDragData"/>, for anything a slot can be dropped onto.
    /// </summary>
    public static bool TryGetDraggedSlot(Variant data, out int slot)
    {
        slot = Inventory.NoSlot;
        if (data.VariantType != Variant.Type.Dictionary)
            return false;

        Dictionary dragData = data.AsGodotDictionary();
        if (!dragData.ContainsKey(DragSlotKey))
            return false;

        slot = dragData[DragSlotKey].AsInt32();
        return true;
    }
    #endregion
}
