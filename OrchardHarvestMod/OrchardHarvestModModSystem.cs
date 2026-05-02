using OrchardHarvestMod.CollectibleBehaviors;
using OrchardHarvestMod.Items;
using Vintagestory.API.Common;

namespace OrchardHarvestMod;

public class OrchardHarvestModModSystem : ModSystem {

    // Called on server and client
    // Useful for registering block/entity classes on both sides
    public override void Start(ICoreAPI api) {
        api.RegisterItemClass(Mod.Info.ModID + "." + nameof(ItemFruitHarvester), typeof(ItemFruitHarvester));

        api.RegisterCollectibleBehaviorClass(Mod.Info.ModID + "." + nameof(BehaviorFuelCapacity).Replace("Behavior", ""), typeof(BehaviorFuelCapacity));
        api.RegisterCollectibleBehaviorClass(Mod.Info.ModID + "." + nameof(BehaviorRechargeFuelByMerge).Replace("Behavior", ""), typeof(BehaviorRechargeFuelByMerge));
    }


}
