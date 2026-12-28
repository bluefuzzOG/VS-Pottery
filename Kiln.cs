using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace PottersCraft;

public class PotteryKiln : Block
{
    // The inventory item and unfinished masonry share the base name. Read
    // the synced stage at this position so neighboring kilns stay independent.
    public override string GetPlacedBlockName(IWorldAccessor world, BlockPos pos) =>
        world.BlockAccessor.GetBlockEntity(pos) is KilnEntity { Assembled: true }
            ? Lang.Get("potterscraft:kiln-assembled") : base.GetPlacedBlockName(world, pos);

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer player, BlockSelection sel)
    {
        if (!world.Claims.TryAccess(player, sel.Position, EnumBlockAccessFlags.Use)) return false;
        // Only the server moves inventory and starts the shared calendar clock.
        if (player is IServerPlayer server && world.BlockAccessor.GetBlockEntity(sel.Position) is KilnEntity kiln)
        {
            var error = kiln.Use(server.InventoryManager, server.Entity.Controls.Sneak);
            if (error != null) server.SendIngameError("potterykiln", error);
        }
        return true;
    }
}

public class KilnEntity : BlockEntity
{
    const string Brick = "game:burnedbrick-fire", Clay = "game:clay-fire", Wood = "game:firewood";
    const int Capacity = 4, Fuel = 4, Built = 3;
    int stage, wood;
    internal bool Assembled => stage == Built;
    // Keep each mark paired with its input even when identical bowls share a batch.
    readonly record struct Entry(string Code, string Mark, string Coat, bool Burnished, VesselProfile Profile, GlazePattern Pattern);
    readonly List<Entry> load = new();
    internal const string GlazeKey = "potterscraftGlaze";
    internal static readonly string[] Finishes = ["cream", "red", "brown"];
    internal const string RawTile = "potterscraft:testtile-green", BisqueTile = "potterscraft:testtile-bisque";

    // Both stages of a tile are items in our domain. The domain alone
    // no longer tells us which firing a batch needs.
    static bool IsBisque(string code) => code == BisqueTile || code.StartsWith("potterscraft:bisque-");

    // Only bisque accepts a coat. Missing fields in older saves mean bare clay.
    static string ReadCoat(string code, string coat) =>
        IsBisque(code) && Finishes.Contains(coat) ? coat : "";

    static string FiredCode(string code, string coat) => coat == "" ? Result(code) :
        code == BisqueTile ? $"potterscraft:testtile-{coat}" :
        $"game:{code.Split('-')[1]}-{coat}-fired";

    ItemStack Unpack(Entry piece)
    {
        var stack = Stack(Fired && Remaining <= 0 ? FiredCode(piece.Code, piece.Coat) : piece.Code);
        // Cold unloading and interrupted firings return coated bisque.
        if (stack != null && piece.Coat != "") stack.Attributes.SetString(GlazeKey, piece.Coat);
        if (stack != null) Maker.Write(stack.Attributes, piece.Mark);
        if (stack != null) Burnishing.Write(stack.Attributes, piece.Burnished);
        if (stack != null) piece.Profile.Write(stack.Attributes);
        if (stack != null && piece.Coat != "" && piece.Code != BisqueTile)
            Glazing.Write(stack, piece.Pattern, Result(piece.Code).Split('-')[1]);
        return stack;
    }
    // Absolute hours let a batch finish even while the chunk is unloaded.
    double finish = -1;
    double Remaining => finish - Api.World.Calendar.TotalHours;
    bool Fired => finish >= 0;
    internal string Phase => !Fired ? "Cold" : Remaining > 10 ? "Preheating" :
        Remaining > 4 ? "Firing" : Remaining > 0 ? "Cooling" : "Ready";

    // Whitelist exact vanilla inputs. Red clay uses the vanilla earthyorange finish.
    internal static string Result(string code)
    {
        if (code == RawTile) return BisqueTile;
        if (code == BisqueTile) return "potterscraft:testtile-bare";
        var parts = code.Split('-');
        bool raw = parts.Length == 3 && parts[0] is "game:bowl" or "game:crock" or "game:jug" && parts[2] == "raw";
        bool bisque = parts.Length == 3 && parts[0] == "potterscraft:bisque" && parts[1] is "bowl" or "crock" or "jug";
        if (!raw && !bisque) return null;
        string color = parts[raw ? 1 : 2];
        if (color is not ("fire" or "red" or "blue")) return null;
        return raw ? $"potterscraft:bisque-{parts[0][5..]}-{color}" :
            $"game:{parts[1]}-{(color == "red" ? "earthyorange" : color)}-fired";
    }

