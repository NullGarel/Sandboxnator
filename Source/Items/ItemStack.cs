// Human reviewed, the only thing I think was poorly done is this seeialization method, since I made the DictPack utility exactly for avoiding doing this.
using Godot;
using Godot.Collections;

namespace NullGarel.Sandboxnator.Item;

/// <summary>
/// Plain DTO, serialized through DictPack: every public settable property is part of the wire format.
/// </summary>
public partial class ItemStack(string itemId, int amount)
{
    /// <summary>
    /// Needed by DictPack.Unpack, an empty stack.
    /// </summary>
    public ItemStack() : this(string.Empty, 0) { }

    [Export]
    public string ItemId { get; set; } = itemId;

    [Export]
    public int Amount { get; set; } = amount;

    [Export]
    public Dictionary StackData { get; set; } = [];

    public bool IsEmpty => string.IsNullOrEmpty(ItemId) || Amount <= 0;

    /// <summary>
    /// Stacks that carry custom data are considered unique and never merge with others.
    /// </summary>
    public bool CanMergeWith(string itemId)
        => !IsEmpty && ItemId == itemId && StackData.Count == 0;
}
