// Human reviewed, the only thing I think was poorly done is this seeialization method, since I made the DictPack utility exactly for avoiding doing this.
using Godot;
using Godot.Collections;

namespace NullGarel.Sandboxnator.Item;

public partial class ItemStack(string itemId, int amount)
{
    private const string IdKey = "Id";
    private const string AmountKey = "Amount";
    private const string DataKey = "Data";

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

    /// <summary>
    /// Network/serialization friendly representation of a stack. Empty stacks become an empty dictionary.
    /// </summary>
    public static Dictionary ToDictionary(ItemStack stack)
    {
        if (stack == null || stack.IsEmpty)
            return [];

        return new Dictionary
        {
            { IdKey, stack.ItemId },
            { AmountKey, stack.Amount },
            { DataKey, stack.StackData.Duplicate(true) },
        };
    }

    /// <summary>
    /// Inverse of <see cref="ToDictionary"/>. Returns null for empty/invalid entries.
    /// </summary>
    public static ItemStack FromDictionary(Dictionary dict)
    {
        if (dict == null || !dict.ContainsKey(IdKey) || !dict.ContainsKey(AmountKey))
            return null;

        ItemStack stack = new(dict[IdKey].AsString(), dict[AmountKey].AsInt32());

        if (dict.TryGetValue(DataKey, out Variant data) && data.VariantType == Variant.Type.Dictionary)
            stack.StackData = data.AsGodotDictionary();

        return stack.IsEmpty ? null : stack;
    }
}
