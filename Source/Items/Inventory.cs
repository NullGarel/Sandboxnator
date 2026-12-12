// Human reviewed*

using System;
using Godot;
using GodotDictionary = Godot.Collections.Dictionary;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Util.GodotHelpers;
namespace NullGarel.Sandboxnator.Item;

/// <summary>
/// A fixed list of item stacks. The first <see cref="HotbarSize"/> slots are the hotbar (keys 1-9).
/// The server owns the real data, the owning client receives a mirror of it (see PlayerItemSync).
/// </summary>
[GlobalClass]
public partial class Inventory : Node
{
    public const int SlotCount = 32;
    /// <summary>
    /// Slots 0 to HotbarSize - 1 are the hotbar.
    /// </summary>
    public const int HotbarSize = 9;
    public const int NoSlot = -1;

    private readonly ItemStack[] _slots = new ItemStack[SlotCount];

    /// <summary>
    /// Raised whenever a slot changes.
    /// </summary>
    public event Action OnChanged;

    public int Count => SlotCount;

    public Inventory()
    {
        //starter kit, placed on the hotbar.
        string[] starterItems = ["Hammer", "Compass"];
        for (int i = 0; i < starterItems.Length; i++)
            _slots[i] = new(starterItems[i], 1);
    }

    #region Slots
    public static bool IsValidSlot(int index)
        => index >= 0 && index < SlotCount;

    public static bool IsHotbarSlot(int index)
        => index >= 0 && index < HotbarSize;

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
            _slots[index] = null;

        OnChanged?.Invoke();
        return removed;
    }

    /// <summary>
    /// Swaps two slots, e.g. to move an item in or out of the hotbar.
    /// </summary>
    public void SwapSlots(int a, int b)
    {
        if (!IsValidSlot(a) || !IsValidSlot(b) || a == b)
            return;

        (_slots[a], _slots[b]) = (_slots[b], _slots[a]);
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

    /// <summary>
    /// Replaces the whole content of this inventory, used by clients to mirror the server's inventory.
    /// </summary>
    public void Deserialize(Godot.Collections.Array<GodotDictionary> slots)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            ItemStack stack = i < slots.Count ? DictPack.Unpack<ItemStack>(slots[i]) : null;
            _slots[i] = stack == null || stack.IsEmpty ? null : stack;
        }

        OnChanged?.Invoke();
    }
    #endregion
}
