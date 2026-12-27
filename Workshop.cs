using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Config;

namespace PottersCraft;

// Store stable codes, never numeric registry IDs. The timer runs only on a shelf.
internal sealed record Piece(string Color, int Height, int Rim, bool Smooth, string Kind, string Mark = "", int Passes = 0)
{
    internal bool Burnished => Passes >= Burnishing.Required(Smooth);
    internal string Form => WheelEntity.Classify(Height, Rim);
    internal void Save(ITreeAttribute data)
    {
        Maker.Write(data, Mark);
        data.SetString("color", Color);
        data.SetString("kind", Kind);
        data.SetInt("height", Height);
        data.SetInt("rim", Rim);
        data.SetBool("smooth", Smooth);
        data.SetInt(Burnishing.ProgressKey, Passes);
    }

    internal static Piece Read(ITreeAttribute data)
    {
        if (data == null || data.GetString("color") is not ("red" or "blue" or "fire")
            || data.GetString("kind") is not ("loadedbat" or "leatherware" or "trimmedware")
            || data.GetInt("height") is < 1 or > 5 || data.GetInt("rim") is < 1 or > 6) return null;
        return new(data.GetString("color"), data.GetInt("height"), data.GetInt("rim"),
            data.GetBool("smooth"), data.GetString("kind"), data.GetString(Maker.Key, ""),
            Math.Clamp(data.GetInt(Burnishing.ProgressKey), 0, Burnishing.Required(data.GetBool("smooth"))));
    }

    internal ItemStack Pack(IWorldAccessor world)
    {
        var stack = new ItemStack(world.GetItem(new AssetLocation("potterscraft", Kind)));
        Save(stack.Attributes);
        return stack;
    }
    internal static Piece Unpack(ItemStack stack) =>
        Read(stack?.Attributes) is Piece piece && stack.Collectible.Code.ToString() == "potterscraft:" + piece.Kind
            ? piece : null;

    internal static void Consume(ItemSlot slot)
    {
        slot.TakeOut(1);
        slot.MarkDirty();
    }
}

public class WorkpieceItem : Item
{
    public override void GetHeldItemInfo(ItemSlot slot, System.Text.StringBuilder text, IWorldAccessor world, bool debug)
    {
        base.GetHeldItemInfo(slot, text, world, debug);
        Maker.Describe(text, slot.Itemstack.Attributes.GetString(Maker.Key));
        if (Piece.Unpack(slot.Itemstack) is Piece p)
        {
            text.AppendLine(Lang.Get("potterscraft:profile", Lang.Get($"game:block-{p.Form}-{p.Color}-raw"), p.Height, p.Rim));
            if (p.Burnished || p.Kind == "leatherware") text.AppendLine(Burnishing.Hint(p.Passes, p.Smooth));
        }
    }
}

public partial class WheelEntity
{
    internal string Mark = "";
    internal bool Bat, Smooth, Remounted;
    internal int Passes;
    internal bool Burnished => Passes >= Burnishing.Required(Smooth);
    internal static string Classify(int height, int rim) =>
        height <= 2 ? "bowl" : rim <= 2 && height >= 4 ? "jug" : "crock";

    string Mount(ItemSlot slot)
    {
        if (Bat) return "Remove the bat first.";
        if (slot.Itemstack?.Collectible.Code.ToString() == "potterscraft:bat")
            Bat = true;
        else if (Piece.Unpack(slot.Itemstack) is { Kind: "leatherware" } p)
        {
            Mark = p.Mark;
            Color = p.Color;
            Height = p.Height;
            Rim = p.Rim;
            Smooth = p.Smooth;
            Passes = p.Passes;
            Progress = ThrowStage.Pulled;
            Finish = FinishStage.Inverted;
            Remounted = true;
        }
        else return "Hold a throwing bat or a leather-hard vessel.";
        Piece.Consume(slot);
        MarkDirty();
        return null;
    }

    void ClearPiece()
    {
        Mark = "";
        Color = "";
        Height = 1;
        Rim = 3;
        Smooth = Remounted = false;
        Passes = 0;
        stop = 0;
        Progress = ThrowStage.Lump;
        Finish = FinishStage.Wet;
        readyHour = 0;
    }

    string Carry(IPlayerInventoryManager inventory, string kind)
    {
        var stack = new Piece(Color, Height, Rim, Smooth, kind, Mark, Passes).Pack(Api.World);
        // Clear the source before any inventory callbacks. Only a fully trimmed
        // piece yields scraps, so breaking or remounting cannot farm clay.
        Bat = false;
        ClearPiece();
        MarkDirty();
        Give(inventory, stack);
        return null;
    }

    string Trim(IPlayerInventoryManager inventory, WheelAction action, long now)
    {
        if (inventory.ActiveHotbarSlot.Itemstack?.Collectible.Code.ToString() != "potterscraft:looptool")
            return "Hold the loop tool to trim.";
        var error = FinishPiece(action, now);
        if (error != null || action != WheelAction.Hollow) return error;
        var scrap = Api.World.GetItem(new AssetLocation("potterscraft", "scraps-" + Color));
        Carry(inventory, "trimmedware");
        Give(inventory, new ItemStack(scrap));
        return null;
    }
}
