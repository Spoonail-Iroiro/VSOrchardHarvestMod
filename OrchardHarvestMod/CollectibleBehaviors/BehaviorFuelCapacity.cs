using System;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace OrchardHarvestMod.CollectibleBehaviors;

public class BehaviorFuelCapacity : CollectibleBehavior {
    public const string CurrentFuelAttributeName = "fuel";
    public BehaviorFuelCapacityProperties? Properties { get; protected set; }

    public BehaviorFuelCapacity(CollectibleObject collObj) : base(collObj) {

    }

    public override void Initialize(JsonObject properties) {
        base.Initialize(properties);

        Properties = properties.AsObject<BehaviorFuelCapacityProperties>();
    }

    public virtual int GetMaxFuel(ItemStack itemStack) {
        return Properties!.MaxFuel;
    }

    public int GetFuel(ItemStack itemStack) {
        if (!itemStack.Attributes.HasAttribute(CurrentFuelAttributeName)) return GetMaxFuel(itemStack);

        return Math.Min(itemStack.Attributes.GetInt(CurrentFuelAttributeName), GetMaxFuel(itemStack));
    }

    public bool IsFull(ItemStack itemStack) {
        return GetFuel(itemStack) >= GetMaxFuel(itemStack);
    }

    public void SetFuel(ItemStack itemStack, int value) {
        EnsureFuelAttributesExist(itemStack);
        itemStack.Attributes.SetInt(CurrentFuelAttributeName, GameMath.Clamp(value, 0, GetMaxFuel(itemStack)));
    }

    public void EnsureFuelAttributesExist(ItemStack itemStack) {
        if (!itemStack.Attributes.HasAttribute(CurrentFuelAttributeName)) {
            itemStack.Attributes.SetInt(CurrentFuelAttributeName, GetMaxFuel(itemStack));
        }
    }

    public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo) {
        if (inSlot.Itemstack == null) return;
        dsc.AppendLine($"Fuel: {GetFuel(inSlot.Itemstack):F0}/{GetMaxFuel(inSlot.Itemstack):F0}");
    }
}

public class BehaviorFuelCapacityProperties {
    public int MaxFuel { get; set; } = 1000;
}
