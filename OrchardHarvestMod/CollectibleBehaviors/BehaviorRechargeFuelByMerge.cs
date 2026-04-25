using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Util;

namespace OrchardHarvestMod.CollectibleBehaviors;

public class BehaviorRechargeFuelByMerge : CollectibleBehavior {
    public BehaviorRechargeFuelByMergeProperties? Properties { get; protected set; }

    public BehaviorRechargeFuelByMerge(CollectibleObject collObj) : base(collObj) {
    }

    public override void Initialize(JsonObject properties) {
        base.Initialize(properties);

        Properties = properties.AsObject<BehaviorRechargeFuelByMergeProperties>();
    }

    //public override int GetMergableQuantity(ItemStack sinkStack, ItemStack sourceStack, EnumMergePriority priority, ref EnumHandling handling) {
    //    return base.GetMergableQuantity(sinkStack, sourceStack, priority, ref handling);
    //}

    // In 1.21, it's not a behavior method, so Item class need to call it manually
    public int GetMergableQuantity(ItemStack sinkStack, ItemStack sourceStack, EnumMergePriority priority, ref EnumHandling handling) {
        if (priority == EnumMergePriority.DirectMerge && GetFuelValue(sourceStack) != null) {
            handling = EnumHandling.PreventDefault;
            return 1;
        }

        handling = EnumHandling.PassThrough;
        return 0;
    }

    public int? GetFuelValue(ItemStack? stack) {
        if (stack == null) return null;
        foreach (var (code, value) in Properties!.FuelByCode) {
            if (WildcardUtil.Match(code, stack.Collectible.Code)) return value;
        }

        return null;
    }

    public void TryMergeStacks(ItemStackMergeOperation op, ref EnumHandling handling) {
        handling = EnumHandling.PassThrough;

        var fuelValue = GetFuelValue(op.SourceSlot.Itemstack);
        if (op.CurrentPriority == EnumMergePriority.DirectMerge && fuelValue != null) {
            // Here, conditions are the same as `GetMergableQuantity`, so prevents the default anyway (otherwise the tool will be duped)
            handling = EnumHandling.PreventDefault;

            var bh = op.SinkSlot.Itemstack?.Collectible.GetBehavior<BehaviorFuelCapacity>();
            if (bh == null) return;
            var toolStack = op.SinkSlot.Itemstack!;

            if (bh.IsFull(toolStack)) {
                return;
            }

            bh.SetFuel(toolStack, bh.GetFuel(toolStack) + fuelValue.Value);

            op.MovedQuantity = 1;
            op.SourceSlot.TakeOut(1);
            op.SinkSlot.MarkDirty();
            return;
        }
    }

    public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo) {
        base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
    }
}

public class BehaviorRechargeFuelByMergeProperties {
    public Dictionary<AssetLocation, int> FuelByCode { get; set; } = new();
}
