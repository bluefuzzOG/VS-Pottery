using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace PottersCraft;

// Wire values are shared by clients and servers. Only fixed half-steps are accepted.
internal enum Control { Show, Hide, North, East, South, West, Up, Down, Wheel, Upper, Lower, Kiln }

[ProtoContract]
internal class WorkshopMessage
{
    [ProtoMember(1)] public Control Action;
    [ProtoMember(2)] public int X;
    [ProtoMember(3)] public int Y;
    [ProtoMember(4)] public int Z;
    [ProtoMember(5)] public int Dimension;
}

public partial class WheelCommands
{
    const string Channel = "potterscraft-workshop";
    readonly HashSet<string> admins = new();
    IServerNetworkChannel channel;
    WorkshopPanel workshop;

    void Disable(string uid)
    {
        admins.Remove(uid);
        enabled.Remove(uid);
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        var client = api.Network.RegisterChannel(Channel).RegisterMessageType<WorkshopMessage>();
        client.SetMessageHandler<WorkshopMessage>(message =>
        {
            if (message.Action == Control.Hide) workshop?.TryClose();
            if (message.Action != Control.Show) return;
            workshop ??= new WorkshopPanel(api, client);
            if (!workshop.IsOpened()) workshop.TryOpen();
        });
    }

    void StartAdmin(ICoreServerAPI api)
    {
        channel = api.Network.RegisterChannel(Channel).RegisterMessageType<WorkshopMessage>();
        channel.SetMessageHandler<WorkshopMessage>((player, message) =>
        {
            if (!admins.Contains(player.PlayerUID) || !player.HasPrivilege(Privilege.controlserver) ||
                player.WorldData.CurrentGameMode != EnumGameMode.Creative)
            {
                Disable(player.PlayerUID);
                channel.SendPacket(new WorkshopMessage { Action = Control.Hide }, player);
                return;
            }
            var error = Execute(api, player, message);
            if (error != null) player.SendIngameError("workshop", error);
        });
    }

    internal static Vec3d Step(Control action) => action switch
    {
        Control.North => new(0, 0, -.5), Control.South => new(0, 0, .5),
        Control.East => new(.5, 0, 0), Control.West => new(-.5, 0, 0),
        Control.Up => new(0, .5, 0), Control.Down => new(0, -.5, 0),
        _ => null
    };

    static string Execute(ICoreServerAPI api, IServerPlayer player, WorkshopMessage message)
    {
        var entity = player.Entity;
        var blocks = api.World.BlockAccessor;
        if (Step(message.Action) is Vec3d delta)
        {
            if (!player.HasPrivilege(Privilege.tp) || entity.MountedOn != null || entity.Pos.Dimension != 0)
                return "Steps require teleport permission and an unmounted player in the main world.";
            // Ignore packet coordinates for movement. Always start from the server's position.
            var target = entity.Pos.XYZ.Add(delta);
            if (target.Y < 0 || target.Y + entity.CollisionBox.Y2 >= blocks.MapSizeY ||
                new CollisionTester().IsColliding(blocks, entity.CollisionBox, target, false))
                return "Step blocked.";
            entity.TeleportToDouble(target.X, target.Y, target.Z);
            return null;
        }

        var pos = new BlockPos(message.X, message.Y, message.Z, message.Dimension);
        // A station can be replaced or claimed while the inspector is open.
        if (!Nearby(player, pos) || !api.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use))
            return "Station out of reach or access denied.";
        var station = blocks.GetBlockEntity(pos);
        if (message.Action == Control.Wheel && station is WheelEntity { Ready: true })
        {
            api.Network.SendBlockEntityPacket(player, pos, WheelEntity.PanelPacket, Array.Empty<byte>());
            return null;
        }
        if (message.Action == Control.Kiln && station is KilnEntity kiln)
            return kiln.Use(player.InventoryManager, player.Entity.Controls.Sneak);
        if (message.Action is Control.Upper or Control.Lower && station is RackEntity rack)
            return rack.Use(message.Action == Control.Upper ? 1 : 0, player.InventoryManager, false);
        return "Select a matching station or finish building the wheel.";
    }

    public override void Dispose()
    {
        workshop?.TryClose();
        workshop?.Dispose();
        base.Dispose();
    }
}

