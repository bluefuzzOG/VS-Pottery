using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

namespace PottersCraft;

public class RakuBlock : Block
{
    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer player, BlockSelection sel)
    {
        if (!world.Claims.TryAccess(player, sel.Position, EnumBlockAccessFlags.Use)) return false;
        if (player is IServerPlayer server && world.BlockAccessor.GetBlockEntity(sel.Position) is RakuStation station)
        {
            var error = station.Use(server.InventoryManager);
            if (error != null) server.SendIngameError("raku", error);
        }
        return true;
    }
}

public class HotRaku : Item
{
    public override void GetHeldItemInfo(ItemSlot slot, StringBuilder text, IWorldAccessor world, bool debug)
    {
        base.GetHeldItemInfo(slot, text, world, debug);
        var data = slot.Itemstack.Attributes;
        text.AppendLine(RakuStation.Window(data.GetDouble("rakuUntil"), world.Calendar.TotalHours));
        text.AppendLine("Tongs in offhand · Place in a grass-lined reduction chamber");
        Maker.Describe(text, data.GetString(Maker.Key));
    }
}

public class RakuStation : BlockEntity
{
    const string Brick = "game:burnedbrick-fire", Grass = "game:drygrass", Copper = "game:metalbit-copper";
    const string Ivory = "potterscraft:glaze-cream", Wood = "game:firewood";
    bool Chamber => Block.Code.Path == "rakuchamber";
    double Now => Api.World.Calendar.TotalHours;
    // Kiln and chamber each hold one piece. A negative deadline means the
    // torch or lid has not been used. Only the server commits transitions.
    VesselProfile profile;
    bool built, lined, copper, glazed, burnished;
    int wood;
    double deadline = -1, until;
    string piece = "", mark = "", finish = "";
    bool Occupied => piece != "";
    internal static string Window(double end, double now) => end > now
        ? $"Cover within {Math.Ceiling((end - now) * 60)} game minutes"
        : "Transfer window passed · Smoke-black finish";

    ItemStack Item(string code, int count = 1) => Api.World.GetItem(new AssetLocation(code)) is Item item
        ? new ItemStack(item, count) : null;

    static bool Bisque(string code) => code.StartsWith("potterscraft:bisque-") && KilnEntity.Result(code) != null;
    static bool Tongs(IPlayerInventoryManager inventory) =>
        inventory.OffhandHotbarSlot?.Itemstack?.Collectible.Tool == EnumTool.Tongs;

    ItemStack Recover()
    {
        // Breaking a hot kiln cancels heat. An interrupted reduction can
        // salvage a black piece but never bypass the timed specialty finish.
        string color = deadline >= 0 && Now >= deadline ? finish : "smoke";
        var stack = Item(Chamber ? $"potterscraft:raku-{piece.Split('-')[1]}-{color}" : piece);
        if (stack == null) return null;
        Maker.Write(stack.Attributes, mark);
        Burnishing.Write(stack.Attributes, burnished);
        profile.Write(stack.Attributes);
        if (!Chamber && glazed) stack.Attributes.SetString(KilnEntity.GlazeKey, "cream");
        return stack;
    }

    void Clear()
    {
        profile = default;
        piece = mark = finish = "";
        glazed = lined = copper = burnished = false;
        wood = 0;
        deadline = -1;
        until = 0;
    }

