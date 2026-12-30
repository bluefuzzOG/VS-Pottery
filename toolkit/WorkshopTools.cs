using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.MathTools;

namespace PotteryToolkit;

public sealed class WorkshopTools : ModSystem
{
    static bool Local(ICoreClientAPI api) => api.IsSinglePlayer &&
        api.World.Player?.WorldData.CurrentGameMode == EnumGameMode.Creative;

    public override void StartClientSide(ICoreClientAPI api)
    {
        // One key moves the camera only. The player still performs each actual click.
        void Aim(string name, GlKeys key, double x, double y, double z)
        {
            var id = "pctool" + name;
            api.Input.RegisterHotKey(id, "Pottery aim " + name, key, HotkeyType.CharacterControls, true);
            api.Input.SetHotKeyHandler(id, _ =>
            {
                if (!Local(api)) return false;
                var p = api.World.Player;
                var pos = p.CurrentBlockSelection?.Position;
                if (pos == null || api.World.BlockAccessor.GetBlock(pos).Code.Domain != "potterscraft") return false;
                var e = p.Entity;
                var d = new Vec3d(pos.X+x,pos.Y+y,pos.Z+z).Sub(e.Pos.XYZ).Sub(e.LocalEyePos);
                if (d.Length() > 5) return false;
                // VS yaw zero faces south, pitch PI is horizontal.
                e.BodyYaw = e.Pos.Yaw = api.Input.MouseYaw = p.CameraYaw = (float)Math.Atan2(d.X,d.Z);
                e.Pos.Pitch = api.Input.MousePitch = p.CameraPitch =
                    (float)(Math.PI - Math.Atan2(d.Y, Math.Sqrt(d.X*d.X+d.Z*d.Z)));
                return true;
            });
        }
        Aim("low", GlKeys.K, .5,.1,.5);
        Aim("north", GlKeys.N, .5,.72,.15);
        Aim("east", GlKeys.E, .85,.72,.5);
        Aim("south", GlKeys.S, .5,.72,.85);
        Aim("center", GlKeys.C, .5,.72,.5);

        // Only sample the visible target and held stack during an explicit test session.
        long tick = 0;
        string previous = null;
        void Capture(float dt)
        {
            if (!Local(api)) return;
            var p = api.World.Player;
            var inv = p.InventoryManager;
            var stack = inv.ActiveHotbarSlot.Itemstack;
            var text = new StringBuilder($"Slot {inv.ActiveHotbarSlotNumber+1} {stack?.StackSize} {stack?.GetName() ?? "empty"}");
            var pos = p.CurrentBlockSelection?.Position;
            if (pos != null && api.World.BlockAccessor.GetBlockEntity(pos) is BlockEntity be &&
                be.Block?.Code.Domain == "potterscraft")
            {
                text.AppendLine(" | " + be.Block.Code.Path);
                be.GetBlockInfo(p, text);
            }
            var value = text.ToString().Trim();
            if (value == previous) return;
            var file = Path.Combine(api.GetOrCreateDataPath("PotteryToolkit"), "view.txt");
            try
            {
                File.WriteAllText(file + ".tmp", $"{DateTime.UtcNow:O} {value}");
                File.Move(file + ".tmp", file, true);
                previous = value;
            }
            catch (IOException) { /* Retry a busy report on the next tick. */ }
        }
        api.ChatCommands.Create("pcview").WithDescription("Toggle local Creative target report").HandleWith(_ =>
        {
            if (!Local(api)) return TextCommandResult.Error("Local Creative only");
            if (tick != 0)
            {
                api.Event.UnregisterGameTickListener(tick);
                tick = 0;
                return TextCommandResult.Success("Workshop view off");
            }
            previous = null;
            tick = api.Event.RegisterGameTickListener(Capture, 500);
            return TextCommandResult.Success("Workshop view on");
        });
        if (Environment.GetEnvironmentVariable("POTTERY_VIEW") == "1")
            tick = api.Event.RegisterGameTickListener(Capture, 500);
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        if (api.Server.IsDedicated) return;
        api.ChatCommands.Create("pcstock").WithDescription("Add one Creative workshop kit to empty slots")
            .RequiresPlayer().RequiresPrivilege(Privilege.controlserver)
            .WithArgs(api.ChatCommands.Parsers.WordRange("kit","wheel","kiln"))
            .HandleWith(args =>
            {
                var p = args.Caller.Player;
                if (p.WorldData.CurrentGameMode != EnumGameMode.Creative) return TextCommandResult.Error("Creative only");
                (string code,int count)[] kit = (string)args[0] == "wheel"
                    ? [("potterscraft:frame",1),("potterscraft:flywheel",1),("woodenaxle-ud",1),
                       ("fat",1),("potterscraft:wheelhead",1),("clay-blue",2)]
                    : [("potterscraft:kiln",1),("burnedbrick-fire",8),("clay-fire",1),("firewood",8),("torch-basic-lit-up",1)];
                // Validate every item and leave an empty hand before changing the hotbar.
                var bar = p.InventoryManager.GetOwnInventory("hotbar");
                var slots = Enumerable.Range(0,10).Select(i => bar[i]).Where(s => s.Empty).ToArray();
                if (slots.Length <= kit.Length) return TextCommandResult.Error($"Need {kit.Length+1} empty hotbar slots");
                var stacks = new List<ItemStack>();
                foreach (var (code,count) in kit)
                {
                    var id = new AssetLocation(code);
                    CollectibleObject obj = api.World.GetItem(id) ?? (CollectibleObject)api.World.GetBlock(id);
                    if (obj == null) return TextCommandResult.Error("Missing " + code);
                    stacks.Add(new ItemStack(obj,count));
                }
                for (int i=0;i<stacks.Count;i++) { slots[i].Itemstack = stacks[i]; slots[i].MarkDirty(); }
                return TextCommandResult.Success("Kit added to empty slots");
            });
    }
}
