// Human reviewed*
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NullGarel.Sandboxnator.Item;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Sandboxnator.UI;
namespace NullGarel.Sandboxnator.Entity;

/// <summary>
/// Inventory screen (PlayerInventoryMenu.tscn). Lists the 32 slots, lets the player move (drag), bookmark and
/// throw away stacks, and opens the creative item picker as an overlay panel.
/// The layout lives in the scene, this script only fills the lists and wires the buttons.
/// Every action is a request to the server through <see cref="PlayerItemSync"/>, the UI only mirrors the result.
/// </summary>
public partial class PlayerInventoryMenu : Control
{
    [Export] private PlayerItemSync _playerItemSync;

    [ExportCategory("Scenes")]
    /// <summary>
    /// Instanced once per inventory slot, must have an <see cref="InventorySlotRow"/> root.
    /// </summary>
    [Export] private PackedScene _slotRowScene;
    /// <summary>
    /// Instanced once per registered item in the creative panel, must have an <see cref="ItemSlotButton"/> root.
    /// </summary>
    [Export] private PackedScene _creativeEntryScene;

    [ExportCategory("Inventory panel")]
    [Export] private Container _slotList;
    [Export] private Button _creativeButton;
    [Export] private Button _closeButton;
    [Export] private Label _statusLabel;

    [ExportCategory("Creative panel")]
    [Export] private Control _creativePanel;
    [Export] private Container _creativeList;
    [Export] private Button _closeCreativeButton;
    [Export] private LineEdit _searchEdit;
    [Export] private CheckButton _fullStackToggle;

    public event Action OnCloseRequested;

    private readonly InventorySlotRow[] _rows = new InventorySlotRow[Inventory.SlotCount];
    private readonly List<(ItemSlotButton button, string searchText)> _creativeEntries = [];
    private bool _isBuilt;

    public override void _Ready()
    {
        Visible = false;
        _creativePanel.Visible = false;
        if (!IsMultiplayerAuthority()) return;

        BuildSlotRows();
        BuildCreativeEntries();
        // only the freshly instanced lists, the static buttons already got their sounds with the HUD.
        UiSoundManager.Instance?.TryInstallSounds(_slotList);
        UiSoundManager.Instance?.TryInstallSounds(_creativeList);

        _closeButton.Pressed += () => OnCloseRequested?.Invoke();
        _creativeButton.Pressed += () => SetCreativePanelVisible(!_creativePanel.Visible);
        _closeCreativeButton.Pressed += () => SetCreativePanelVisible(false);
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
        SetStatus(string.Empty);
        Refresh();
    }

    public void Close()
    {
        _searchEdit.ReleaseFocus();
        Visible = false;
    }

    #region Building
    private void BuildSlotRows()
    {
        for (int i = 0; i < Inventory.SlotCount; i++)
        {
            InventorySlotRow row = _slotRowScene.Instantiate<InventorySlotRow>();
            _slotList.AddChild(row);
            row.Setup(i);

            row.OnSelectPressed += slot =>
            {
                if (!_playerItemSync.Inventory.IsSlotEmpty(slot))
                    _playerItemSync.RequestSelectSlot(slot);
            };
            row.OnBookmarkPressed += _playerItemSync.RequestToggleBookmark;
            row.OnTrashPressed += _playerItemSync.RequestClearSlot;
            row.OnSwapRequested += _playerItemSync.RequestSwapSlots;

            _rows[i] = row;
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
            entry.SetSlotNumberText(string.Empty);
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
            _rows[i].Display(inventory.GetSlot(i), i == selectedSlot, inventory.GetHotbarIndexOfSlot(i));
    }

    private void SetCreativePanelVisible(bool visible)
    {
        _creativePanel.Visible = visible;
        if (!visible)
            _searchEdit.ReleaseFocus();
    }

    private void SetStatus(string text)
    {
        _statusLabel.Text = text;
        _statusLabel.Visible = !string.IsNullOrEmpty(text);
    }

    private void GiveItem(string itemId)
    {
        if (!_playerItemSync.Inventory.CanAccept(itemId))
        {
            SetStatus("Inventory is full.");
            return;
        }

        int amount = _fullStackToggle.ButtonPressed ? Inventory.GetMaxStackSize(itemId) : 1;
        SetStatus($"Added {amount}x {Inventory.GetDisplayName(itemId)}");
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
