// Human reviewed*

using System;
using Godot;
using GodotDictionary = Godot.Collections.Dictionary;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Util.GodotHelpers;
namespace NullGarel.Sandboxnator.Item;

/// <summary>
/// A fixed list of item stacks plus a set of hotbar "bookmarks" that point at slots of this list.
/// The server owns the real data, the owning client receives a mirror of it (see PlayerItemSync).
/// </summary>
[GlobalClass]
public partial class Inventory : Node
{
    public const int SlotCount = 32;
    public const int HotbarSize = 9;
    public const int NoSlot = -1;

    private readonly ItemStack[] _slots = new ItemStack[SlotCount];
    private readonly int[] _bookmarks = new int[HotbarSize];

    /// <summary>
    /// Raised whenever slots or bookmarks change.
    /// </summary>
    public event Action OnChanged;

    public int Count => SlotCount;

    public Inventory()
    {
        Array.Fill(_bookmarks, NoSlot);

        //starter kit, bookmarked to the hotbar.
        string[] starterItems = ["Hammer", "SmoothCube", "PaintBubble", "Door", "Compass"];
        for (int i = 0; i < starterItems.Length; i++)
        {
            _slots[i] = new(starterItems[i], 1);
            _bookmarks[i] = i;
        }
    }

    #region Slots
    public static bool IsValidSlot(int index)
        => index >= 0 && index < SlotCount;

    /// <summary>
    /// Returns the stack at <paramref name="index"/>, or null when it's empty or out of range.
    /// </summary>
    public ItemStack GetSlot(int index)
    {
        if (!IsValidSlot(index)) return null;
        ItemStack stack = _slots[index];
        return stack == null || stack.IsEmpty ? null : stack;
    }

    public bool IsSlotEmpty(int index)
        => GetSlot(index) == null;

    public void SetSlot(int index, ItemStack stack)
    {
        if (!IsValidSlot(index)) return;

        _slots[index] = stack == null || stack.IsEmpty ? null : stack;
        if (_slots[index] == null)
            UnbookmarkSlot(index);

        OnChanged?.Invoke();
    }

    public void ClearSlot(int index)
        => SetSlot(index, null);

    /// <summary>
    /// Max amount of an item a single slot can hold, 0 if the item doesn't exist in the registry.
    /// </summary>
    public static int GetMaxStackSize(string itemId)
    {
        if (string.IsNullOrEmpty(itemId) || !GameRegistries.Instance.ItemRegistry.Contains(itemId))
            return 0;

        return Math.Max(1, GameRegistries.Instance.ItemRegistry.Get(itemId).MaxStackSize);
    }

