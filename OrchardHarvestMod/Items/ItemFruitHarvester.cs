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

        var pos = blockSel.Position;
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

                fuelBH.SetFuel(slot.Itemstack, fuelBH.GetFuel(slot.Itemstack) - fuelCost);
                slot.MarkDirty();
            }

            Use(capi, pos, info);
        }
    }

    public int GetFuelCost(ItemStack itemStack, FallFruitInfo info) {
        return info.TreePartPositions.Count;
    }

    public static FallFruitInfo CollectInfo(ICoreClientAPI capi, BlockPos rootPos) {
        // TODO: Filter tree part positions only with ripe fruits
        var treePartPositions = FruitTreeUtil.GetFruitTreePartBFS(capi, rootPos);
        var fallPositionCandidates = FruitTreeUtil.GetFruitFallPositionCandidates(capi, rootPos);

        return new FallFruitInfo(treePartPositions, fallPositionCandidates);
    }

    public static void Use(ICoreClientAPI capi, BlockPos rootPos, FallFruitInfo fallFruitInfo) {
        var modSystem = capi.ModLoader.GetModSystem<FallFruitModSystem>();
        modSystem.RequestFallFruit(capi, new PacketFallFruit(rootPos, fallFruitInfo.TreePartPositions, fallFruitInfo.FallPositionCandidates));
    }
}

public record class FallFruitInfo(
    List<BlockPos> TreePartPositions,
    List<BlockPos> FallPositionCandidates
);

public enum FruitTreeCheckResult {
    HasFruit,
    Continue,
    Stop
}