    ItemStack Stack(string code, int count = 1)
    {
        var id = new AssetLocation(code);
        if (code.EndsWith("-fired") || code.EndsWith("-raw"))
            return Api.World.GetBlock(id) is Block b && b.Id != 0 ? new ItemStack(b, count) : null;
        return Api.World.GetItem(id) is Item item ? new ItemStack(item, count) : null;
    }

    internal string Use(IPlayerInventoryManager inventory, bool sneak = false)
    {
        var slot = inventory.ActiveHotbarSlot;
        var code = slot.Itemstack?.Collectible.Code.ToString();
        ItemStack payout = null;
        if (!Assembled)
        {
            int count = stage == 2 ? 1 : 4;
            if (code != (stage == 2 ? Clay : Brick) || slot.StackSize < count)
                return stage == 2 ? "Seal the joints with fire clay." : "Hold four fireclay bricks.";
            slot.TakeOut(count);
            slot.MarkDirty();
            stage++;
        }
        else if (Fired && Remaining > 0) return "Wait until the kiln has cooled.";
        else if (slot.Empty)
        {
            // Unpack cold fuel first. Clear each entry before giving it to prevent repeat payouts.
            if (wood > 0) { payout = Stack(Wood, wood); wood = 0; }
            else if (load.Count > 0)
            {
                payout = Unpack(load[^1]);
                if (payout == null) return "Missing vessel asset. Check the mod installation.";
                load.RemoveAt(load.Count - 1);
                if (load.Count == 0) finish = -1;
            }
            else return "Load a raw or bisque vessel or test tile.";
        }
        else if (Fired) return "Empty your hand to unload the kiln.";
        else if (code.StartsWith("potterscraft:glaze-"))
        {
            // Apply to one visible target under the same server-side claim
            // check as loading. Repeated clicks cannot spend a second dose.
            if (wood != 0) return "Remove the firewood before glazing.";
            if (load.Count == 0 || !IsBisque(load[^1].Code))
                return "Load a bisque vessel or test tile first.";
            var target = load[^1];
            if (target.Coat != "") return "The last piece is already coated.";
            var coat = ReadCoat(target.Code, code["potterscraft:glaze-".Length..]);
            if (coat == "" || Stack(FiredCode(target.Code, coat)) == null) return "Unavailable glaze finish.";
            // Resolve the player's gesture and tool together on the server.
            // Never silently spend a dose on a shape that cannot show bands.
            bool brush = inventory.OffhandHotbarSlot?.Itemstack?.Collectible.Code.ToString() == "potterscraft:glazebrush";
            if ((brush || sneak) && (target.Code == BisqueTile || target.Profile.Code == 0))
                return "Partial glazing needs wheel-thrown bisque. Stand and remove the brush for a full dip.";
            var pattern = brush ? (sneak ? GlazePattern.Band : GlazePattern.Rim)
                : (sneak ? GlazePattern.Half : GlazePattern.Full);
            load[^1] = target with { Coat = coat, Pattern = pattern };
            Piece.Consume(slot);
        }
        else if (code == "game:torch-basic-lit-up")
        {
            if (load.Count == 0 || wood != Fuel) return "Load pottery and four firewood first.";
            finish = Api.World.Calendar.TotalHours + 12;
            wood = 0;
        }
        else if (code == Wood)
        {
            if (load.Count == 0 || wood == Fuel) return "Load pottery first. Four firewood fill the firebox.";
            wood++;
            Piece.Consume(slot);
        }
        else
        {
            if (Result(code) == null) return "Use raw or bisque bowls, crocks, jugs or test tiles.";
            if (load.Count >= Capacity || wood > 0) return "Unload fuel or make room first.";
            if (load.Count > 0 && IsBisque(code) != IsBisque(load[0].Code))
                return "Fire raw and bisque pieces separately.";
            var coat = ReadCoat(code, slot.Itemstack.Attributes.GetString(GlazeKey, ""));
            if (Stack(FiredCode(code, coat)) == null) return "Unavailable glaze finish.";
            load.Add(new(code, slot.Itemstack.Attributes.GetString(Maker.Key, ""), coat,
                slot.Itemstack.Attributes.GetBool(Burnishing.Key), VesselProfile.Read(slot.Itemstack.Attributes),
                coat == "" ? GlazePattern.Full : Glazing.Read(slot.Itemstack)));
            Piece.Consume(slot);
        }
        MarkDirty(true);
        if (payout != null && !inventory.TryGiveItemstack(payout))
            Api.World.SpawnItemEntity(payout, Pos.ToVec3d().Add(.5, 1, .5));
        return null;
    }

