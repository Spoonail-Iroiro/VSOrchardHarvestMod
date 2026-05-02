using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace OrchardHarvestMod;

public class DebugModSystem : ModSystem {

    public override bool ShouldLoad(EnumAppSide forSide) {
#if DEBUG
        return true;
#else
        return false;
#endif
    }

    public override void StartServerSide(ICoreServerAPI api) {
        var parsers = api.ChatCommands.Parsers;

        var rootCommand = api.ChatCommands
            .GetOrCreate("orchard")
            .RequiresPlayer()
            .RequiresPrivilege(Privilege.chat);

        rootCommand
            .BeginSubCommand("show")
            .HandleWith(args => {
                var blockSel = args.Caller.Player.CurrentBlockSelection;
                if (blockSel == null) return TextCommandResult.Success("No FruitTreePart");
                var be = api.World.BlockAccessor.GetBlockEntity<BlockEntityFruitTreePart>(blockSel.Position);
                var cmdSB = new StringBuilder();
                cmdSB.AppendLine($"root offset: {be.RootOff}");

                return TextCommandResult.Success(cmdSB.ToString());
            });

        rootCommand
            .BeginSubCommand("testerror")
            .HandleWith(args => {
                (args.Caller.Player as IServerPlayer)!.SendIngameError("noenoughfuel", null, 16);

                return TextCommandResult.Deferred;
            });
    }

}