    internal string Use(IPlayerInventoryManager inventory)
    {
        var slot = inventory.ActiveHotbarSlot;
        var held = slot.Itemstack;
        var code = held?.Collectible.Code.ToString();
        ItemStack payout = null;
        if (Chamber)
        {
            if (Occupied)
            {
                if (!slot.Empty) return "Use an empty hand on the lid.";
                if (deadline < 0)
                {
                    // Start the transfer window at extraction, not ignition.
                    // Lock the result at closure so unloading chunks cannot reroll it.
                    finish = !glazed || Now >= until ? "smoke" : copper ? "copper" : "crackle";
                    deadline = Now + 2;
                }
                else
                {
                    if (Now < deadline) return "Let the covered chamber cool.";
                    payout = Recover();
                    if (payout == null) return "Missing Raku vessel asset.";
                    Clear();
                }
            }
            else if (!lined && code == Grass)
            {
                Piece.Consume(slot);
                lined = true;
            }
            else if (lined && !copper && code == Copper)
            {
                Piece.Consume(slot);
                copper = true;
            }
            else if (slot.Empty && lined)
            {
                payout = Item(copper ? Copper : Grass);
                if (copper) copper = false;
                else lined = false;
            }
            else if (lined && code?.StartsWith("potterscraft:rakuhot-") == true)
            {
                if (!Tongs(inventory)) return "Put tongs in your offhand.";
                string input = held.Attributes.GetString("rakuInput", "");
                if (!Bisque(input) || code != "potterscraft:rakuhot-" + input.Split('-')[1])
                    return "This piece did not come from a Raku kiln.";
                piece = input;
                mark = held.Attributes.GetString(Maker.Key, "");
                glazed = held.Attributes.GetBool("rakuIvory");
                profile = VesselProfile.Read(held.Attributes);
                burnished = held.Attributes.GetBool(Burnishing.Key);
                until = held.Attributes.GetDouble("rakuUntil");
                Piece.Consume(slot);
            }
            else return lined ? "Bring hot pottery with tongs in your offhand." : "Line with one dry grass.";
        }
        else if (!built)
        {
            if (code != Brick || slot.StackSize < 4) return "Fit four fireclay bricks to the base.";
            slot.TakeOut(4);
            slot.MarkDirty();
            built = true;
        }
        else if (deadline >= 0)
        {
            if (Now < deadline) return "Wait for the piece to reach heat.";
            if (!slot.Empty || !Tongs(inventory)) return "Select an empty slot with tongs in your offhand.";
            // Keep vanilla tongs completely intact. The single hot stack
            // carries its own timestamp and signature through trades and saves.
            var hot = Item("potterscraft:rakuhot-" + piece.Split('-')[1]);
            if (hot == null) return "Missing hot pottery asset.";
            hot.Attributes.SetString("rakuInput", piece);
            hot.Attributes.SetBool("rakuIvory", glazed);
            hot.Attributes.SetDouble("rakuUntil", Now + .5);
            Maker.Write(hot.Attributes, mark);
            Burnishing.Write(hot.Attributes, burnished);
            profile.Write(hot.Attributes);
            slot.Itemstack = hot;
            slot.MarkDirty();
            Clear();
        }
        else if (!Occupied)
        {
            if (code == null || !Bisque(code)) return "Load one bisque bowl, jug or crock.";
            if (Glazing.Read(held) != GlazePattern.Full)
                return "Finish partially glazed bisque in a Potter’s kiln.";
            var coat = held.Attributes.GetString(KilnEntity.GlazeKey, "");
            if (coat is not ("" or "cream")) return "Use bare bisque or Ivory cream.";
            piece = code;
            mark = held.Attributes.GetString(Maker.Key, "");
            glazed = coat == "cream";
            profile = VesselProfile.Read(held.Attributes);
            burnished = held.Attributes.GetBool(Burnishing.Key);
            Piece.Consume(slot);
        }
        else if (slot.Empty)
        {
            payout = wood > 0 ? Item(Wood, wood) : Recover();
            if (payout == null) return "Missing kiln contents.";
            if (wood > 0) wood = 0;
            else Clear();
        }
        else if (code == Ivory && !glazed && wood == 0)
        {
            glazed = true;
            Piece.Consume(slot);
        }
        else if (code == Wood && wood < 2)
        {
            wood++;
            Piece.Consume(slot);
        }
        else if (wood == 2 && code == "game:torch-basic-lit-up")
        {
            deadline = Now + 4;
            wood = 0;
        }
        else return "Optional Ivory cream before fuel, then two firewood and a lit torch.";

        MarkDirty(true);
        if (payout != null && !inventory.TryGiveItemstack(payout))
            Api.World.SpawnItemEntity(payout, Pos.ToVec3d().Add(.5, 1, .5));
        return null;
    }