    /// <summary>
    /// Whether at least one more of this item would fit, either on an existing stack or an empty slot.
    /// </summary>
    public bool CanAccept(string itemId)
    {
        int maxStack = GetMaxStackSize(itemId);
        if (maxStack == 0)
            return false;

        for (int i = 0; i < SlotCount; i++)
        {
            ItemStack stack = GetSlot(i);
            if (stack == null || (stack.CanMergeWith(itemId) && stack.Amount < maxStack))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Adds items, first topping up existing stacks and then filling empty slots.
    /// </summary>
    /// <returns>The amount that did not fit.</returns>
    public int AddItem(string itemId, int amount)
    {
        int maxStack = GetMaxStackSize(itemId);
        if (maxStack == 0 || amount <= 0)
            return amount;

        int remaining = amount;

        for (int i = 0; i < SlotCount && remaining > 0; i++)
        {
            ItemStack stack = GetSlot(i);
            if (stack == null || !stack.CanMergeWith(itemId) || stack.Amount >= maxStack)
                continue;

            int moved = Math.Min(maxStack - stack.Amount, remaining);
            stack.Amount += moved;
            remaining -= moved;
        }

        for (int i = 0; i < SlotCount && remaining > 0; i++)
        {
            if (!IsSlotEmpty(i))
                continue;

            int moved = Math.Min(maxStack, remaining);
            _slots[i] = new(itemId, moved);
            remaining -= moved;
        }

        if (remaining != amount)
            OnChanged?.Invoke();

        return remaining;
    }

    /// <summary>
    /// Removes up to <paramref name="amount"/> items from a slot.
    /// </summary>
    /// <returns>The amount actually removed.</returns>
    public int RemoveFromSlot(int index, int amount)
    {
        ItemStack stack = GetSlot(index);
        if (stack == null || amount <= 0)
            return 0;

        int removed = Math.Min(stack.Amount, amount);
        stack.Amount -= removed;

        if (stack.IsEmpty)
        {
            _slots[index] = null;
            UnbookmarkSlot(index);
        }

        OnChanged?.Invoke();
        return removed;
    }

    /// <summary>
    /// Swaps two slots. Bookmarks follow the items they were pointing at.
    /// </summary>
    public void SwapSlots(int a, int b)
    {
        if (!IsValidSlot(a) || !IsValidSlot(b) || a == b)
            return;

        (_slots[a], _slots[b]) = (_slots[b], _slots[a]);
        RemapBookmarks(slot => slot == a ? b : slot == b ? a : slot);
        OnChanged?.Invoke();
    }

    public static string GetDisplayName(string itemId)
    {
        if (string.IsNullOrEmpty(itemId) || !GameRegistries.Instance.ItemRegistry.Contains(itemId))
            return itemId ?? string.Empty;

        string name = GameRegistries.Instance.ItemRegistry.Get(itemId).ItemName;
        return string.IsNullOrEmpty(name) ? itemId : name;
    }
    #endregion

    #region Hotbar bookmarks
    /// <summary>
    /// Returns the inventory slot referenced by a hotbar position, or <see cref="NoSlot"/>.
    /// </summary>
    public int GetBookmark(int hotbarIndex)
        => hotbarIndex >= 0 && hotbarIndex < HotbarSize ? _bookmarks[hotbarIndex] : NoSlot;

    /// <summary>
    /// Returns the hotbar position referencing a slot, or -1 if the slot isn't bookmarked.
    /// </summary>
    public int GetHotbarIndexOfSlot(int slot)
        => Array.IndexOf(_bookmarks, slot);

    public void SetBookmark(int hotbarIndex, int slot)
    {
        if (hotbarIndex < 0 || hotbarIndex >= HotbarSize)
            return;

        if (!IsValidSlot(slot) || IsSlotEmpty(slot))
            slot = NoSlot;

        //a slot can only be bookmarked once.
        if (slot != NoSlot)
            UnbookmarkSlot(slot, notify: false);

        _bookmarks[hotbarIndex] = slot;
        OnChanged?.Invoke();
    }

    /// <summary>
    /// Bookmarks a slot in the first free hotbar position, or removes it from the hotbar if already bookmarked.
    /// </summary>
    public void ToggleBookmark(int slot)
    {
        if (!IsValidSlot(slot))
            return;

        int hotbarIndex = GetHotbarIndexOfSlot(slot);
        if (hotbarIndex >= 0)
        {
            SetBookmark(hotbarIndex, NoSlot);
            return;
        }

        int freeIndex = Array.IndexOf(_bookmarks, NoSlot);
        if (freeIndex >= 0)
            SetBookmark(freeIndex, slot);
    }

    private void UnbookmarkSlot(int slot, bool notify = true)
    {
        bool changed = false;
        for (int i = 0; i < HotbarSize; i++)
        {
            if (_bookmarks[i] != slot) continue;
            _bookmarks[i] = NoSlot;
            changed = true;
        }

        if (changed && notify)
            OnChanged?.Invoke();
    }

    private void RemapBookmarks(Func<int, int> map)
    {
        for (int i = 0; i < HotbarSize; i++)
        {
            if (_bookmarks[i] != NoSlot)
                _bookmarks[i] = map(_bookmarks[i]);
        }
    }
    #endregion

    #region Serialization
    public Godot.Collections.Array<GodotDictionary> SerializeSlots()
    {
        Godot.Collections.Array<GodotDictionary> data = [];
        foreach (ItemStack stack in _slots)
        {
            // empty slots travel as an empty dictionary.
            data.Add(stack == null || stack.IsEmpty ? [] : DictPack.Pack(stack));
        }
        return data;
    }

    public int[] SerializeBookmarks()
        => [.. _bookmarks];

    /// <summary>
    /// Replaces the whole content of this inventory, used by clients to mirror the server's inventory.
    /// </summary>
    public void Deserialize(Godot.Collections.Array<GodotDictionary> slots, int[] bookmarks)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            ItemStack stack = i < slots.Count ? DictPack.Unpack<ItemStack>(slots[i]) : null;
            _slots[i] = stack == null || stack.IsEmpty ? null : stack;
        }

        for (int i = 0; i < HotbarSize; i++)
        {
            int slot = bookmarks != null && i < bookmarks.Length ? bookmarks[i] : NoSlot;
            _bookmarks[i] = IsValidSlot(slot) ? slot : NoSlot;
        }

        OnChanged?.Invoke();
    }
    #endregion
}
