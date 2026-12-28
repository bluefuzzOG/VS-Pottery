using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace PottersCraft;

internal static class CrockPreservation
{
    internal static bool Glazed(ItemStack stack)
    {
        // Vanilla also makes colored crocks. Require both the kiln's existing
        // coating field and its matching fired block. No save migration needed.
        if (stack?.Block?.Code is not { Domain: "game" } code) return false;
        var coat = stack.Attributes.GetString(KilnEntity.GlazeKey);
        return coat != null && KilnEntity.Finishes.Contains(coat) && code.Path == $"crock-{coat}-fired";
    }

    internal static bool Active(ItemStack stack) =>
        Glazed(stack) && stack.Attributes.GetBool("sealed");

    static void Perish(ItemSlot __1, EnumTransitionType __2, ref float __result)
    {
        // Ground storage, shelves and player inventories all retain the crock
        // stack. Scale vanilla's current multiplier once, never a stored age.
        if (__2 == EnumTransitionType.Perish && Active(__1?.Itemstack)) __result *= .9f;
    }

    // Vintage Story replaces a single crock stack when filling or emptying it.
    // Follow the vessel's slot, never the food or the other vessel in a pour.
    static void First(ItemSlot __0, out ItemStack __state) => __state = __0?.Itemstack;
    static void Second(ItemSlot __1, out ItemStack __state) => __state = __1?.Itemstack;
    static void AfterFirst(ItemSlot __0, ItemStack __state) => Restore(__0, __state);
    static void AfterSecond(ItemSlot __1, ItemStack __state) => Restore(__1, __state);

    internal static void Restore(ItemSlot slot, ItemStack previous)
    {
        var current = slot?.Itemstack;
        if (current == previous || current?.Block == null || previous?.Block == null ||
            !current.Block.Code.Equals(previous.Block.Code)) return;
        bool glazed = Glazed(previous);
        bool polished = previous.Attributes.GetBool(Burnishing.Key);
        var profile = VesselProfile.Read(previous.Attributes);
        if (!glazed && !polished && profile.Code == 0) return;
        profile.Write(current.Attributes);
        if (glazed) Glazing.Write(current, Glazing.Read(previous),
            previous.Attributes.GetString(Glazing.Body));
        if (glazed) current.Attributes.SetString(KilnEntity.GlazeKey, previous.Attributes.GetString(KilnEntity.GlazeKey));
        Burnishing.Write(current.Attributes, polished);
        Maker.Write(current.Attributes, previous.Attributes.GetString(Maker.Key, ""));
        slot.MarkDirty();
    }

    internal static void Install(Harmony hooks)
    {
        HarmonyMethod Hook(string name) => new(typeof(CrockPreservation), name);
        hooks.Patch(AccessTools.Method(typeof(BlockCrock), nameof(BlockCrock.GetContainingTransitionModifierContained)),
            postfix: Hook(nameof(Perish)));
        hooks.Patch(AccessTools.Method(typeof(BlockCookedContainerBase), "ServeIntoStack"),
            prefix: Hook(nameof(First)), postfix: Hook(nameof(AfterFirst)));
        hooks.Patch(AccessTools.Method(typeof(BlockEntityCookedContainer), "ServeInto"),
            prefix: Hook(nameof(Second)), postfix: Hook(nameof(AfterSecond)));
        hooks.Patch(AccessTools.Method(typeof(BlockCookedContainerBase), "SetServingsMaybeEmpty"),
            prefix: Hook(nameof(Second)), postfix: Hook(nameof(AfterSecond)));
    }
}
