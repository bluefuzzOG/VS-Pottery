using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace PottersCraft;

public class DryingRack : Block
{
    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer player, BlockSelection sel)
    {
        if (!world.Claims.TryAccess(player, sel.Position, EnumBlockAccessFlags.Use)) return false;
        if (player is IServerPlayer server && world.BlockAccessor.GetBlockEntity(sel.Position) is RackEntity rack)
        {
            // Both long faces use the same vertical split. Top face selects upper.
            bool skip = server.WorldData.CurrentGameMode == EnumGameMode.Creative &&
                server.HasPrivilege(Privilege.controlserver) && server.Entity.Controls.Sneak;
            var error = rack.Use(sel.HitPosition.Y >= .5 ? 1 : 0, server.InventoryManager, skip);
            if (error != null) server.SendIngameError("rack", error);
        }
        return true;
    }
}

public class RackEntity : BlockEntity
{
    // Immutable snapshots keep chunk tessellation independent of server inventory edits.
    internal sealed record Shelf(Piece Pot, double Deadline);
    internal readonly Shelf[] Shelves = new Shelf[2];

    internal string Use(int index, IPlayerInventoryManager inventory, bool skip)
    {
        var shelf = Shelves[index];
        var slot = inventory.ActiveHotbarSlot;
        double now = Api.World.Calendar.TotalHours;
        ItemStack payout = null;
        if (shelf == null)
        {
            var pot = Piece.Unpack(slot.Itemstack);
            if (pot == null || pot.Kind == "leatherware") return "Hold a loaded bat or trimmed pot.";
            Shelves[index] = new(pot, now + (pot.Kind == "loadedbat" ? 4 : 8));
            Piece.Consume(slot);
        }
        else if (now < shelf.Deadline)
        {
            if (!skip || !slot.Empty) return "Still drying.";
            Shelves[index] = shelf with { Deadline = now };
        }
        else if (slot.Itemstack?.Collectible.Code.ToString() == Burnishing.Tool)
        {
            var p = shelf.Pot;
            if (p.Kind == "trimmedware") return "Burnish before trimming.";
            if (p.Burnished) return "Already burnished.";
            // Keep this shelf's deadline and bat. The other shelf is independent.
            Shelves[index] = shelf with { Pot = p with { Passes = p.Passes + 1 } };
        }
        else if (shelf.Pot.Kind == "loadedbat")
        {
            if (slot.Itemstack?.Collectible.Code.ToString() != "potterscraft:cutwire")
                return "Use the cutting wire.";
            payout = new ItemStack(Api.World.GetItem(new AssetLocation("potterscraft:bat")));
            Shelves[index] = new(shelf.Pot with { Kind = "leatherware" }, now);
        }
        else
        {
            if (!slot.Empty) return "Select an empty hand.";
            var p = shelf.Pot;
            if (p.Kind == "leatherware") payout = p.Pack(Api.World);
            else
            {
                var block = Api.World.GetBlock(new AssetLocation("game", $"{p.Form}-{p.Color}-raw"));
                if (block == null || block.Id == 0) return "Raw vessel unavailable.";
                payout = new ItemStack(block);
                Maker.Write(payout.Attributes, p.Mark);
                Burnishing.Write(payout.Attributes, p.Burnished);
                new VesselProfile(p.Height, p.Rim, p.Smooth).Write(payout.Attributes);
            }
            Shelves[index] = null;
        }
        MarkDirty(true);
        if (payout != null && !inventory.TryGiveItemstack(payout))
            Api.World.SpawnItemEntity(payout, Pos.ToVec3d().Add(.5, 1, .5));
        return null;
    }

    public override void GetBlockInfo(IPlayer player, System.Text.StringBuilder text)
    {
        for (int i = 1; i >= 0; i--)
        {
            var shelf = Shelves[i];
            text.Append(i == 1 ? "Upper · " : "Lower · ");
            if (shelf == null) { text.AppendLine("Empty · Place loaded bat or trimmed pot"); continue; }
            var p = shelf.Pot;
            Maker.Describe(text, p.Mark);
            text.Append($"{p.Color} {p.Form} · ");
            double left = shelf.Deadline - Api.World.Calendar.TotalHours;
            if (p.Burnished || left <= 0 && p.Kind != "trimmedware")
                text.Append(Burnishing.Hint(p.Passes, p.Smooth) + " · ");
            text.AppendLine(left > 0 ? $"{Math.Ceiling(left * 60)} game minutes left" :
                p.Kind == "loadedbat" ? "Leather-hard · Cut with wire" :
                p.Kind == "leatherware" ? "Take to wheel" : "Bone dry · Collect");
        }
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        for (int i = 0; i < 2; i++)
        {
            var data = new TreeAttribute();
            if (Shelves[i] is Shelf shelf)
            {
                shelf.Pot.Save(data);
                data.SetDouble("deadline", shelf.Deadline);
            }
            tree["shelf" + i] = data;
        }
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor world)
    {
        base.FromTreeAttributes(tree, world);
        for (int i = 0; i < 2; i++)
        {
            var data = tree.GetTreeAttribute("shelf" + i);
            Shelves[i] = Piece.Read(data) is Piece p ? new(p, data.GetDouble("deadline")) : null;
        }
    }

    public override void OnBlockBroken(IPlayer player = null)
    {
        // Moving an unfinished pot resets this drying interval on its next rack.
        if (Api.Side == EnumAppSide.Server)
            for (int i = 0; i < 2; i++)
                if (Shelves[i] is Shelf shelf)
                {
                    Shelves[i] = null;
                    Api.World.SpawnItemEntity(shelf.Pot.Pack(Api.World), Pos.ToVec3d().Add(.5, .5, .5));
                }
        base.OnBlockBroken(player);
    }

    // Each opening leaves 7 units. A full-height jug plus bat needs 7.95 × .8 + .5.
    internal const float ShelfScale = .8f;
    public override bool OnTesselation(ITerrainMeshPool pool, ITesselatorAPI tess)
    {
        for (int i = 0; i < 2; i++)
        {
            if (Shelves[i] is not Shelf shelf) continue;
            var p = shelf.Pot;
            var clay = p.Color == "blue" ? "clay" : "clay" + p.Color;
            // Shelf surfaces are at 1 and 9 model units. Fit the tallest jug
            // below the next shelf, including the half-unit bat underneath.
            float y = (1 + i * 8) / 16f;
            if (p.Kind == "loadedbat")
            {
                tess.TesselateShape(Block, Shape.TryGet(Api, new AssetLocation("potterscraft:shapes/block/bat.json")), out var bat);
                pool.AddMeshData(bat.Translate(0, y, 0));
                y += .5f / 16;
            }
            tess.TesselateShape(Block, Shape.TryGet(Api, new AssetLocation($"potterscraft:shapes/block/{clay}.json")), out var mesh);
            WheelRenderer.Profile(mesh, p.Height, p.Rim, p.Smooth, p.Kind == "trimmedware");
            if (p.Burnished) Burnishing.Polish(mesh, p.Kind == "trimmedware"
                ? Burnishing.Surface.DryOrBisque : Burnishing.Surface.LeatherHard);
            mesh.Translate(0, -11f/16, 0).Scale(new Vec3f(.5f, 0, .5f), ShelfScale, ShelfScale, ShelfScale);
            pool.AddMeshData(mesh.Translate(0, y, 0));
        }
        return false;
    }
}
