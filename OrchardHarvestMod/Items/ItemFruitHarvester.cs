using System;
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
    public float HarvestingSoundInterval { get; protected set; } = 0.1f;
    public double HarvestingDuration { get; protected set; } = 2.0;
    public AssetLocation HarvestingSound { get; protected set; } = "game:sounds/block/plant";

    // Client-only, transient state in the current interaction
    float nextSoundSecondUsed = 5.0f; // Setting 0.0f plays sound when placed on the ground

    public override void OnLoaded(ICoreAPI api) {
        base.OnLoaded(api);

        HarvestingSound = Attributes["HarvestingSound"].AsObject(HarvestingSound);
        HarvestingSoundInterval = Attributes["HarvestingSoundInterval"].AsObject(HarvestingSoundInterval);
        HarvestingDuration = Attributes["HarvestingDuration"].AsObject(HarvestingDuration);
    }

    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling) {
        base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handling);
        if (handling == EnumHandHandling.PreventDefault) return;

        if (!firstEvent) return;

        if (api is not ICoreClientAPI capi) {
            handling = EnumHandHandling.PreventDefault;
            return;
        }

        nextSoundSecondUsed = 0.0f;

        var pos = blockSel?.Position;
        if (TryGetUseContext(capi, slot, pos, out _, out _)) {
            handling = EnumHandHandling.PreventDefault;
            return;
        }
    }

    public override bool OnHeldInteractStep(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel) {
        // "Crappy" fix same as vanilla
        if (api.Side == EnumAppSide.Server) return true;

        // Sound with interval
        if (secondsUsed > nextSoundSecondUsed) {
            byEntity.World.PlaySoundAt(HarvestingSound, byEntity, null, false);
            nextSoundSecondUsed = MathF.Floor(secondsUsed / HarvestingSoundInterval) * HarvestingSoundInterval + HarvestingSoundInterval;
        }
        (byEntity.World as IClientWorldAccessor)?.AddCameraShake(0.035f);

        // If target changed, cancel
        if (!IsTargetBlock(blockSel?.Position)) {
            return false;
        }

        return secondsUsed < HarvestingDuration;
    }

    public override void OnHeldInteractStop(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel) {
        if (api is not ICoreClientAPI capi) return;

        if (secondsUsed < HarvestingDuration) return;

        var pos = blockSel?.Position;
        if (TryGetUseContext(capi, slot, pos, out var info, out var fuelCost)) {
            Use(capi, pos!, info!, fuelCost);
        }

    }

    public bool IsTargetBlock(BlockPos? pos) {
        if (pos == null) return false;
        var treeBE = api.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(pos);
        return treeBE?.RootOff?.IsZero == true;
    }

    public bool TryGetUseContext(ICoreClientAPI capi, ItemSlot slot, BlockPos? pos, out FallFruitInfo? info, out int fuelCost) {
        info = null;
        fuelCost = 0;

        if (pos == null) return false;
        var treeBE = capi.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(pos);
        if (treeBE?.RootOff?.IsZero == true) {

            info = CollectInfo(capi, pos);

            if (info.TreePartPositions.Count == 0) return false;

            var fuelBH = GetBehavior<BehaviorFuelCapacity>();
            if (fuelBH != null) {
                fuelCost = GetFuelCost(slot.Itemstack, info);
                if (fuelBH.GetFuel(slot.Itemstack) < fuelCost) {
                    // TODO: Show required fuel
                    capi.TriggerIngameError(this, "noenoughfuel", Lang.Get("ingameerror-noenoughfuel", fuelCost));
                    return false;
                }
            }

            return true;
        }

        return false;
    }

    public int GetFuelCost(ItemStack itemStack, FallFruitInfo info) {
        return info.TreePartPositions.Count;
    }

    public FallFruitInfo CollectInfo(ICoreClientAPI capi, BlockPos rootPos) {
        var treePartPositions = FruitTreeUtil.GetFruitTreePartBFS(capi, rootPos, (_, be) => FruitTreeUtil.IsRipeFruitFruitTreePart(be));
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