    public override void GetBlockInfo(IPlayer player, StringBuilder text)
    {
        if (Occupied) Maker.Describe(text, mark);
        if (deadline > Now) text.AppendLine($"{(Chamber ? "Reducing" : "Heating")} · {Math.Ceiling((deadline - Now) * 60)} game minutes");
        else if (deadline >= 0) text.AppendLine(Chamber ? "Cool · Collect empty-handed" : "Ready · Tongs in offhand, empty slot to lift");
        else if (Chamber) text.AppendLine(Occupied ? Window(until, Now) + " · Empty hand to cover" :
            !lined ? "Add dry grass" : (copper ? "Copper bed" : "Grass bed · Optional copper bit") + " · Add hot ware");
        else if (!built) text.AppendLine("Fit four fireclay bricks");
        else if (!Occupied) text.AppendLine("Load one bisque vessel");
        else text.AppendLine((glazed ? "Ivory cream" : "Bare") + (wood == 2 ? " · Light with a torch" : $" · Firewood {wood}/2"));
    }

    public override void ToTreeAttributes(ITreeAttribute t)
    {
        base.ToTreeAttributes(t);
        t.SetBool("built", built);
        t.SetBool("lined", lined);
        t.SetBool("copper", copper);
        t.SetBool("ivory", glazed);
        Burnishing.Write(t, burnished);
        profile.Write(t);
        t.SetInt("wood", wood);
        t.SetString("piece", piece);
        t.SetString("mark", mark);
        t.SetString("finish", finish);
        t.SetDouble("deadline", deadline);
        t.SetDouble("until", until);
    }

    public override void FromTreeAttributes(ITreeAttribute t, IWorldAccessor world)
    {
        base.FromTreeAttributes(t, world);
        built = t.GetBool("built");
        lined = t.GetBool("lined");
        copper = t.GetBool("copper");
        glazed = t.GetBool("ivory");
        profile = VesselProfile.Read(t);
        burnished = t.GetBool(Burnishing.Key);
        wood = Math.Clamp(t.GetInt("wood"), 0, 2);
        piece = t.GetString("piece", "");
        mark = t.GetString("mark", "");
        finish = t.GetString("finish", "");
        deadline = t.GetDouble("deadline", -1);
        until = t.GetDouble("until");
        if (piece != "" && !Bisque(piece)) Clear();
    }

    public override void OnBlockBroken(IPlayer player = null)
    {
        if (Api.Side == EnumAppSide.Server)
        {
            void Drop(ItemStack stack)
            {
                if (stack != null) Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(.5, .5, .5));
            }
            if (built) Drop(Item(Brick, 4));
            if (wood > 0) Drop(Item(Wood, wood));
            if (Occupied) Drop(Recover());
            else if (lined)
            {
                Drop(Item(Grass));
                if (copper) Drop(Item(Copper));
            }
            Clear();
            built = false;
        }
        base.OnBlockBroken(player);
    }

    public override bool OnTesselation(ITerrainMeshPool pool, ITesselatorAPI tess)
    {
        void Add(string name)
        {
            tess.TesselateShape(Block, Shape.TryGet(Api, new AssetLocation($"potterscraft:shapes/block/raku{name}.json")), out var mesh);
            pool.AddMeshData(mesh);
        }
        if (built) Add("stack");
        if (Chamber && deadline >= 0) Add("lid");
        else if (Occupied && (Chamber || deadline >= 0)) Add("coals");
        else if (lined) Add("bed");
        return false;
    }
}
