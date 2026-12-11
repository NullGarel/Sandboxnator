// Human reviewed*
using System;
using Godot;
using Godot.Collections;
using NullGarel.Sandboxnator.Item;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Util.ComponentSystem;
using NullGarel.Util.Log;

namespace NullGarel.Sandboxnator.Entity;

/// <summary>
/// Component responsible for item synchronization and inventory logic.
/// The server owns the inventory, the owning client only receives a mirror of it and sends requests.
/// </summary>
public partial class PlayerItemSync : AbstractComponent<Player>
{
    [Export]
    private Inventory _inventory;
    private int _inventoryIndex;
    public event Action<string> OnItemEquipped;

    /// <summary>
    /// Raised on the owning client whenever its inventory mirror, bookmarks or selected slot change.
    /// </summary>
    public event Action OnInventoryChanged;

    private string _currentItemId = string.Empty;
    public Inventory Inventory => _inventory;
    public ItemStack CurrentItemStack => _inventory.GetSlot(_inventoryIndex);
    public int CurrentInventoryIndex => _inventoryIndex;

    [Export]
    public string CurrentItemId
    {
        get => _currentItemId;
        set
        {
            if (_currentItemId == value)
                return;

            _currentItemId = value;
            OnItemEquipped?.Invoke(_currentItemId);
        }
    }

    // never null, items read it as soon as their model gets instantiated.
    private Dictionary _activeItemState = [];

    public Dictionary ActiveItemState
    {
        get => _activeItemState;
        set
        {
            if (_activeItemState == value)
                return;

            _activeItemState = value;
        }
    }

    private int OwnerId => ComponentParent.componentHolder.EntityId;
    private bool IsLocalOwner => Multiplayer.GetUniqueId() == OwnerId;

    public override void _Ready()
    {
        SetMultiplayerAuthority(1);

        if (!string.IsNullOrEmpty(_currentItemId))
        {
            OnItemEquipped?.Invoke(_currentItemId);
        }
        else if (Multiplayer.IsServer())
        {
            SelectFirstAvailableItem();
        }

        if (Multiplayer.IsServer())
        {
            Multiplayer.PeerConnected += OnPeerConnected;
        }
        else if (IsLocalOwner)
        {
            // the server instance of this player already exists by the time it gets spawned here.
            RpcId(1, nameof(ServerBoundRequestInventorySync));
        }
    }

