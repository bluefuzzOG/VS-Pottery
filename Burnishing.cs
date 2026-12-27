using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace PottersCraft;

internal static class Burnishing
{
    internal const string Tool = "game:clearquartz";
    internal const string Key = "potterscraftBurnished";
    internal const string ProgressKey = "burnishPasses";

    internal static int Required(bool smooth) => smooth ? 2 : 3;
    internal static string Hint(int passes, bool smooth) => passes >= Required(smooth)
        ? Lang.Get("potterscraft:burnished")
        : Lang.Get("potterscraft:burnish-progress", passes, Required(smooth));

    // Only finished work follows the raw vessel. Keep ordinary stacks free of
    // additional fields so old saves and untouched vanilla pots still match.
    internal static void Write(ITreeAttribute data, bool complete)
    {
        if (complete) data.SetBool(Key, true);
        else data.RemoveAttribute(Key);
    }

    internal static bool Visible(ItemStack stack) => stack?.Attributes.GetBool(Key) == true &&
        !KilnEntity.Finishes.Contains(stack.Attributes.GetString(KilnEntity.GlazeKey)) &&
        !stack.Collectible.Code.Path.StartsWith("raku-");

    // Call only on a private mesh. Vintage Story stores reflection strength
    // in the wind data bits for stationary surfaces. Preserve normals and glow.
    internal static void Polish(MeshData mesh)
    {
        if (mesh?.Flags == null) return;
        for (int i = 0; i < mesh.VerticesCount; i++)
        {
            ref int flags = ref mesh.Flags[i];
            if ((flags & VertexFlags.WindModeBitsMask) != 0) continue;
            flags |= VertexFlags.ReflectiveBitMask;
            // The shader starts at Weak = 0. The API reserves 0 for None,
            // so passing Medium directly would select Strong in the shader.
            VertexFlags.ReplaceWindData(ref flags, (int)EnumReflectiveMode.Medium - 1);
        }
    }
}
