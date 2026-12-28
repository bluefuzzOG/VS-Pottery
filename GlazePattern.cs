using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace PottersCraft;

// Zero is the original full dip. Store the body color separately because
// vanilla fired block codes describe only the glaze color.
internal enum GlazePattern { Full, Half, Rim, Band }

internal static class Glazing
{
    internal const string Key = "potterscraftPattern", Body = "potterscraftBody";

    internal static GlazePattern Read(int value) => value is >= 1 and <= 3 ? (GlazePattern)value : GlazePattern.Full;

    internal static GlazePattern Read(ItemStack stack) => Read(VesselProfile.ReadCode(stack.Attributes, Key));

    internal static void Write(ItemStack stack, GlazePattern pattern, string body)
    {
        if (pattern == GlazePattern.Full || body is not ("blue" or "fire" or "earthyorange")) return;
        stack.Attributes.SetInt(Key, (int)pattern);
        stack.Attributes.SetString(Body, body);
    }

    // Sample a plain fired bowl to get unglazed clay without jug/crock
    // overlays. Resolve the atlas on the client, never serialize its IDs.
    internal static TextureAtlasPosition Clay(ICoreClientAPI api, ItemStack stack)
    {
        string body = stack.Attributes.GetString(Body);
        if (api == null || body is not ("blue" or "fire" or "earthyorange")) return null;
        var bowl = api.World.GetBlock(new AssetLocation($"game:bowl-{body}-fired"));
        return bowl == null ? null : api.BlockTextureAtlas.GetPosition(bowl, "mat", false);
    }

    // Outside bands count from foot (0) to lip (10). Every interior is
    // lined, so sealing and food preservation follow the normal glaze rules.
    internal static bool Covered(this GlazePattern pattern, int band) => pattern switch
    {
        GlazePattern.Half => band >= 6,
        GlazePattern.Rim => band >= 9,
        GlazePattern.Band => band is 5 or 6,
        _ => true
    };
}
