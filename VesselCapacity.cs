using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace PottersCraft;

internal static class VesselCapacity
{
    // Sum ten interior frustums as in VesselProfile.Display. Common factors
    // cancel in the ratio. Rate the pull before rib finishing so smoothing
    // never penalizes the potter. Cache by the two slider values.
    static float Volume(int height, int rim)
    {
        var shape = new VesselProfile(height, rim, false);
        float sum = 0, a = shape.Radius(0, true) - .26f;
        for (int i = 1; i <= 10; i++)
        {
            float b = shape.Radius(i / 10f, true) - .26f;
            sum += a*a + a*b + b*b;
            a = b;
        }
        return sum * (.65f + height * 1.35f);
    }

    static readonly float[] Limits = BuildLimits();
    static float[] BuildLimits()
    {
        var limits = new float[64];
        for (int h = 1; h <= 5; h++)
        for (int r = 1; r <= 6; r++)
        {
            var (min, max, baseline) = WheelEntity.Classify(h, r) switch
            {
                "bowl" => (Volume(1,1), Volume(2,6), 1f),
                "jug" => (Volume(4,1), Volume(5,2), 3f),
                _ => (Volume(3,1), Volume(5,6), 4f)
            };
            float fraction = (Volume(h,r) - min) / (max - min);
            limits[h | r << 3] = baseline * (fraction < 1f/3 ? 1 : fraction < 2f/3 ? 1.25f : 1.5f);
        }
        return limits;
    }

    internal static float Limit(ItemStack stack, bool meals)
    {
        var p = VesselProfile.Read(stack?.Attributes);
        if (p.Code == 0 || stack.Block?.Code is not { Domain: "game" } code) return 0;
        var form = WheelEntity.Classify(p.Height, p.Rim);
        if (meals != (form == "crock") || !code.Path.StartsWith(form + "-", StringComparison.Ordinal)
            || !code.Path.EndsWith("-fired", StringComparison.Ordinal)) return 0;
        return Limits[p.Code & 63];
    }

    static float Liquid(float value, ItemStack stack) => Math.Max(value, Limit(stack, false));
    static float Held(float value, ItemSlot slot) => Liquid(value, slot?.Itemstack);
    static float Dropped(float value, EntityItem item) => Liquid(value, item?.Itemstack);
    static float Merge(float value, ItemStackMergeOperation op) => Liquid(value, op.SinkSlot?.Itemstack);
    static float Meal(float value, ItemSlot slot) => Math.Max(value, Limit(slot?.Itemstack, true));
    static int Servings(int value, ItemSlot slot) => (int)Meal(value, slot);

    // Both peers use the receiving vessel at each capacity read. Leave
    // shared block definitions, requested transfers and food aging alone.
    static IEnumerable<CodeInstruction> Adjust(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        bool serving = false;
        foreach (var op in instructions)
        {
            yield return op;
            if (op.opcode == OpCodes.Ldstr) serving = (string)op.operand == "servingCapacity";
            if (op.operand is not MethodInfo method) continue;
            string helper;
            if (method.Name == "get_CapacityLitres")
            {
                var arg = original.GetParameters()[0].ParameterType;
                helper = arg == typeof(ItemSlot) ? nameof(Held) : arg == typeof(EntityItem) ? nameof(Dropped)
                    : arg == typeof(ItemStackMergeOperation) ? nameof(Merge) : nameof(Liquid);
            }
            else if (serving && method.Name is "AsFloat" or "AsInt")
            {
                serving = false;
                helper = method.Name == "AsInt" ? nameof(Servings) : nameof(Meal);
            }
            else continue;
            yield return new CodeInstruction(original.Name == "ServeInto" ? OpCodes.Ldarg_2 : OpCodes.Ldarg_1);
            yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(VesselCapacity), helper));
        }
    }

    internal static void Install(Harmony hooks)
    {
        var patch = new HarmonyMethod(typeof(VesselCapacity), nameof(Adjust));
        void Apply(MethodInfo method) => hooks.Patch(method, transpiler: patch);
        var liquid = typeof(BlockLiquidContainerBase);
        Apply(AccessTools.Method(liquid, "TryPutLiquid", [typeof(ItemStack), typeof(ItemStack), typeof(float)]));
        Apply(AccessTools.Method(liquid, "IsFull", [typeof(ItemStack)]));
        Apply(AccessTools.Method(liquid, "TryMergeStacks", [typeof(ItemStackMergeOperation)]));
        foreach (var method in AccessTools.GetDeclaredMethods(liquid).Where(m => m.Name == "TryFillFromBlock"))
            Apply(method);
        // Vanilla fills both held and floating stacks through callbacks.
        foreach (var nested in liquid.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
        foreach (var method in AccessTools.GetDeclaredMethods(nested))
            if (!method.IsStatic && method.Name.StartsWith("<TryFillFromBlock>") &&
                method.GetParameters() is [{ ParameterType: var type }] && type == typeof(ItemStack))
                Apply(method);
        Apply(AccessTools.Method(typeof(BlockCookedContainerBase), "ServeIntoStack"));
        Apply(AccessTools.Method(typeof(BlockEntityCookedContainer), "ServeInto"));
        Apply(AccessTools.Method(typeof(BlockEntityCrock), "ServeInto"));
        Apply(AccessTools.Method(typeof(BlockCrock), "OnHeldInteractStart"));
    }
}
