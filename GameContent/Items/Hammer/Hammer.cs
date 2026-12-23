using NullGarel.Sandboxnator.Placeables;
namespace NullGarel.Sandboxnator.Item;

//the best item for looking up when if forget stuff
public partial class Hammer : BaseItem
{
    public override bool UseItem(ItemUsageArgs args)
    {
        var hitObject = ItemUser.rayCast.GetCollider();
        if (hitObject is not Placeable hitPlaceable)
            return false;

        hitPlaceable.Destroy();
        return true;
    }
}
