using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace PottersCraft;

internal enum WheelAction { Load, Kick, Center, Open, Raise, Compress, Narrow, Widen, Lift, Dry, Turn, Skim, Hollow, Advance, Mount, Rib, Stamp, Cut, Burnish }
// Saved numeric values. Keep these stable across versions.
internal enum ThrowStage { Lump = 0, Centered = 1, Opened = 2, Pulled = 3 }

public partial class PotterySystem : ModSystem
{
    CarvingDialog carving;
    FootDialog inspection;
    bool groundHooks;

    public override void Dispose()
    {
        if (groundHooks) GroundPots.Stop();
        inspection?.TryClose();
        inspection?.Dispose();
        carving?.TryClose();
        carving?.Dispose();
        base.Dispose();
    }
    // A tooltip is client-only. Attaching an unnamed behavior before the server
    // serializes item definitions sends a null registry key and prevents joining.
    public override void StartClientSide(ICoreClientAPI api)
    {
        var carvingChannel = api.Network.RegisterChannel(CarvingChannel).RegisterMessageType<CarveRequest>();
        api.Event.BlockTexturesLoaded += () => AttachMakerTooltips(api);
        api.Input.RegisterHotKey("potterscraft-inspect", Lang.Get("potterscraft:inspect"), GlKeys.I,
            HotkeyType.CharacterControls, ctrlPressed: true);
        api.Input.SetHotKeyHandler("potterscraft-inspect", _ =>
        {
            if (inspection?.IsOpened() == true) return inspection.TryClose();
            if (carving?.IsOpened() == true) return carving.TryClose();
            var inventory = api.World.Player?.InventoryManager;
            var stack = inventory?.ActiveHotbarSlot.Itemstack;
            if (stack?.Collectible.Code.ToString() == "potterscraft:stamp")
            {
                var pixels = stack.Attributes.GetString(Maker.Pattern);
                if (!Maker.Valid(pixels) && Chisel(inventory) == null)
                {
                    api.TriggerIngameError(this, "needchisel", Lang.Get("potterscraft:need-chisel"));
                    return true;
                }
                carving?.Dispose();
                carving = new CarvingDialog(api, carvingChannel, inventory.ActiveHotbarSlotNumber, pixels);
                return carving.TryOpen();
            }
            if (!FootDialog.IsVessel(stack)) return false;
            if (!FootDialog.Empty(stack))
            {
                api.TriggerIngameError(this, "filledpot", Lang.Get("potterscraft:empty-first"));
                return true;
            }
            inspection?.Dispose();
            inspection = new FootDialog(api, stack);
            return inspection.TryOpen();
        });
    }

    static void AttachMakerTooltips(ICoreClientAPI api)
    {
        Attach(api.World.GetItem(new AssetLocation(KilnEntity.BisqueTile)));
        foreach (var form in new[] { "bowl", "crock", "jug" })
        {
            foreach (var finish in new[] { "crackle", "copper", "smoke" })
                Attach(api.World.GetItem(new AssetLocation($"potterscraft:raku-{form}-{finish}")));
            foreach (var finish in KilnEntity.Finishes)
                Attach(api.World.GetBlock(new AssetLocation($"game:{form}-{finish}-fired")));
            foreach (var clay in new[] { "red", "fire", "blue" })
            {
                string raw = $"game:{form}-{clay}-raw";
                string bisque = KilnEntity.Result(raw);
                Attach(api.World.GetBlock(new AssetLocation(raw)));
                Attach(api.World.GetItem(new AssetLocation(bisque)));
                Attach(api.World.GetBlock(new AssetLocation(KilnEntity.Result(bisque))));
            }
        }

        static void Attach(CollectibleObject obj)
        {
            if (obj == null || obj.Id == 0 || obj.CollectibleBehaviors?.Any(b => b is MakerInfo) == true) return;
            var info = new MakerInfo(obj);
            info.Initialize(JsonObject.FromJson("{}"));
            obj.CollectibleBehaviors = [.. obj.CollectibleBehaviors ?? [], info];
        }
    }

