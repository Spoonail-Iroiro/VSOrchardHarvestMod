using System.Collections.Generic;
using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace OrchardHarvestMod.Core;
public class FallFruitModSystem : ModSystem {
    public string NetworkChannelName => "FallFruitModSystem";

    ICoreServerAPI sapi;

    public override void Start(ICoreAPI api) {
        api.Network
            .RegisterChannel(NetworkChannelName)
            .RegisterMessageType<PacketFallFruit>();
    }

    public override void StartServerSide(ICoreServerAPI api) {
        sapi = api;
        api.Network
            .GetChannel(NetworkChannelName)
            .SetMessageHandler<PacketFallFruit>(OnPacketFallFruit);
    }

    public void RequestFallFruit(ICoreClientAPI capi, PacketFallFruit packet) {
        capi.Network
            .GetChannel(NetworkChannelName)
            .SendPacket(packet);
    }

    protected void OnPacketFallFruit(IServerPlayer fromPlayer, PacketFallFruit packet) {
        if (!sapi.World.IsFullyLoadedChunk(packet.RootPos)) return;

        //var fallPositions = FruitTreeUtil.SelectFruitFallRandomPositions(sapi, packet.RootPos, packet.FruitFallPositionCandidates);
        //var fallPositions = packet.FruitFallPositionCandidates.OrderByDescending(pos => pos.Y).ToList();
        var fallPositions = packet.FruitFallPositionCandidates;

        if (fallPositions.Count <= 0) {
            fromPlayer.SendIngameError("nofruitfallableposition");
            return;
        }

        var harvestedFruits = FruitTreeUtil.HarvestRipeFruits(sapi, packet.FruitTreePartPositions);

        var i = 0;
        foreach (var itemStack in harvestedFruits) {
            var fallPos = fallPositions[sapi.World.Rand.Next(fallPositions.Count)];
            //var fallPos = fallPositions[i % fallPositions.Count];
            sapi.World.SpawnItemEntity(itemStack, new Vec3d(fallPos.X + 0.5, fallPos.Y + 0.5, fallPos.Z + 0.5));
            ++i;
        }
    }
}

[ProtoContract(SkipConstructor = true)]
public record class PacketFallFruit(
    [property: ProtoMember(1)] BlockPos RootPos,
    [property: ProtoMember(2)] List<BlockPos> FruitTreePartPositions,
    [property: ProtoMember(3)] List<BlockPos> FruitFallPositionCandidates
);