    public override void GetBlockInfo(IPlayer player, System.Text.StringBuilder text)
    {
        if (!Assembled)
        {
            text.AppendLine(stage switch { 0 => "Firebox · Add 4 fireclay bricks",
                1 => "Chamber · Add 4 fireclay bricks", _ => "Seal joints with 1 fire clay" });
            return;
        }
        if (load.Count == 0) { text.AppendLine("Load up to 4 raw or bisque vessels or test tiles"); return; }
        text.AppendLine($"{(IsBisque(load[0].Code) ? "Final firing" : "Bisque firing")} · {load.Count}/4");
        if (!Fired && IsBisque(load[^1].Code))
        {
            var last = load[^1];
            var shape = last.Code == BisqueTile ? "test tile" : last.Code.Split('-')[1];
            text.AppendLine($"Last loaded · {shape} · " +
                (last.Coat != "" ? last.Coat + " · " + Lang.Get("potterscraft:pattern-" + (int)last.Pattern) : wood == 0 ? "Apply glaze or leave bare" : "Bare"));
        }
        if (Fired) text.AppendLine(Remaining > 0 ? $"{Phase} · {Math.Ceiling(Remaining * 60)} game minutes until cool" : "Ready · Collect empty-handed");
        else text.AppendLine((wood == Fuel ? "Light with a lit torch" : $"Firewood {wood}/4") + " · Empty hand to unload");
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetInt("masonry", stage);
        tree.SetInt("fuel", wood);
        tree.SetDouble("finish", finish);
        // Retain the v0.6 batch field. Old kilns have no indexed signatures.
        for (int i = 0; i < load.Count; i++) load[i].Profile.Write(tree, "profile" + i);
        for (int i = 0; i < load.Count; i++) tree.SetInt("pattern" + i, (int)load[i].Pattern);
        tree.SetString("batch", string.Join(",", load.Select(p => p.Code)));
        for (int i = 0; i < load.Count; i++) tree.SetBool("burnished" + i, load[i].Burnished);
        for (int i = 0; i < load.Count; i++) tree.SetString("maker" + i, load[i].Mark);
        for (int i = 0; i < load.Count; i++) tree.SetString("glaze" + i, load[i].Coat);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor world)
    {
        base.FromTreeAttributes(tree, world);
        stage = Math.Clamp(tree.GetInt("masonry"), 0, Built);
        load.Clear();
        // Codes survive numeric ID remapping. Replace the client snapshot on every sync.
        var codes = tree.GetString("batch", "").Split(',');
        for (int i = 0; i < Math.Min(Capacity, codes.Length); i++)
            if (Result(codes[i]) != null) load.Add(new(codes[i], tree.GetString("maker" + i, ""),
                ReadCoat(codes[i], tree.GetString("glaze" + i, "")), tree.GetBool("burnished" + i), VesselProfile.Read(tree, "profile" + i),
                Glazing.Read(tree.GetInt("pattern" + i))));
        finish = load.Count == 0 ? -1 : tree.GetDouble("finish", -1);
        wood = Fired ? 0 : Math.Clamp(tree.GetInt("fuel"), 0, Fuel);
    }

    public override void OnBlockBroken(IPlayer player = null)
    {
        if (Api.Side == EnumAppSide.Server)
        {
            void Drop(string code, int count)
            {
                if (count > 0 && Stack(code, count) is ItemStack stack)
                    Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(.5, .5, .5));
            }
            // Dismantling hot masonry cancels the firing. Spent fuel and mortar stay spent.
            Drop(Brick, Math.Min(stage, 2) * 4);
            Drop(Wood, wood);
            foreach (var piece in load)
                if (Unpack(piece) is ItemStack vessel)
                    Api.World.SpawnItemEntity(vessel, Pos.ToVec3d().Add(.5, .5, .5));
            load.Clear();
            stage = wood = 0;
            finish = -1;
        }
        base.OnBlockBroken(player);
    }

    // Refresh the ember mesh only on heat transitions, never every frame.
    bool glowing;
    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api.Side == EnumAppSide.Client) RegisterGameTickListener(_ =>
        {
            bool hot = Fired && Remaining > 4;
            if (glowing == hot) return;
            glowing = hot;
            MarkDirty(true);
        }, 1000);
    }

    public override bool OnTesselation(ITerrainMeshPool pool, ITesselatorAPI tess)
    {
        void Add(string name)
        {
            tess.TesselateShape(Block, Shape.TryGet(Api, new AssetLocation($"potterscraft:shapes/block/{name}.json")), out var mesh);
            pool.AddMeshData(mesh);
        }
        if (stage >= 1) Add("firebox");
        if (stage >= 2) Add("chamber");
        if (Assembled) Add("crown");
        if (glowing) Add("embers");
        else if (wood > 0) Add("kindling");
        return false;
    }
}