    public override void Start(ICoreAPI api)
    {
        GroundPots.Start();
        groundHooks = true;
        api.RegisterItemClass("PottersCraftPiece", typeof(WorkpieceItem));
        api.RegisterItemClass("PottersCraftHotRaku", typeof(HotRaku));
        api.RegisterBlockClass("PottersCraftRaku", typeof(RakuBlock));
        api.RegisterBlockEntityClass("PottersCraftRaku", typeof(RakuStation));
        api.RegisterBlockClass("PottersCraftKiln", typeof(PotteryKiln));
        api.RegisterBlockEntityClass("PottersCraftKiln", typeof(KilnEntity));
        api.RegisterBlockClass("PottersCraftRack", typeof(DryingRack));
        api.RegisterBlockEntityClass("PottersCraftRack", typeof(RackEntity));
        api.RegisterBlockEntityClass("PottersCraftFrame", typeof(FrameEntity));
        api.RegisterBlockClass("PottersCraftWheel", typeof(Wheel));
        api.RegisterBlockEntityClass("PottersCraftWheel", typeof(WheelEntity));
    }
}

public class Wheel : Block
{
    public override string GetPlacedBlockName(IWorldAccessor world, BlockPos pos) =>
        world.BlockAccessor.GetBlockEntity(pos) is FrameEntity { Ready: true }
            ? Lang.Get("potterscraft:block-wheel") : base.GetPlacedBlockName(world, pos);

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer player, BlockSelection sel)
    {
        if (!world.Claims.TryAccess(player, sel.Position, EnumBlockAccessFlags.Use)) return false;
        // Both sides receive clicks. Only the server may consume clay or award a vessel.
        // The frame ends at 8/16 of a block. Allow a little clearance above it for kicks.
        if (world.Side == EnumAppSide.Server && world.BlockAccessor.GetBlockEntity(sel.Position) is WheelEntity wheel)
        {
            // Broadcast only accepted actions. A kick refreshes spin without advancing assembly.
            void Play(string sound) =>
                world.PlaySoundAt(new AssetLocation("game", "sounds/" + sound), sel.Position, .5, null, true, 12f, .5f);
            if (!wheel.Ready)
            {
                int before = wheel.Stage;
                if (wheel.Assemble(player.InventoryManager.ActiveHotbarSlot, sel.HitPosition))
                    Play(before == wheel.Stage ? "block/woodcreak_1" : before >= 4 ? "player/knap1"
                        : before == 0 ? "block/loosestone1" : "block/wood-tool");
                return true;
            }
            var controls = player.Entity.Controls;
            var action = wheel.ActionAt(sel.HitPosition, controls.Sneak, controls.Sprint);
            if (player.InventoryManager.ActiveHotbarSlot.Itemstack?.Collectible.Code.ToString() == "potterscraft:rib")
                action = WheelAction.Rib;
            if (player.InventoryManager.ActiveHotbarSlot.Itemstack?.Collectible.Code.ToString() == "potterscraft:stamp")
                action = WheelAction.Stamp;
            if (sel.HitPosition.Y >= .52 && player.InventoryManager.ActiveHotbarSlot.Itemstack?.Collectible.Code.ToString() == "potterscraft:cutwire")
                action = WheelAction.Cut;
            if (sel.HitPosition.Y >= .52 && player.InventoryManager.ActiveHotbarSlot.Itemstack?.Collectible.Code.ToString() == Burnishing.Tool)
                action = WheelAction.Burnish;
            var error = wheel.Use(player.InventoryManager, action, WheelUser.From(player));
            if (action == WheelAction.Burnish && error != null && player is Vintagestory.API.Server.IServerPlayer potter)
                potter.SendIngameError("potterburnish", error);
            if (action is WheelAction.Stamp or WheelAction.Cut && error != null && player is Vintagestory.API.Server.IServerPlayer server)
                server.SendIngameError(action == WheelAction.Cut ? "potterwire" : "potterstamp", error);
            if (error == null && action == WheelAction.Kick)
                Play("block/woodcreak_1");
        }
        return true;
    }
}

/// <summary>Stores one shared workpiece per placed wheel, even when the potter leaves.</summary>
public partial class WheelEntity : BlockEntity
{
    public string Color = "";
    public int Height = 1, Rim = 3;
    internal ThrowStage Progress { get; private set; }
    internal bool Shaped => Progress == ThrowStage.Pulled;

