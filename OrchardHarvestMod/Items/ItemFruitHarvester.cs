using System.Collections.Generic;
using OrchardHarvestMod.CollectibleBehaviors;
using OrchardHarvestMod.Core;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace OrchardHarvestMod.Items;

public class ItemFruitHarvester : Item {
    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling) {
        base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handling);

        var pos = blockSel?.Position;
        if (pos == null) return;
        var treeBE = api.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(pos);

        if (treeBE?.RootOff?.IsZero == true) {
            handling = EnumHandHandling.PreventDefault;
            if (api is not ICoreClientAPI capi) return;

            var info = CollectInfo(capi, pos);

            if (info.TreePartPositions.Count == 0) return;

            var fuelBH = GetBehavior<BehaviorFuelCapacity>();
            var fuelCost = 0;
            if (fuelBH != null) {
                fuelCost = GetFuelCost(slot.Itemstack, info);
                if (fuelBH.GetFuel(slot.Itemstack) < fuelCost) {
                    // TODO: Show required fuel
                    capi.TriggerIngameError(this, "noenoughfuel", Lang.Get("ingameerror-noenoughfuel"));
                    handling = EnumHandHandling.NotHandled; // Prevent Step/Stop
                    return;
                }
            }

            Use(capi, pos, info, fuelCost);
        }
    }

    public int GetFuelCost(ItemStack itemStack, FallFruitInfo info) {
        return info.TreePartPositions.Count;
    }

    public FallFruitInfo CollectInfo(ICoreClientAPI capi, BlockPos rootPos) {
        // TODO: Filter tree part positions only with ripe fruits
        var treePartPositions = FruitTreeUtil.GetFruitTreePartBFS(capi, rootPos);
        var fallPositionCandidates = FruitTreeUtil.GetFruitFallPositionCandidates(capi, rootPos);

        return new FallFruitInfo(treePartPositions, fallPositionCandidates);
    }

    public void Use(ICoreClientAPI capi, BlockPos rootPos, FallFruitInfo fallFruitInfo, int fuelCost) {
        var modSystem = capi.ModLoader.GetModSystem<FallFruitModSystem>();
        modSystem.RequestFallFruit(capi, new PacketFallFruit(rootPos, fallFruitInfo.TreePartPositions, fallFruitInfo.FallPositionCandidates, new FuelUsageInfo(fuelCost)));
    }

    public override int GetMergableQuantity(ItemStack sinkStack, ItemStack sourceStack, EnumMergePriority priority) {
        var bh = sinkStack.Collectible.GetBehavior<BehaviorRechargeFuelByMerge>();
        if (bh != null) {
            var handling = EnumHandling.PassThrough;
            var bhReturn = bh.GetMergableQuantity(sinkStack, sourceStack, priority, ref handling);

            if (handling != EnumHandling.PassThrough) {
                return bhReturn;
            }
        }

        return base.GetMergableQuantity(sinkStack, sourceStack, priority);
    }

    public override void TryMergeStacks(ItemStackMergeOperation op) {
        var bh = op.SinkSlot.Itemstack?.Collectible.GetBehavior<BehaviorRechargeFuelByMerge>();
        if (bh != null) {
            var handling = EnumHandling.PassThrough;
            bh.TryMergeStacks(op, ref handling);
            if (handling != EnumHandling.PassThrough) return;
        }
        base.TryMergeStacks(op);
    }
}

public record class FallFruitInfo(
    List<BlockPos> TreePartPositions,
    List<BlockPos> FallPositionCandidates
);
