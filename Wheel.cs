using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace PottersCraft;

public class PotterySystem : ModSystem
{
    public override void Start(ICoreAPI api)
    {
        api.RegisterBlockClass("PottersCraftWheel", typeof(Wheel));
        api.RegisterBlockEntityClass("PottersCraftWheel", typeof(WheelEntity));
    }
}

public class Wheel : Block
{
    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer player, BlockSelection sel)
    {
        if (!world.Claims.TryAccess(player, sel.Position, EnumBlockAccessFlags.Use)) return false;
        // Both sides receive clicks. Only the server may consume clay or award a vessel.
        // The frame ends at 8/16 of a block. Allow a little clearance above it for kicks.
        if (world.Side == EnumAppSide.Server && world.BlockAccessor.GetBlockEntity(sel.Position) is WheelEntity wheel)
            wheel.Use(player, sel.HitPosition.Y < 0.52);
        return true;
    }
}

/// <summary>Stores one shared workpiece per placed wheel, even when the potter leaves.</summary>
public class WheelEntity : BlockEntity
{
    public string Color = "";
    public int Height = 1, Rim = 3;
    // A fresh lump already has bowl proportions. Require a shaping action before payout.
    bool shaped;
    long stop;
    WheelRenderer renderer;
    // Short profiles stay bowls even with a narrow rim. These names map to vanilla raw block codes.
    public string Form => Height <= 2 ? "bowl" : Rim <= 2 && Height >= 4 ? "jug" : "crock";

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api is ICoreClientAPI client)
        {
            renderer = new WheelRenderer(client, this);
            client.Event.RegisterRenderer(renderer, EnumRenderStage.Opaque, "potterscraft");
        }
    }

    void Give(IPlayer player, ItemStack stack)
    {
        if (!player.InventoryManager.TryGiveItemstack(stack))
            Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(.5, 1, .5));
    }

    public void Use(IPlayer player, bool lower)
    {
        var slot = player.InventoryManager.ActiveHotbarSlot;
        var controls = player.Entity.Controls;
        var now = Api.World.ElapsedMilliseconds;
        if (Color == "")
        {
            var stack = slot.Itemstack;
            if (stack?.Collectible.Code.ToString() is not ("game:clay-red" or "game:clay-fire" or "game:clay-blue") || stack.StackSize < 2) return;
            Color = stack.Collectible.Code.Path[5..];
            slot.TakeOut(2);
            slot.MarkDirty();
        }
        else if (!slot.Empty) return;
        else if (lower && controls.Sneak)
        {
            var result = Api.World.GetBlock(new AssetLocation("game", $"{Form}-{Color}-raw"));
            if (result == null || result.Id == 0) return;
            var slotClay = new AssetLocation("game", "clay-" + Color);
            Color = "";
            Height = 1;
            Rim = 3;
            stop = 0;
            Give(player, shaped ? new ItemStack(result) : new ItemStack(Api.World.GetItem(slotClay), 2));
            shaped = false;
        }
        else if (lower)
        {
            stop = now + 12000;
        }
        else if (now < stop)
        {
            shaped = true;
            if (controls.Sneak) Rim = Math.Max(1, Rim - 1);
            else if (controls.Sprint) Rim = Math.Min(6, Rim + 1);
            else Height = Height % 5 + 1;
        }
        else return;
        MarkDirty();
    }

    public override void GetBlockInfo(IPlayer player, System.Text.StringBuilder text)
    {
        // The game appends blockdesc-wheel automatically. Only add workpiece details here.
        if (Color == "") return;
        string output = shaped ? Lang.Get($"game:block-{Form}-{Color}-raw")
                               : Lang.Get("potterscraft:untouched");
        text.AppendLine(Lang.Get("potterscraft:profile", output, Height, Rim));
    }

    public override void OnBlockBroken(IPlayer player = null)
    {
        if (Api.Side == EnumAppSide.Server && Color != "")
        {
            Api.World.SpawnItemEntity(new ItemStack(Api.World.GetItem(new AssetLocation("game", "clay-" + Color)), 2), Pos.ToVec3d().Add(.5,.5,.5));
            Color = "";
        }
        base.OnBlockBroken(player);
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetString("clay", Color);
        tree.SetInt("height", Height);
        tree.SetInt("rim", Rim);
        tree.SetBool("shaped", shaped);
        // Client clocks differ from the server's. Send a duration for animation only.
        // Reloading a save restores the clay but leaves the server's spin deadline unset.
        tree.SetInt("remaining", (int)Math.Clamp(stop - (Api?.World.ElapsedMilliseconds ?? 0), 0L, 12000L));
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor world)
    {
        base.FromTreeAttributes(tree, world);
        Color = tree.GetString("clay", "");
        Height = tree.GetInt("height", 1);
        Rim = tree.GetInt("rim", 3);
        shaped = tree.GetBool("shaped");
        renderer?.Sync(tree.GetInt("remaining"));
    }

    public override void OnBlockRemoved() { renderer?.Dispose(); base.OnBlockRemoved(); }
    public override void OnBlockUnloaded() { renderer?.Dispose(); base.OnBlockUnloaded(); }
}
