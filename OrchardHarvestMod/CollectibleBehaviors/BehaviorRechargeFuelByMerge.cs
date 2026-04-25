using System.Text;
using Vintagestory.API.Common;

namespace OrchardHarvestMod.CollectibleBehaviors;

public class BehaviorRechargeFuelByMerge : CollectibleBehavior {
    public BehaviorRechargeFuelByMerge(CollectibleObject collObj) : base(collObj) {
    }

    //public override int GetMergableQuantity(ItemStack sinkStack, ItemStack sourceStack, EnumMergePriority priority, ref EnumHandling handling) {
    //    return base.GetMergableQuantity(sinkStack, sourceStack, priority, ref handling);
    //}

    //public override void TryMergeStacks(ItemStackMergeOperation op, ref EnumHandling handling) {
    //    base.TryMergeStacks(op, ref handling);
    //}

    public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo) {
        base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
    }
}
