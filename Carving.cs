using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace PottersCraft;

[ProtoContract]
internal class CarveRequest
{
    [ProtoMember(1)] public int Slot;
    [ProtoMember(2)] public string Pixels;
}

public partial class PotterySystem
{
    const string CarvingChannel = "potterscraft-carving";

    static ItemSlot Chisel(IPlayerInventoryManager inventory)
    {
        var bar = inventory.GetHotbarInventory();
        for (int i = 0; i < bar.Count; i++)
            if (bar[i]?.Itemstack?.Collectible.Tool == EnumTool.Chisel) return bar[i];
        return null;
    }

    internal static bool Carve(ItemStack stamp, string pixels)
    {
        if (!Maker.Valid(pixels) || stamp?.Collectible.Code.ToString() != "potterscraft:stamp" ||
            stamp.StackSize != 1 || stamp.Attributes.HasAttribute(Maker.Pattern)) return false;
        stamp.Attributes.SetString(Maker.Pattern, pixels);
        return true;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        api.Network.RegisterChannel(CarvingChannel).RegisterMessageType<CarveRequest>()
            .SetMessageHandler<CarveRequest>((player, request) =>
            {
                // The editor can outlive a slot change. Recheck both tools and
                // reject duplicate requests before charging any durability.
                var inventory = player.InventoryManager;
                var slot = inventory.ActiveHotbarSlot;
                var tool = Chisel(inventory);
                if (tool == null || !player.Entity.Alive || request.Slot != inventory.ActiveHotbarSlotNumber ||
                    !Carve(slot.Itemstack, request.Pixels))
                {
                    player.SendIngameError("carving", Lang.Get("potterscraft:carve-failed"));
                    return;
                }
                slot.MarkDirty();
                if (player.WorldData.CurrentGameMode != EnumGameMode.Creative)
                    tool.Itemstack.Collectible.DamageItem(api.World, player.Entity, tool, 1);
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.Get("potterscraft:carved"), EnumChatType.Notification);
            });
    }
}

internal sealed class CarvingDialog : GuiDialog
{
    public override string ToggleKeyCombinationCode => "potterscraft-inspect";
    readonly ElementBounds grid = ElementBounds.Fixed(16, 77, 252, 252);
    readonly bool locked;
    readonly char[] pixels;

    public CarvingDialog(ICoreClientAPI api, IClientNetworkChannel channel, int slot, string pattern) : base(api)
    {
        locked = Maker.Valid(pattern);
        pixels = (locked ? pattern : new string('.', 81)).ToCharArray();
        var bg = ElementBounds.Fixed(0, 0, 436, 393);
        var gui = api.Gui.CreateCompo("potterscraft-carve", ElementStdBounds.AutosizedMainDialog)
            .AddShadedDialogBG(bg)
            .AddDialogTitleBar("Maker’s stamp", () => TryClose())
            .BeginChildElements(bg)
            .AddStaticText(locked ? "Carved stamp · Read only" : "Click squares to sketch the impression",
                CairoFont.WhiteSmallText(), ElementBounds.Fixed(16, 43, 404, 29))
            .AddDynamicCustomDraw(grid, (ctx, surface, bounds) =>
            {
                double step = bounds.InnerWidth / 9;
                for (int i = 0; i < 81; i++)
                {
                    if (pixels[i] == '#') ctx.SetSourceRGB(.19, .09, .04);
                    else ctx.SetSourceRGB(.84, .62, .36);
                    ctx.Rectangle(bounds.drawX + i%9*step, bounds.drawY + i/9*step, step-1, step-1);
                    ctx.Fill();
                }
            }, "grid")
            .AddStaticText("Impression", CairoFont.WhiteSmallText(), ElementBounds.Fixed(294, 79, 130, 29))
            .AddDynamicCustomDraw(ElementBounds.Fixed(300, 110, 108, 108), (ctx, surface, bounds) =>
            {
                // Sketch in the same orientation as the fired foot. The player
                // need not mirror the pattern as they would on a physical die.
                double step = bounds.InnerWidth / 11;
                ctx.SetSourceRGB(.73, .42, .26);
                ctx.Rectangle(bounds.drawX, bounds.drawY, bounds.InnerWidth, bounds.InnerHeight);
                ctx.Fill();
                ctx.SetSourceRGB(.22, .10, .06);
                for (int i = 0; i < 81; i++)
                    if (pixels[i] == '#')
                        ctx.Rectangle(bounds.drawX + (1+i%9)*step, bounds.drawY + (1+i/9)*step, step, step);
                ctx.Fill();
            }, "preview");
        if (!locked)
        {
            gui.AddSmallButton("Sun", () => Reset(false), ElementBounds.Fixed(282, 232, 66, 36));
            gui.AddSmallButton("Moon", () => Reset(true), ElementBounds.Fixed(352, 232, 72, 36));
            gui.AddSmallButton("Clear", () => Reset(null), ElementBounds.Fixed(282, 278, 142, 36));
            gui.AddSmallButton("Carve permanently", () =>
            {
                string design = new(pixels);
                if (!Maker.Valid(design))
                {
                    api.TriggerIngameError(this, "blankstamp", Lang.Get("potterscraft:blank-stamp"));
                    return true;
                }
                channel.SendPacket(new CarveRequest { Slot = slot, Pixels = design });
                return TryClose();
            }, ElementBounds.Fixed(16, 342, 252, 37));
        }
        gui.AddSmallButton(locked ? "Close" : "Cancel", () => TryClose(), ElementBounds.Fixed(282, 342, 142, 37));
        SingleComposer = gui.EndChildElements().Compose();
    }

    bool Reset(bool? moon)
    {
        Array.Fill(pixels, '.');
        // Older Moon art has eight rows. Leave the last row uncut.
        if (moon.HasValue) string.Concat(Impression.Symbol(moon.Value)).ToCharArray().CopyTo(pixels, 0);
        Redraw();
        return true;
    }

    void Redraw()
    {
        foreach (string key in new[] { "grid", "preview" })
            ((GuiElementCustomDraw)SingleComposer.GetElement(key)).Redraw();
    }

    public override void OnMouseDown(MouseEvent args)
    {
        // Mouse positions are screen pixels, while the layout uses scaled GUI units.
        if (!locked && args.Button == EnumMouseButton.Left && grid.PointInside(args.X, args.Y))
        {
            int x = (int)((args.X - grid.absX) * 9 / grid.InnerWidth);
            int y = (int)((args.Y - grid.absY) * 9 / grid.InnerHeight);
            if (x is >= 0 and < 9 && y is >= 0 and < 9)
            {
                int index = y * 9 + x;
                pixels[index] = pixels[index] == '#' ? '.' : '#';
                Redraw();
            }
            args.Handled = true;
            return;
        }
        base.OnMouseDown(args);
    }
}
