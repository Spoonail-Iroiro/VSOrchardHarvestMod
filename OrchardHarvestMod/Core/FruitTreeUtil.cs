using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace OrchardHarvestMod.Core;

public class FruitTreeUtil {
    public static List<BlockPos> GetFruitTreePartBFS(ICoreAPI api, BlockPos rootPos, System.Func<BlockPos, BlockEntityFruitTreePart, bool>? filter = null) {
        var foundPositions = new HashSet<BlockPos>();
        var outPos = new List<BlockPos>();

        var visitQueue = new Queue<BlockPos>();
        visitQueue.Enqueue(rootPos);
        foundPositions.Add(rootPos);

        var tempPos = new BlockPos(0, 0, 0, 0);

        while (visitQueue.Count > 0) {
            var currentPos = visitQueue.Dequeue();

            var be = api.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(currentPos);

            if (be == null) continue;

            var thisRootPos = currentPos.AddCopy(be.RootOff);

            if (rootPos != thisRootPos) continue; // Fruit tree but another root

            if (filter?.Invoke(currentPos, be) != false) {
                outPos.Add(currentPos);
            }

            tempPos.Set(currentPos);
            for (var i = 0; i < BlockFacing.ALLFACES.Length; i++) {
                BlockFacing.ALLFACES[i].IterateThruFacingOffsets(tempPos);
                if (foundPositions.Contains(tempPos)) continue;
                var foundPos = tempPos.Copy();
                visitQueue.Enqueue(foundPos);
                foundPositions.Add(foundPos);
            }
        }

        return outPos;
    }

    public static List<ItemStack> HarvestRipeFruits(ICoreServerAPI sapi, IEnumerable<BlockPos> fruitTreePartsPositions) {
        var result = new List<ItemStack>();

        foreach (var pos in fruitTreePartsPositions) {
            var be = sapi.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(pos);
            if (be is not BlockEntityFruitTreePart befr) continue;

            // Tracing the logic in BlockEntityFruitTreePart.OnBlockInteractStop
            if (IsRipeFruitFruitTreePart(befr)) {
                befr.MarkDirty(true);
                befr.FoliageState = EnumFoliageState.Plain;
                Traverse.Create(befr).Field("harvested").SetValue(true);

                AssetLocation loc = AssetLocation.Create(befr.Block.Attributes["branchBlock"].AsString(null), befr.Block.Code.Domain);
                if (sapi.World.GetBlock(loc) is not BlockFruitTreeBranch blockTreeBranch) {
                    sapi.Logger.Warning($"Couldn't resolved {loc} as BlockFruitTreeBranch, so skipped to fruit falling");
                    continue;
                }

                foreach (var drop in blockTreeBranch.TypeProps[befr.TreeType].FruitStacks) {
                    ItemStack stack = drop.GetNextItemStack(1.0f);
                    if (stack != null) {
                        result.Add(stack);

                        if (drop.LastDrop) {
                            break;
                        }
                    }
                }
            }
        }

        return result;
    }

    public static bool IsRipeFruitFruitTreePart(BlockEntityFruitTreePart befr) {
        return befr.PartType != EnumTreePartType.Stem && befr.FoliageState == EnumFoliageState.Ripe;
    }

    public static List<BlockPos> GetFruitFallPositionCandidates(ICoreAPI api, BlockPos rootPos) {
        var xRadius = 2;
        var zRadius = 2;

        var rtn = new List<BlockPos>();

        api.World.BlockAccessor.WalkBlocks(rootPos.AddCopy(-xRadius, 0, -zRadius), rootPos.AddCopy(xRadius, 1, zRadius), (block, x, y, z) => {
            if (block.Replaceable >= 6000) {
                rtn.Add(new BlockPos(x, y, z, 0));
            }
        },
        false
        );

        return rtn;
    }

    public static List<BlockPos> SelectFruitFallRandomPositions(ICoreAPI api, BlockPos rootPos, List<BlockPos> positionCandidates) {
        var result = new List<BlockPos>();
        var dirCount = new Dictionary<BlockFacing, int>() {
            [BlockFacing.EAST] = 0,
            [BlockFacing.WEST] = 0,
            [BlockFacing.NORTH] = 0,
            [BlockFacing.SOUTH] = 0,
        };

        var shuffled = positionCandidates.OrderBy(_ => api.World.Rand.Next()).ToList();

        foreach (var pos in shuffled) {
            var dir = GetDirection(rootPos, pos);
            if (dirCount[dir] > 2) continue;

            ++dirCount[dir];
            result.Add(pos);

            if (result.Count > 4) break;
        }

        return result;
    }

    public static BlockFacing GetDirection(BlockPos center, BlockPos target) {
        var dx = target.X - center.X;
        var dz = target.Z - center.Z;

        if (Math.Abs(dx) > Math.Abs(dz)) {
            if (dx > 0) {
                return BlockFacing.EAST;
            }
            else {
                return BlockFacing.WEST;
            }
        }
        else {
            if (dz > 0) {
                return BlockFacing.NORTH;
            }
            else {
                return BlockFacing.SOUTH;
            }
        }
    }



}
