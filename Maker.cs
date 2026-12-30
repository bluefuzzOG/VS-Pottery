using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace PottersCraft;

internal readonly record struct WheelUser(string Name, bool Potter, bool Moon)
{
    // Resolve the class and signature on the server. No packet supplies a name or spin duration.
    internal static WheelUser From(IPlayer player) => new(player.PlayerName,
        player.Entity.WatchedAttributes.GetString("characterClass") == "potter", player.Entity.Controls.Sneak);

    internal int SpinTime => Potter ? 15000 : 12000;
}

internal static class Maker
{
    internal const string Key = "potterscraftMaker";

    internal static string Sign(string name, bool moon, string pattern = null)
    {
        // Keep player names out of rich text markup. Preserve case in the full signature.
        var safe = new string(name.Where(c => char.IsLetterOrDigit(c) || c is '_' or '-' or ' ').Take(48).ToArray());
        var words = safe.Split([' ', '_', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return "";
        var initials = words.Length > 1 ? $"{words[0][0]}{words[^1][0]}" : words[0][..Math.Min(2, words[0].Length)];
        // Store the design in the existing symbol field so all drying, firing
        // and trading paths carry an independent snapshot of the impression.
        var symbol = Valid(pattern) ? "#" + pattern : moon ? "☾" : "☀";
        return $"{symbol} {initials.ToUpperInvariant()} · {safe}";
    }

    internal const string Pattern = "potterscraftCarving";
    internal static bool Valid(string pixels) => pixels?.Length == 81 &&
        pixels.Contains('#') && pixels.All(c => c is '#' or '.');

    internal static string[] Rows(string symbol) => symbol switch
    {
        "☀" => Impression.Symbol(false),
        "☾" => Impression.Symbol(true),
        { Length: 82 } when symbol[0] == '#' && Valid(symbol[1..]) =>
            symbol[1..].Chunk(9).Select(row => new string(row)).ToArray(),
        _ => null
    };

    // An absent attribute keeps legacy and unsigned vessels stack-compatible.
    internal static void Write(ITreeAttribute tree, string mark)
    {
        if (!string.IsNullOrEmpty(mark)) tree.SetString(Key, mark);
        else tree.RemoveAttribute(Key);
    }

    internal static void Describe(StringBuilder text, string mark)
    {
        if (string.IsNullOrEmpty(mark)) return;
        // The HUD font lacks celestial glyphs. Localize only the display so
        // signatures saved by earlier builds still stack with new ones.
        int separator = mark.IndexOf(' ');
        var label = mark[0] switch
        {
            '☀' => Lang.Get("potterscraft:mark-sun") + mark[1..],
            '☾' => Lang.Get("potterscraft:mark-moon") + mark[1..],
            '#' => Lang.Get("potterscraft:mark-custom") + (separator > 0 ? mark[separator..] : ""),
            _ => mark
        };
        text.AppendLine(Lang.Get("potterscraft:signature", label));
    }
}

public class MakerInfo(CollectibleObject collectible) : CollectibleBehavior(collectible)
{
    public override void GetHeldItemInfo(ItemSlot slot, StringBuilder text, IWorldAccessor world, bool debug)
    {
        var profile = VesselProfile.Read(slot.Itemstack?.Attributes);
        if (profile.Code != 0)
        {
            // The inventory already shows the vessel name above its dimensions.
            text.AppendLine(Lang.Get("potterscraft:held-profile", profile.Height, profile.Rim));
            bool meals = WheelEntity.Classify(profile.Height, profile.Rim) == "crock";
            float limit = VesselCapacity.Limit(slot.Itemstack, meals);
            if (limit > 0) text.AppendLine(Lang.Get(meals ? "potterscraft:servings" : "potterscraft:litres", limit));
        }
        var coat = slot.Itemstack?.Attributes.GetString(KilnEntity.GlazeKey);
        if (KilnEntity.Finishes.Contains(coat))
            text.AppendLine(Lang.Get("potterscraft:item-glaze-" + coat) +
                (slot.Itemstack.Item != null ? " · Awaiting final firing" : " · Fired"));
        if (KilnEntity.Finishes.Contains(coat) && profile.Code != 0)
            text.AppendLine(Lang.Get("potterscraft:pattern-" + (int)Glazing.Read(slot.Itemstack)));
        if (slot.Itemstack?.Attributes.GetBool(Burnishing.Key) == true)
            text.AppendLine(Lang.Get(Burnishing.Visible(slot.Itemstack) ? "potterscraft:burnished" : "potterscraft:burnished-covered"));
        if (CrockPreservation.Glazed(slot.Itemstack))
            text.AppendLine(Lang.Get(CrockPreservation.Active(slot.Itemstack)
                ? "potterscraft:crock-protected" : "potterscraft:crock-open"));
        Maker.Describe(text, slot.Itemstack?.Attributes.GetString(Maker.Key));
    }
}
