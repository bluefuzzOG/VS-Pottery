using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace PottersCraft;

// Inspection is local to the viewer. Never replace a stack, change its orientation
// attribute or edit a shared mesh. This also works for a borrowed stack in Survival.
internal sealed class FootDialog : GuiDialog
{
    public override string ToggleKeyCombinationCode => "potterscraft-inspect";
    readonly ItemStack vessel;
    readonly string mark;

    internal static bool IsVessel(ItemStack stack) =>
        stack?.Item?.Code is { Domain: "potterscraft" } raku &&
        raku.Path.Split('-') is ["raku", "bowl" or "jug" or "crock", "crackle" or "copper" or "smoke"] ||
        stack?.Block?.Code is { Domain: "game" } code &&
        code.Path.Split('-') is ["bowl" or "jug" or "crock", _, "fired" or "raw"] ||
        stack?.Item?.Code is { Domain: "potterscraft" } item && item.Path.StartsWith("bisque-") &&
            KilnEntity.Result(item.ToString()) != null;

    // Vanilla liquid containers and meal crocks store their per-slot stacks
    // below contents. Empty slots may still be present after pouring.
    internal static bool Empty(ItemStack stack)
    {
        var data = stack.Attributes;
        if (data.GetDecimal("quantityServings") > 0 || data.GetBool("sealed")) return false;
        if (!data.HasAttribute("contents")) return true;
        return data["contents"] is ITreeAttribute slots && slots.All(slot =>
            slot.Value is ItemstackAttribute item && item.value is null or { StackSize: <= 0 });
    }

    public FootDialog(ICoreClientAPI api, ItemStack stack) : base(api)
    {
        vessel = stack;
        mark = stack.Attributes.GetString(Maker.Key, "");
        var label = new System.Text.StringBuilder();
        Maker.Describe(label, mark);
        var bg = ElementBounds.Fixed(0, 0, 400, 396);
        SingleComposer = api.Gui.CreateCompo("potterscraft-inspect", ElementStdBounds.AutosizedMainDialog)
            .AddShadedDialogBG(bg)
            .AddDialogTitleBar(stack.GetName(), () => TryClose())
            .BeginChildElements(bg)
            .AddStaticCustomDraw(ElementBounds.Fixed(12, 42, 376, 284), (ctx, surface, bounds) =>
                Draw(ctx, bounds.drawX, bounds.drawY, bounds.InnerWidth, bounds.InnerHeight))
            .AddStaticText(mark.Length == 0 ? Lang.Get("potterscraft:unsigned") : label.ToString().Trim(),
                CairoFont.WhiteSmallText(), ElementBounds.Fixed(18, 338, 364, 54))
            .EndChildElements().Compose();
    }

    public override void OnRenderGUI(float dt)
    {
        if (capi.World.Player.InventoryManager.ActiveHotbarSlot.Itemstack != vessel ||
            !Empty(vessel) || vessel.Attributes.GetString(Maker.Key, "") != mark)
        {
            TryClose();
            return;
        }
        base.OnRenderGUI(dt);
    }

    void Draw(Context ctx, double x, double y, double width, double height)
    {
        // Bisque is an item, so use the corresponding fired form for its silhouette.
        var block = vessel.Block ?? capi.World.GetBlock(new AssetLocation(KilnEntity.Result(vessel.Item.Code.ToString())));
        var mesh = capi.TesselatorManager.GetDefaultBlockMesh(block);
        if (mesh == null || mesh.VerticesCount < 4) return;
        // Look up at the foot, tilted 30 degrees to keep the silhouette visible.
        // Coordinates are block fractions. Increasing height projects down the page.
        const double tilt = .5, front = .8660254;
        var points = Enumerable.Range(0, mesh.VerticesCount).Select(i =>
        {
            var p = mesh.xyz;
            double u = p[3*i] - .5, h = p[3*i+1], v = p[3*i+2] - .5;
            return (X:u, Y:h*tilt + v*front, Depth:v*tilt - h*front, H:h);
        }).ToArray();
        double top = points.Min(p => p.Y), bottom = points.Max(p => p.Y);
        double scale = Math.Min(width / (2*points.Max(p => Math.Abs(p.X))), height / (bottom-top)) * .91;
        if (!double.IsFinite(scale)) return;
        ctx.Save();
        ctx.Translate(x + width/2, y + height/2 - scale*(top+bottom)/2);
        ctx.Scale(scale, scale);
        var (r,g,b) = vessel.Item != null ? (.86,.66,.48) :
            block.Code.Path.EndsWith("-blue-raw") ? (.52,.58,.65) : block.Code.Path.Split('-')[1] switch
        {
            "cream" => (.89,.81,.65), "red" => (.68,.27,.19), "brown" => (.43,.26,.16),
            "earthyorange" => (.83,.46,.26), "fire" => (.71,.62,.48), _ => (.62,.44,.32)
        };
        // The engine emits four vertices per face. Paint back to front, then
        // impress the stamp on the nearest horizontal plane at model height zero.
        foreach (var face in points.Chunk(4).Where(f => f.Length == 4).OrderBy(f => f.Average(p => p.Depth)))
        {
            double light = face.All(p => Math.Abs(p.H) < .001) ? 1.22 :
                .88 - face.Average(p => p.X + p.H)*.6;
            ctx.MoveTo(face[0].X,face[0].Y);
            foreach (var p in face.Skip(1)) ctx.LineTo(p.X,p.Y);
            ctx.ClosePath();
            ctx.SetSourceRGB(r*light,g*light,b*light);
            ctx.FillPreserve();
            ctx.SetSourceRGBA(.15,.08,.04,.55);
            ctx.LineWidth = 1/scale;
            ctx.Stroke();
        }
        var parts = mark.Split(' ', 3);
        if (parts.Length == 3 && Maker.Rows(parts[0]) is { } rows)
        {
            // The smallest foot (crock) spans four sixteenths of a block.
            double unit = (block.Code.Path.Split('-')[0] switch
                { "bowl" => 5, "jug" => 6, _ => 4 }) / 16d / 24;
            ctx.Scale(unit, unit*front);
            Impress(ctx, rows, parts[1]);
        }
        ctx.Restore();
    }

    static void Impress(Context ctx, string[] rows, string initials)
    {
        // Pixel masks avoid relying on celestial glyphs in the game's font.
        ctx.SetFontSize(7);
        var ext = ctx.TextExtents(initials);
        foreach (double offset in new[] { .35, 0 })
        {
            ctx.Save();
            ctx.Translate(0,offset);
            if (offset > 0) ctx.SetSourceRGBA(1,.85,.62,.8);
            else ctx.SetSourceRGBA(.16,.075,.03,.95);
            for (int row=0; row<rows.Length; row++)
            for (int col=0; col<9; col++)
                if (rows[row][col] == '#') ctx.Rectangle(col-4.5,row-8,1,1);
            ctx.Fill();
            ctx.MoveTo(-ext.Width/2-ext.XBearing,8);
            ctx.ShowText(initials);
            ctx.Restore();
        }
    }
}
