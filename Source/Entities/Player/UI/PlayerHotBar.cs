// Human reviewed*
using System;
using Godot;
using NullGarel.Sandboxnator.Item;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Sandboxnator.UI;
namespace NullGarel.Sandboxnator.Entity;

/// <summary>
/// Shows the hotbar bookmarks. Each cell (HotbarSlot.tscn) is a shortcut to an inventory slot, tapping it equips that slot.
/// </summary>
public partial class PlayerHotBar : Control
{
    [Export] private PlayerItemSync _playerItemSync;
    [Export] private TextureRect _activeItemIcon;
    /// <summary>
    /// Shown only when the held item isn't bookmarked, so there's always feedback of what's in hand.
    /// </summary>
    [Export] private Control _activeItemContainer;
    /// <summary>
    /// Where the hotbar cells get instanced.
    /// </summary>
    [Export] private Container _slotsContainer;
    /// <summary>
    /// Instanced once per hotbar position, must have an <see cref="ItemSlotButton"/> root.
    /// </summary>
    [Export] private PackedScene _hotbarSlotScene;
    /// <summary>
    /// Opens the inventory, mainly for touch screens.
    /// </summary>
    [Export] private Button _inventoryButton;

    public event Action OnInventoryButtonPressed;

    private readonly ItemSlotButton[] _cells = new ItemSlotButton[Inventory.HotbarSize];

    public override void _Ready()
    {
        if (!IsMultiplayerAuthority()) return;

        BuildCells();
        _playerItemSync.OnItemEquipped += UpdateActiveItemIcon;
        _playerItemSync.OnInventoryChanged += Refresh;
        UpdateActiveItemIcon(_playerItemSync.CurrentItemId);
        Refresh();
    }

    public override void _ExitTree()
    {
        if (!IsInstanceValid(_playerItemSync)) return;
        _playerItemSync.OnItemEquipped -= UpdateActiveItemIcon;
        _playerItemSync.OnInventoryChanged -= Refresh;
    }

    private void BuildCells()
    {
        for (int i = 0; i < Inventory.HotbarSize; i++)
        {
            int hotbarIndex = i;
            ItemSlotButton cell = _hotbarSlotScene.Instantiate<ItemSlotButton>();
            _slotsContainer.AddChild(cell);
            cell.SetSlotNumberText((i + 1).ToString());
            cell.Pressed += () => _playerItemSync.RequestSelectHotbar(hotbarIndex);
            _cells[i] = cell;
        }

        _inventoryButton.Pressed += () => OnInventoryButtonPressed?.Invoke();

        // only the freshly instanced cells, the scene's own buttons already got their sounds with the HUD.
        UiSoundManager.Instance?.TryInstallSounds(_slotsContainer);
    }

    private void Refresh()
    {
        Inventory inventory = _playerItemSync.Inventory;
        int selectedSlot = _playerItemSync.CurrentInventoryIndex;

        for (int i = 0; i < Inventory.HotbarSize; i++)
        {
            int slot = inventory.GetBookmark(i);
            _cells[i].SetStack(inventory.GetSlot(slot));
            _cells[i].SetSelected(slot != Inventory.NoSlot && slot == selectedSlot);
        }

        bool heldIsBookmarked = inventory.GetHotbarIndexOfSlot(selectedSlot) >= 0;
        _activeItemContainer.Visible = !heldIsBookmarked && !string.IsNullOrEmpty(_playerItemSync.CurrentItemId);
    }

    private void UpdateActiveItemIcon(string itemID)
    {
        bool hasItem = !string.IsNullOrEmpty(itemID) && GameRegistries.Instance.ItemRegistry.Contains(itemID);
        _activeItemIcon.Texture = hasItem ? GameRegistries.Instance.ItemRegistry.Get(itemID).ItemIcon : null;
        Refresh();
    }
}