internal sealed class WorkshopPanel : GuiDialog
{
    readonly IClientNetworkChannel network;
    BlockEntity station;
    double aimHeight;
    long timer;
    (float yaw, float pitch)? aim;
    string last;
    public override string ToggleKeyCombinationCode => null;

    public WorkshopPanel(ICoreClientAPI api, IClientNetworkChannel network) : base(api)
    {
        this.network = network;
        var bg = ElementBounds.Fixed(0, 0, 354, 618);
        var bounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.RightMiddle)
            .WithFixedOffset(-24, 0);
        var gui = api.Gui.CreateCompo("potterscraft-workshop", bounds)
            .AddShadedDialogBG(bg)
            .AddDialogTitleBar("Workshop admin · Creative", () => TryClose())
            .BeginChildElements(bg)
            .AddDynamicText("", CairoFont.WhiteSmallText(), ElementBounds.Fixed(14, 40, 328, 140), "info");
        int n = 0;
        void Button(string label, Action action)
        {
            gui.AddSmallButton(label, () => { action(); return true; },
                ElementBounds.Fixed(14 + n%2 * 166, 180 + n/2 * 43, 159, 36));
            n++;
        }
        Button("Nearest", () => Select(false));
        Button("Next station", () => Select(true));
        Button("Aim upper", () => aimHeight = .76);
        Button("Aim lower", () => aimHeight = .27);
        Button("Wheel panel", () => Send(Control.Wheel));
        Button("Use kiln", () => Send(Control.Kiln));
        Button("Use upper", () => Send(Control.Upper));
        Button("Use lower", () => Send(Control.Lower));
        Button("Slot −", () => Slot(-1));
        Button("Slot +", () => Slot(1));
        foreach (var direction in new[] { Control.North, Control.South, Control.West, Control.East, Control.Up, Control.Down })
            Button(direction + " 0.5", () => Send(direction));
        Button("Look left 15°", () => Look(15, 0));
        Button("Look right 15°", () => Look(-15, 0));
        Button("Look up 5°", () => Look(0, -5));
        Button("Look down 5°", () => Look(0, 5));
        SingleComposer = gui.EndChildElements().Compose();
    }

    void Look(int turn, int tilt)
    {
        // Manual rotation releases the station so the next refresh cannot undo it.
        station = null;
        var player = capi.World.Player;
        ApplyAim(player.CameraYaw + turn * MathF.PI / 180, Math.Clamp(player.CameraPitch + tilt * MathF.PI / 180,
            MathF.PI / 2 + .01f, 1.5f * MathF.PI - .01f));
    }

    void ApplyAim(float yaw, float pitch)
    {
        aim = (yaw, pitch);
        var player = capi.World.Player;
        var entity = player.Entity;
        entity.BodyYaw = entity.Pos.Yaw = capi.Input.MouseYaw = player.CameraYaw = yaw;
        entity.Pos.Pitch = capi.Input.MousePitch = player.CameraPitch = pitch;
    }

    void Slot(int delta)
    {
        var inv = capi.World.Player.InventoryManager;
        inv.ActiveHotbarSlotNumber = (inv.ActiveHotbarSlotNumber + delta + 10) % 10;
        inv.BroadcastHotbarSlot();
    }

    void Select(bool cycle)
    {
        var player = capi.World.Player;
        var center = player.Entity.Pos.AsBlockPos;
        var stations = new List<BlockEntity>();
        // Scan only on request. Coordinate order keeps cycling stable after a step.
        for (int x = -5; x <= 5; x++)
        for (int y = -5; y <= 5; y++)
        for (int z = -5; z <= 5; z++)
        {
            var pos = center.AddCopy(x, y, z);
            if (!WheelCommands.Nearby(player, pos)) continue;
            var be = capi.World.BlockAccessor.GetBlockEntity(pos);
            if (be is WheelEntity or KilnEntity or RackEntity) stations.Add(be);
            if (be is Vintagestory.GameContent.BlockEntityGroundStorage pots &&
                pots.Inventory.Any(slot => FootDialog.IsVessel(slot.Itemstack))) stations.Add(be);
        }
        station = stations.Count == 0 ? null : cycle ? stations[(stations.IndexOf(station) + 1) % stations.Count] :
            stations.MinBy(be => player.Entity.Pos.XYZ.SquareDistanceTo(be.Pos.X + .5, be.Pos.Y + .5, be.Pos.Z + .5));
        aimHeight = station is WheelEntity ? .69 :
            station is Vintagestory.GameContent.BlockEntityGroundStorage ? .1 : .5;
        Refresh(0);
    }

    void Send(Control action)
    {
        var pos = station?.Pos;
        if (pos == null && WheelCommands.Step(action) == null) return;
        network.SendPacket(new WorkshopMessage { Action = action, X = pos?.X ?? 0, Y = pos?.Y ?? 0,
            Z = pos?.Z ?? 0, Dimension = pos?.dimension ?? 0 });
    }

    // Vintage Story looks south at yaw zero and level at pitch PI. Positive pitch looks down.
    internal static (float yaw, float pitch) Angles(Vec3d offset) =>
        ((float)Math.Atan2(offset.X, offset.Z),
         (float)(Math.PI - Math.Atan2(offset.Y, Math.Sqrt(offset.X * offset.X + offset.Z * offset.Z))));

    void Refresh(float dt)
    {
        var player = capi.World.Player;
        if (player.WorldData.CurrentGameMode != EnumGameMode.Creative) { TryClose(); return; }
        var entity = player.Entity;
        var inv = player.InventoryManager;
        var held = inv.ActiveHotbarSlot.Itemstack;
        var text = new System.Text.StringBuilder();
        text.AppendLine($"Slot {inv.ActiveHotbarSlotNumber + 1} · {held?.GetName() ?? "Empty"}");
        if (station != null && (!WheelCommands.Nearby(player, station.Pos) ||
            capi.World.BlockAccessor.GetBlockEntity(station.Pos) != station)) station = null;
        if (station == null) text.Append("No target · Move and select Nearest");
        else
        {
            var pos = station.Pos;
            var offset = new Vec3d(pos.X + .5, pos.Y + aimHeight, pos.Z + .5).Sub(entity.Pos.XYZ);
            text.AppendLine($"{station.Block.GetPlacedBlockName(capi.World, pos)} · {offset.Length():0.0} m");
            var (yaw, pitch) = Angles(offset.Sub(entity.LocalEyePos));
            ApplyAim(yaw, pitch);
            station.GetBlockInfo(player, text);
        }
        var info = text.ToString();
        if (last != info) SingleComposer.GetDynamicText("info").SetNewText(info);
        last = info;
    }

    public override void OnGuiOpened()
    {
        base.OnGuiOpened();
        aim = null;
        Select(false);
        timer = capi.Event.RegisterGameTickListener(Refresh, 100);
    }

    public override void OnGuiClosed()
    {
        capi.Event.UnregisterGameTickListener(timer);
        station = null;
        base.OnGuiClosed();
        // Cursor recapture can reset pitch. Restore once, then leave mouse input alone.
        if (aim is not { } final || capi.World?.Player?.Entity is not { } entity) return;
        var session = timer;
        capi.Event.RegisterCallback(_ =>
        {
            if (timer == session && !IsOpened() && capi.World?.Player?.Entity == entity &&
                capi.World.Player.WorldData.CurrentGameMode == EnumGameMode.Creative)
                ApplyAim(final.yaw, final.pitch);
        }, 150);
    }
}