    internal WheelAction ActionAt(Vec3d hit, bool sneak, bool sprint)
    {
        if (Color == "") return Bat && sneak ? WheelAction.Lift : WheelAction.Load;
        if (hit.Y < .52)
            return sneak ? (Shaped && Finish == FinishStage.Wet ? WheelAction.Dry : WheelAction.Lift) : WheelAction.Kick;
        if (Finish == FinishStage.Resting) return WheelAction.Turn;
        if (Inverted)
        {
            // Aim against the fixed selection box within two model units of center.
            double dx = hit.X - .5, dz = hit.Z - .5;
            return dx*dx + dz*dz <= 4.0/256 ? WheelAction.Hollow : WheelAction.Skim;
        }
        if (Progress < ThrowStage.Opened)
        {
            // Aim against the fixed block selection box, independent of client rotation.
            // A three-model-unit radius leaves some slack around the two-unit clay foot.
            double x = hit.X - .5, z = hit.Z - .5;
            return x*x + z*z <= 9.0/256 ? WheelAction.Open : WheelAction.Center;
        }
        if (sneak && sprint) return WheelAction.Compress;
        return sneak ? WheelAction.Narrow : sprint ? WheelAction.Widen : WheelAction.Raise;
    }
    long stop;
    WheelRenderer renderer;
    // Short profiles stay bowls even with a narrow rim. These names map to vanilla raw block codes.
    public string Form => Classify(Height, Rim);

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api is ICoreClientAPI client)
        {
            renderer = new WheelRenderer(client, this);
            client.Event.RegisterRenderer(renderer, EnumRenderStage.Opaque, "potterscraft");
        }
    }

    void Give(IPlayerInventoryManager inventory, ItemStack stack)
    {
        if (!inventory.TryGiveItemstack(stack))
            Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(.5, 1, .5));
    }

    // Both input paths use this server-side transaction. A null result means success.
    internal string Use(IPlayerInventoryManager inventory, WheelAction action, WheelUser actor = default)
    {
        if (!Ready) return "Finish assembling and balancing the wheel first.";
        var slot = inventory.ActiveHotbarSlot;
        var now = Api.World.ElapsedMilliseconds;
        string held = slot.Itemstack?.Collectible.Code.ToString();
        if (Color == "" && (action == WheelAction.Mount ||
            (action == WheelAction.Load && held is "potterscraft:bat" or "potterscraft:leatherware")))
            return Mount(slot);
        if (Color == "" && Bat && action == WheelAction.Lift && slot.Empty)
        {
            Bat = false;
            MarkDirty();
            Give(inventory, new ItemStack(Api.World.GetItem(new AssetLocation("potterscraft:bat"))));
            return null;
        }
        if (action == WheelAction.Burnish)
        {
            // Stop before polishing. Hollowing starts the final drying stage
            // or removes a remounted piece, closing the window either way.
            if (held != Burnishing.Tool) return "Hold clear quartz.";
            if (!Shaped || now < stop || !(Inverted || Finish == FinishStage.Resting && HoursLeft <= 0))
                return "Use clear quartz on stopped leather-hard ware before hollowing.";
            if (Burnished) return "Already burnished.";
            Passes++;
            MarkDirty();
            return null;
        }
        if (action == WheelAction.Cut)
        {
            // Only a bat supports wet clay. Once firm, use the same portable
            // profile as the rack without issuing a bat or any trimmings.
            if (held != "potterscraft:cutwire") return "Hold the cutting wire.";
            if (Bat) return "Lift the bat and use the wire at the rack.";
            if (!Shaped || Finish != FinishStage.Resting) return "Cut after drying, before turning the pot over.";
            if (HoursLeft > 0 || now < stop) return "Wait for leather-hard clay on a stopped wheel.";
            return Carry(inventory, "leatherware");
        }
        if (action == WheelAction.Stamp)
        {
            if (held != "potterscraft:stamp" || actor.Name == null) return "Hold a maker’s stamp.";
            if (!Inverted || now < stop) return "Turn leather-hard ware upside down and let the wheel stop.";
            if (Mark != "") return "This vessel already bears a mark.";
            Mark = Maker.Sign(actor.Name, actor.Moon, slot.Itemstack.Attributes.GetString(Maker.Pattern));
            MarkDirty();
            return Mark == "" ? "Cannot read the maker’s initials." : null;
        }
        if (action == WheelAction.Rib)
        {
            if (!Shaped || Finish != FinishStage.Wet || now >= stop || held != "potterscraft:rib")
                return "Use the wooden rib on a spinning wet vessel.";
            Smooth = true;
            MarkDirty();
            return null;
        }
        if (Remounted && action is WheelAction.Skim or WheelAction.Hollow)
            return Trim(inventory, action, now);
        if (action == WheelAction.Load)
        {
            if (Color != "") return "The wheel is occupied.";
            var stack = slot.Itemstack;
            if (stack?.Collectible.Code.ToString() is not ("game:clay-red" or "game:clay-fire" or "game:clay-blue") || stack.StackSize < 2) return "Hold at least two clay.";
            Color = stack.Collectible.Code.Path[5..];
            slot.TakeOut(2);
            slot.MarkDirty();
        }
        else if (Color == "") return "Load two clay first.";
        else if (!slot.Empty && !(Remounted && action == WheelAction.Kick && held == "potterscraft:looptool")) return "Select an empty hand.";
        else if (Bat && Shaped && action == WheelAction.Dry) return Carry(inventory, "loadedbat");
        else if (Finish != FinishStage.Wet && !(action == WheelAction.Lift && DryEnough))
            return FinishPiece(action, now, actor);
        else if (action == WheelAction.Dry && Shaped)
            return SetFinish(FinishStage.Resting, 4);
        else if (action == WheelAction.Lift)
        {
            ItemStack payout;
            if (Shaped)
            {
                if (!DryEnough) return "Start drying first.";
                var result = Api.World.GetBlock(new AssetLocation("game", $"{Form}-{Color}-raw"));
                if (result == null || result.Id == 0) return "Raw vessel unavailable.";
                payout = new ItemStack(result);
                Maker.Write(payout.Attributes, Mark);
                Burnishing.Write(payout.Attributes, Burnished);
                new VesselProfile(Height, Rim, Smooth).Write(payout.Attributes);
            }
            else payout = new ItemStack(Api.World.GetItem(new AssetLocation("game", "clay-" + Color)), 2);
            // Clear before delivery so another interaction cannot collect the same piece.
            ClearPiece();
            Give(inventory, payout);
        }
        else if (action == WheelAction.Kick)
        {
            stop = now + actor.SpinTime;
        }
        else if (now < stop)
        {
            // Preparation is reversible. Only the first wall pull commits the clay.
            if (Progress == ThrowStage.Lump)
            {
                if (action != WheelAction.Center) return "Center the clay first.";
                Progress = ThrowStage.Centered;
            }
            else if (Progress == ThrowStage.Centered)
            {
                if (action != WheelAction.Open) return "Open the center first.";
                Progress = ThrowStage.Opened;
            }
            else if (action == WheelAction.Raise)
            {
                Height = Math.Min(5, Height + 1);
                Progress = ThrowStage.Pulled;
            }
            else if (!Shaped) return "Pull the walls first.";
            else if (action == WheelAction.Compress) Height = Math.Max(1, Height - 1);
            else if (action == WheelAction.Narrow) Rim = Math.Max(1, Rim - 1);
            else if (action == WheelAction.Widen) Rim = Math.Min(6, Rim + 1);
            else return "Clay is already open.";
        }
        else return "Kick the wheel first.";
        MarkDirty();
        return null;
    }

    public override void GetBlockInfo(IPlayer player, System.Text.StringBuilder text)
    {
        if (!Ready)
        {
            text.AppendLine(Lang.Get("potterscraft:stage-" + Stage));
            return;
        }
        if (Bat) text.AppendLine(Shaped ? "Sneak low · Carry bat to rack" : "Bat fitted · Sneak when empty to remove");
        Maker.Describe(text, Mark);
        if (Remounted) text.AppendLine("Hold loop tool to trim");
        if (Smooth) text.AppendLine("Rib-smoothed");
        if (Burnished || Inverted || Finish == FinishStage.Resting && HoursLeft <= 0)
            text.AppendLine(Burnishing.Hint(Passes, Smooth));
        if (Color == "")
        {
            // Vintage Story appends blockdesc-wheel even when a prebuilt wheel is occupied.
            text.AppendLine(Lang.Get("potterscraft:load-wheel"));
            return;
        }
        if (!Bat || !Shaped) text.AppendLine(Finish == FinishStage.Wet ? Lang.Get("potterscraft:throw-" + (int)Progress) : FinishHint);
        if (!Shaped) return;
        string output = Lang.Get($"game:block-{Form}-{Color}-raw");
        text.AppendLine(Lang.Get("potterscraft:profile", output, Height, Rim));
    }

    public override void OnBlockBroken(IPlayer player = null)
    {
        if (Api.Side == EnumAppSide.Server)
            foreach (var part in RecoverParts())
                Api.World.SpawnItemEntity(part, Pos.ToVec3d().Add(.5,.5,.5));
        if (Api.Side == EnumAppSide.Server && Bat)
        {
            Bat = false;
            Api.World.SpawnItemEntity(new ItemStack(Api.World.GetItem(new AssetLocation("potterscraft:bat"))), Pos.ToVec3d().Add(.5,.5,.5));
        }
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
        Maker.Write(tree, Mark);
        tree.SetBool("bat", Bat);
        tree.SetBool("smooth", Smooth);
        tree.SetInt(Burnishing.ProgressKey, Passes);
        tree.SetBool("remounted", Remounted);
        tree.SetInt("finish", (int)Finish);
        tree.SetDouble("readyHour", readyHour);
        tree.SetInt("assembly", Stage);
        tree.SetString("clay", Color);
        tree.SetInt("height", Height);
        tree.SetInt("rim", Rim);
        tree.SetBool("shaped", Shaped);
        tree.SetInt("throwStage", (int)Progress);
        // Client clocks differ from the server's. Send a duration for animation only.
        // Reloading a save restores the clay but leaves the server's spin deadline unset.
        tree.SetInt("remaining", (int)Math.Clamp(stop - (Api?.World.ElapsedMilliseconds ?? 0), 0L, 15000L));
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor world)
    {
        base.FromTreeAttributes(tree, world);
        // Old saves have no assembly field. Their wheels were built in the grid.
        Stage = this is FrameEntity ? Math.Clamp(tree.GetInt("assembly"), 0, Complete) : Complete;
        Color = tree.GetString("clay", "");
        Height = tree.GetInt("height", 1);
        Rim = tree.GetInt("rim", 3);
        // Before 0.3 any shaped profile was collectible, including height-one bowls.
        int previous = tree.GetBool("shaped") ? (int)ThrowStage.Pulled : 0;
        Progress = Color == "" ? ThrowStage.Lump :
            (ThrowStage)Math.Clamp(tree.GetInt("throwStage", previous), 0, (int)ThrowStage.Pulled);
        // Pre-0.4 profiles remain workable until the potter starts drying.
        Finish = Shaped ? (FinishStage)Math.Clamp(tree.GetInt("finish"), 0, 4) : FinishStage.Wet;
        // Older wheels have no accessories and retain the original on-wheel route.
        Mark = Shaped ? tree.GetString(Maker.Key, "") : "";
        Bat = tree.GetBool("bat") && Finish == FinishStage.Wet;
        Smooth = tree.GetBool("smooth") && Shaped;
        Passes = Shaped ? Math.Clamp(tree.GetInt(Burnishing.ProgressKey), 0, Burnishing.Required(Smooth)) : 0;
        Remounted = tree.GetBool("remounted") && Inverted;
        readyHour = tree.GetDouble("readyHour");
        int remaining = tree.GetInt("remaining");
        if (Api is ICoreClientAPI) DisplayStop = Api.World.ElapsedMilliseconds + remaining;
        renderer?.Sync(remaining);
    }

    public override void OnBlockRemoved() { DisposePanel(); renderer?.Dispose(); base.OnBlockRemoved(); }
    public override void OnBlockUnloaded() { DisposePanel(); renderer?.Dispose(); base.OnBlockUnloaded(); }
}
