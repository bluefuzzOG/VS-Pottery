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

    internal static string Sign(string name, bool moon)
    {
        // Keep player names out of rich text markup. Preserve case in the full signature.
        var safe = new string(name.Where(c => char.IsLetterOrDigit(c) || c is '_' or '-' or ' ').Take(48).ToArray());
        var words = safe.Split([' ', '_', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return "";
        var initials = words.Length > 1 ? $"{words[0][0]}{words[^1][0]}" : words[0][..Math.Min(2, words[0].Length)];
        return $"{(moon ? "☾" : "☀")} {initials.ToUpperInvariant()} · {safe}";
    }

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
        var label = mark[0] switch
        {
            '☀' => Lang.Get("potterscraft:mark-sun") + mark[1..],
            '☾' => Lang.Get("potterscraft:mark-moon") + mark[1..],
            _ => mark
        };
        text.AppendLine(Lang.Get("potterscraft:signature", label));
    }
}

public class MakerInfo(CollectibleObject collectible) : CollectibleBehavior(collectible)
{
    public override void GetHeldItemInfo(ItemSlot slot, StringBuilder text, IWorldAccessor world, bool debug) =>
        Maker.Describe(text, slot.Itemstack?.Attributes.GetString(Maker.Key));
}