    public override void _ExitTree()
    {
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.IsServer())
            Multiplayer.PeerConnected -= OnPeerConnected;
    }

    private void SelectFirstAvailableItem()
    {
        for (int i = 0; i < Inventory.HotbarSize; i++)
        {
            int slot = _inventory.GetBookmark(i);
            if (_inventory.IsSlotEmpty(slot)) continue;

            _inventoryIndex = slot;
            CurrentItemId = _inventory.GetSlot(slot).ItemId;
            return;
        }

        for (int i = 0; i < _inventory.Count; i++)
        {
            ItemStack stack = _inventory.GetSlot(i);

            if (stack == null)
                continue;

            _inventoryIndex = i;
            CurrentItemId = stack.ItemId;
            return;
        }

        CurrentItemId = string.Empty;
    }

    private void OnPeerConnected(long id)
    {
        BroadcastItemState(ActiveItemState);
    }

    #region Client requests
    public void RequestCycleItem(int increment)
    {
        if (increment == 0)
            return;

        RpcId(1, nameof(ServerBoundRequestCycleItem), increment);
    }

    public void RequestSelectSlot(int slot)
        => RpcId(1, nameof(ServerBoundRequestSelectSlot), slot);

    public void RequestSelectHotbar(int hotbarIndex)
        => RpcId(1, nameof(ServerBoundRequestSelectHotbar), hotbarIndex);

    public void RequestToggleBookmark(int slot)
        => RpcId(1, nameof(ServerBoundRequestToggleBookmark), slot);

    public void RequestSwapSlots(int a, int b)
        => RpcId(1, nameof(ServerBoundRequestSwapSlots), a, b);

    public void RequestClearSlot(int slot)
        => RpcId(1, nameof(ServerBoundRequestClearSlot), slot);

    /// <summary>
    /// Creative mode: inject any registered item into the inventory.
    /// </summary>
    public void RequestGiveItem(string itemId, int amount)
        => RpcId(1, nameof(ServerBoundRequestGiveItem), itemId, amount);
    #endregion

    #region Server side
    /// <summary>
    /// Server side check that the peer calling an RPC is the player that owns this inventory.
    /// </summary>
    private bool IsValidOwnerRequest(string action)
    {
        if (!Multiplayer.IsServer())
            return false;

        int senderId = Multiplayer.GetRemoteSenderId();
        if (senderId == OwnerId)
            return true;

        NcLogger.Log($"INVALID OPERATION :: {senderId} tried to {action} on the inventory of {OwnerId}", NcLogger.LogType.Error);
        return false;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void ServerBoundRequestInventorySync()
    {
        if (!IsValidOwnerRequest("sync")) return;
        SyncInventoryToOwner();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void ServerBoundRequestCycleItem(int increment)
    {
        if (!IsValidOwnerRequest("cycle items")) return;

        if (increment == 0)
            return;

        int nextIndex = FindNextHotbarSlot(increment);

        if (nextIndex == Inventory.NoSlot)
            nextIndex = FindNextOccupiedSlot(_inventoryIndex, increment);

        if (nextIndex == Inventory.NoSlot)
            return;

        EquipSlot(nextIndex);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void ServerBoundRequestSelectSlot(int slot)
    {
        if (!IsValidOwnerRequest("select a slot")) return;
        if (!Inventory.IsValidSlot(slot)) return;

        EquipSlot(slot);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void ServerBoundRequestSelectHotbar(int hotbarIndex)
    {
        if (!IsValidOwnerRequest("select a hotbar slot")) return;

        int slot = _inventory.GetBookmark(hotbarIndex);
        if (slot == Inventory.NoSlot) return;

        EquipSlot(slot);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void ServerBoundRequestToggleBookmark(int slot)
    {
        if (!IsValidOwnerRequest("bookmark a slot")) return;

        _inventory.ToggleBookmark(slot);
        SyncInventoryToOwner();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void ServerBoundRequestSwapSlots(int a, int b)
    {
        if (!IsValidOwnerRequest("swap slots")) return;
        if (!Inventory.IsValidSlot(a) || !Inventory.IsValidSlot(b)) return;

        _inventory.SwapSlots(a, b);

        // the selection follows the held item, just like bookmarks do.
        if (_inventoryIndex == a) _inventoryIndex = b;
        else if (_inventoryIndex == b) _inventoryIndex = a;

        RefreshEquippedItem();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void ServerBoundRequestClearSlot(int slot)
    {
        if (!IsValidOwnerRequest("clear a slot")) return;

        _inventory.ClearSlot(slot);
        RefreshEquippedItem();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void ServerBoundRequestGiveItem(string itemId, int amount)
    {
        if (!IsValidOwnerRequest("give items")) return;

        if (!GameRegistries.Instance.ItemRegistry.Contains(itemId))
        {
            NcLogger.Log($"{OwnerId} requested unknown item '{itemId}'", NcLogger.LogType.Error);
            return;
        }

        amount = Math.Clamp(amount, 1, Inventory.GetMaxStackSize(itemId));
        _inventory.AddItem(itemId, amount);
        RefreshEquippedItem();
    }

    /// <summary>
    /// Re-equips the selected slot if its item changed, otherwise only syncs the inventory to its owner.
    /// </summary>
    private void RefreshEquippedItem()
    {
        string selectedId = CurrentItemStack?.ItemId ?? string.Empty;

        if (selectedId != CurrentItemId)
            EquipSlot(_inventoryIndex);
        else
            SyncInventoryToOwner();
    }

    private void EquipSlot(int slot)
    {
        _inventoryIndex = slot;

        ItemStack stack = _inventory.GetSlot(slot);
        string itemId = stack?.ItemId ?? string.Empty;
        Dictionary stackData = stack?.StackData ?? [];

        // set before equipping so the new item model already starts with its own state.
        ActiveItemState = stackData;
        CurrentItemId = itemId;
        BroadcastItemState(stackData);

        Rpc(nameof(ClientBoundConfirmItemChange), CurrentItemId);
        SyncInventoryToOwner();
    }

    /// <summary>
    /// Walks the hotbar bookmarks starting from the currently selected one.
    /// </summary>
    private int FindNextHotbarSlot(int direction)
    {
        int step = Math.Sign(direction);
        int current = _inventory.GetHotbarIndexOfSlot(_inventoryIndex);

        if (current < 0)
            current = step > 0 ? -1 : Inventory.HotbarSize;

        int index = current;
        for (int i = 0; i < Inventory.HotbarSize; i++)
        {
            index = WrapIndex(index + step, Inventory.HotbarSize);
            int slot = _inventory.GetBookmark(index);

            if (slot != Inventory.NoSlot && !_inventory.IsSlotEmpty(slot))
                return slot;
        }

        return Inventory.NoSlot;
    }

    private int FindNextOccupiedSlot(int currentIndex, int direction)
    {
        int step = Math.Sign(direction);

        if (step == 0)
            return Inventory.NoSlot;

        int index = currentIndex;

        for (int i = 0; i < _inventory.Count; i++)
        {
            index = WrapIndex(index + step, _inventory.Count);

            if (!_inventory.IsSlotEmpty(index))
                return index;
        }

        return Inventory.NoSlot;
    }

    private static int WrapIndex(int index, int count)
    {
        return ((index % count) + count) % count;
    }

    /// <summary>
    /// Sends the full inventory to the player owning it. On a listen server the host already has it.
    /// </summary>
    private void SyncInventoryToOwner()
    {
        if (!Multiplayer.IsServer()) return;

        if (IsLocalOwner)
        {
            OnInventoryChanged?.Invoke();
            return;
        }

        RpcId(OwnerId, nameof(ClientBoundSyncInventory), _inventory.SerializeSlots(), _inventory.SerializeBookmarks(), _inventoryIndex);
    }
    #endregion

    [Rpc(MultiplayerApi.RpcMode.Authority)]
    private void ClientBoundSyncInventory(Array<Dictionary> slots, int[] bookmarks, int selectedIndex)
    {
        _inventory.Deserialize(slots, bookmarks);
        _inventoryIndex = selectedIndex;
        OnInventoryChanged?.Invoke();
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    private void ClientBoundConfirmItemChange(string itemId)
    {
        CurrentItemId = itemId;
    }

    /// <summary>
    /// broadcast state changes to clients.
    /// </summary>
    public void BroadcastItemState(Dictionary stateData)
    {
        if (!Multiplayer.IsServer()) return;

        ActiveItemState = stateData;
        Rpc(nameof(ClientBoundSyncItemState), stateData);
    }

    /// <summary>
    /// causes the data to be "commited" to the inventory stack.
    /// </summary>
    public void PersistItemState(Dictionary stateData)
    {
        if (!Multiplayer.IsServer()) return;

        var stack = CurrentItemStack;
        if (stack == null) return;

        foreach (var (key, value) in stateData)
            stack.StackData[key] = value;
    }

    /// <summary>
    /// sync the data to the inventory stack and then sync ephemerally to other players
    /// </summary>
    /// <param name="stateData"></param>
    public void PersistAndBroadcast(Dictionary stateData)
    {
        PersistItemState(stateData);
        BroadcastItemState(stateData);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    private void ClientBoundSyncItemState(Dictionary stateData)
    {
        ActiveItemState = stateData;
        GetComponent<PlayerItemUse>().Item?.ReceiveItemState(ActiveItemState);
    }
}
