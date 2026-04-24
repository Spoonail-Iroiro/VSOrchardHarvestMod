using System.Collections.Generic;
using OrchardHarvestMod.Core;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace OrchardHarvestMod.Items;

public class ItemFruitHarvester : Item {
    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling) {
        if (blockSel == null) {
            base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handling);
            return;
        }

        var treeBE = api.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(blockSel.Position);

        if (treeBE?.RootOff?.IsZero == true) {
            handling = EnumHandHandling.PreventDefault;
            if (api is not ICoreClientAPI capi) return;
            var rootPos = blockSel.Position;
            var treePartPositions = FruitTreeUtil.GetFruitTreePartBFS(api, rootPos);
            var fallPositionCandidates = FruitTreeUtil.GetFruitFallPositionCandidates(api, rootPos);
            var modSystem = api.ModLoader.GetModSystem<FallFruitModSystem>();
            modSystem.RequestFallFruit(capi, new PacketFallFruit(rootPos, treePartPositions, fallPositionCandidates));
            return;
            //var dictPart = new Dictionary<EnumTreePartType, int>();
            //var ripeCount = 0;
            //foreach (var pos in treePartPositions) {
            //    var posBE = api.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(pos);
            //    if (!dictPart.ContainsKey(posBE.PartType)) {
            //        dictPart[posBE.PartType] = 0;
            //    }
            //    ++dictPart[posBE.PartType];
            //    if (posBE.PartType != EnumTreePartType.Stem && posBE.FoliageState == EnumFoliageState.Ripe) {
            //        ++ripeCount;
            //    }
            //}
            //var treeStat = string.Join("\n", dictPart.Select(kv => $"{kv.Key}: {kv.Value}"));
            //api.Logger.Event(treeStat);
            //api.Logger.Event($"Ripe: {ripeCount}");

        }
        else {
            base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handling);
            return;
        }
    }


    public static void GetFruitTreePartPos(ICoreAPI api, BlockPos rootPos) {
        var currentPos = rootPos.Copy();
        var checkedPos = new HashSet<BlockPos>();
        var outPos = new List<BlockPos>();

        GetFruitTreePartPosInternal(api, rootPos, currentPos, checkedPos, outPos);
    }


    public static void GetFruitTreePartPosInternal(ICoreAPI api, BlockPos rootPos, BlockPos currentPos, HashSet<BlockPos> checkedPos, List<BlockPos> outPos) {
        checkedPos.Add(currentPos.Copy());

        var be = api.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(currentPos);

        if (be == null) return;

        var thisRootPos = currentPos.AddCopy(be.RootOff);

        if (rootPos != thisRootPos) {
            // Fruit tree but another root
            return;
        }

        outPos.Add(currentPos.Copy());

        for (var i = 0; i < BlockFacing.ALLFACES.Length; i++) {
            BlockFacing.ALLFACES[i].IterateThruFacingOffsets(currentPos);
            if (checkedPos.Contains(currentPos)) continue;
            GetFruitTreePartPosInternal(api, rootPos, currentPos, checkedPos, outPos);
        }
        // Get back to the original pos
        ++currentPos.Y;
    }

    //public static void GetFruitTreeParts(ICoreAPI api, BlockPos pos, int radiusX, int radiusZ, int downLength, int upLength) {
    //    var currentPos = pos.Copy();

    //    for (var i = 0; i < BlockFacing.ALLFACES.Length; i++) {
    //        BlockFacing.ALLFACES[i].IterateThruFacingOffsets(currentPos);
    //    }

    //    //Vec3i.DirectAndIndirectNeighbours;
    //    //api.World.BlockAccessor.WalkBlocks(pos.AddCopy(-radiusX, -downLength, -radiusZ), pos.AddCopy(radiusX, upLength, radiusZ), delegate (Block block, int x, int y, int z) {
    //    //    if (block.Id == 0)
    //    //});

    //}

    //public static FruitTreeCheckResult Hoge(ICoreAPI api, BlockPos pos) {
    //    var treeBE = api.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(pos);
    //}
}

public enum FruitTreeCheckResult {
    HasFruit,
    Continue,
    Stop
}