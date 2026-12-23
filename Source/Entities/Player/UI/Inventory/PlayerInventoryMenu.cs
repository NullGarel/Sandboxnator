/*
*   202612231530 (YMDHM)
*   DISCLAIMER: CLANKER GENERATED/MODIFIED/ASSISTED. POTENTIALLY SLOPPY CODE.
*   AGENT: CLAUDE CODE OPUS 5.6
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NullGarel.Sandboxnator.Item;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Sandboxnator.UI;
namespace NullGarel.Sandboxnator.Entity;

/// <summary>
/// Inventory screen (PlayerInventoryMenu.tscn), split in tabs like the settings menu. The inventory tab shows the 32 slots
/// (1-9 being the hotbar) and lets the player move (drag) and throw away stacks, the creative tab gives any registered item.
/// The layout lives in the scene, this script only fills the grids and wires the buttons.
/// Every action is a request to the server through <see cref="PlayerItemSync"/>, the UI only mirrors the result.
/// </summary>
public partial class PlayerInventoryMenu : Control
{
    [Export] private PlayerItemSync _playerItemSync;

    [ExportCategory("Scenes")]
    /// <summary>
    /// Instanced once per inventory slot, must have an <see cref="ItemSlotButton"/> root.
    /// </summary>
    [Export] private PackedScene _slotScene;
    /// <summary>
    /// Instanced once per registered item in the creative tab, must have an <see cref="ItemSlotButton"/> root.
    /// </summary>
    [Export] private PackedScene _creativeEntryScene;

    [ExportCategory("Inventory tab")]
    [Export] private Container _hotbarGrid;
    [Export] private Container _backpackGrid;

    [ExportCategory("Creative tab")]
    [Export] private Container _creativeList;
    [Export] private LineEdit _searchEdit;
    [Export] private CheckButton _fullStackToggle;
    /// <summary>
    /// Feedback of the last given item. The text it has in the scene is the hint shown until then.
    /// </summary>
    [Export] private Label _statusLabel;

    [ExportCategory("Footer")]
    [Export] private TextureRect _heldItemIcon;
    [Export] private Label _heldItemLabel;
    [Export] private string _emptyHandText = "Empty hand";
    /// <summary>
    /// Pressing it throws the held stack away, dropping a slot onto it throws that one instead.
    /// </summary>
    [Export] private InventoryTrashButton _trashButton;
    [Export] private Button _closeButton;

    public event Action OnCloseRequested;

    private readonly ItemSlotButton[] _slots = new ItemSlotButton[Inventory.SlotCount];
    private readonly List<(ItemSlotButton button, string searchText)> _creativeEntries = [];
    private string _statusHint;
    private bool _isBuilt;

    public override void _Ready()
    {
        Visible = false;
        if (!IsMultiplayerAuthority()) return;

        _statusHint = _statusLabel.Text;
        BuildSlots();
        BuildCreativeEntries();
        // only the freshly instanced slots, the static buttons already got their sounds with the HUD.
        UiSoundManager.Instance?.TryInstallSounds(_hotbarGrid);
        UiSoundManager.Instance?.TryInstallSounds(_backpackGrid);
        UiSoundManager.Instance?.TryInstallSounds(_creativeList);

        _closeButton.Pressed += () => OnCloseRequested?.Invoke();
        _trashButton.Pressed += () => _playerItemSync.RequestClearSlot(_playerItemSync.CurrentInventoryIndex);
        _trashButton.OnSlotDropped += _playerItemSync.RequestClearSlot;
        _searchEdit.TextChanged += FilterCreativeItems;

        _playerItemSync.OnInventoryChanged += Refresh;
        _isBuilt = true;
        Refresh();
    }

    public override void _ExitTree()
    {
        if (_isBuilt && IsInstanceValid(_playerItemSync))
            _playerItemSync.OnInventoryChanged -= Refresh;
    }

    public void Open()
    {
        Visible = true;
        _statusLabel.Text = _statusHint;
        Refresh();
    }

    public void Close()
    {
        _searchEdit.ReleaseFocus();
        Visible = false;
    }

    #region Building
    private void BuildSlots()
    {
        for (int i = 0; i < Inventory.SlotCount; i++)
        {
            int slotIndex = i;
            bool isHotbar = Inventory.IsHotbarSlot(slotIndex);

            ItemSlotButton slot = _slotScene.Instantiate<ItemSlotButton>();
            (isHotbar ? _hotbarGrid : _backpackGrid).AddChild(slot);
            slot.SlotIndex = slotIndex;
            slot.DragEnabled = true;
            // only the hotbar has keys to show.
            slot.SetSlotNumberText(isHotbar ? (slotIndex + 1).ToString() : string.Empty);

            slot.Pressed += () =>
            {
                if (!_playerItemSync.Inventory.IsSlotEmpty(slotIndex))
                    _playerItemSync.RequestSelectSlot(slotIndex);
            };
            slot.OnSwapRequested += _playerItemSync.RequestSwapSlots;

            _slots[i] = slot;
        }
    }

    private void BuildCreativeEntries()
    {
        IEnumerable<ItemData> items = GameRegistries.Instance.ItemRegistry.GetAllValues()
            .OrderBy(item => Inventory.GetDisplayName(item.ItemId), StringComparer.OrdinalIgnoreCase);

        foreach (ItemData item in items)
        {
            string itemId = item.ItemId;
            ItemSlotButton entry = _creativeEntryScene.Instantiate<ItemSlotButton>();
            _creativeList.AddChild(entry);
            entry.SetItem(itemId, 0);
            entry.Pressed += () => GiveItem(itemId);

            _creativeEntries.Add((entry, $"{Inventory.GetDisplayName(itemId)} {itemId}".ToLowerInvariant()));
        }
    }
    #endregion

    #region Behaviour
    private void Refresh()
    {
        if (!_isBuilt) return;

        Inventory inventory = _playerItemSync.Inventory;
        int selectedSlot = _playerItemSync.CurrentInventoryIndex;

        for (int i = 0; i < Inventory.SlotCount; i++)
        {
            _slots[i].SetStack(inventory.GetSlot(i));
            _slots[i].SetSelected(i == selectedSlot);
        }

        RefreshHeldItem(inventory.GetSlot(selectedSlot));
    }

    private void RefreshHeldItem(ItemStack stack)
    {
        // stays enabled with an empty hand, other slots can still be dropped onto it.
        if (stack == null)
        {
            _heldItemIcon.Texture = null;
            _heldItemLabel.Text = _emptyHandText;
            return;
        }

        string name = Inventory.GetDisplayName(stack.ItemId);
        _heldItemIcon.Texture = GameRegistries.Instance.ItemRegistry.Get(stack.ItemId).ItemIcon;
        _heldItemLabel.Text = stack.Amount > 1 ? $"{name} x{stack.Amount}" : name;
    }

    private void GiveItem(string itemId)
    {
        if (!_playerItemSync.Inventory.CanAccept(itemId))
        {
            _statusLabel.Text = "Inventory is full.";
            return;
        }

        int amount = _fullStackToggle.ButtonPressed ? Inventory.GetMaxStackSize(itemId) : 1;
        _statusLabel.Text = $"Added {amount}x {Inventory.GetDisplayName(itemId)}";
        _playerItemSync.RequestGiveItem(itemId, amount);
    }

    private void FilterCreativeItems(string filter)
    {
        string query = filter.Trim().ToLowerInvariant();
        foreach (var (button, searchText) in _creativeEntries)
            button.Visible = query.Length == 0 || searchText.Contains(query);
    }
    #endregion
}
