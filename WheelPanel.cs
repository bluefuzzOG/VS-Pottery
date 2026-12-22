using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace PottersCraft;

public partial class WheelEntity
{
    internal const int PanelPacket = 30100;
    WheelPanel panel;
    internal long DisplayStop { get; private set; }

    public override void OnReceivedServerPacket(int id, byte[] data)
    {
        if (id != PanelPacket) { base.OnReceivedServerPacket(id, data); return; }
        panel ??= new WheelPanel((ICoreClientAPI)Api, this);
        if (!panel.IsOpened()) panel.TryOpen();
    }

    public override void OnReceivedClientPacket(IPlayer player, int id, byte[] data)
    {
        if (id != PanelPacket) { base.OnReceivedClientPacket(player, id, data); return; }
        // A packet can arrive after a mode change, claim change or disconnect.
        // Never trust GUI visibility, the client's inventory or its spin timer.
        if (player is not IServerPlayer sender || data?.Length != 1) return;
        if (sender.WorldData.CurrentGameMode != EnumGameMode.Creative ||
            !sender.HasPrivilege(Privilege.controlserver) ||
            !Api.ModLoader.GetModSystem<WheelCommands>().Enabled(sender.PlayerUID) ||
            !WheelCommands.Nearby(sender, Pos) ||
            !Api.World.Claims.TryAccess(sender, Pos, EnumBlockAccessFlags.Use))
        {
            sender.SendIngameError("wheelaccess", "Wheel test access denied.");
            return;
        }
        var action = (WheelAction)data[0];
        if (!Enum.IsDefined(action)) return;
        var error = Use(sender.InventoryManager, action, WheelUser.From(sender));
        if (error != null) sender.SendIngameError("wheeltest", error);
    }

    void DisposePanel()
    {
        if (panel == null) return;
        panel.TryClose();
        panel.Dispose();
        panel = null;
    }
}

// A block-specific dialog keeps the selected wheel fixed when the cursor moves.
internal sealed class WheelPanel : GuiDialog
{
    readonly WheelEntity wheel;
    bool automatic;
    long nextKick, tick;
    string last;
    public override string ToggleKeyCombinationCode => null;

    public WheelPanel(ICoreClientAPI api, WheelEntity wheel) : base(api)
    {
        this.wheel = wheel;
        var background = ElementBounds.Fixed(0, 0, 348, 552);
        var bounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.LeftMiddle)
            .WithFixedOffset(24, 0);
        var gui = api.Gui.CreateCompo("potterscraft-test", bounds)
            .AddShadedDialogBG(background)
            .AddDialogTitleBar("Wheel test · Creative", () => TryClose())
            .BeginChildElements(background)
            .AddDynamicText("", CairoFont.WhiteSmallText(), ElementBounds.Fixed(15, 42, 320, 84), "status");
        (string label, WheelAction action)[] buttons = {
            ("Load clay", WheelAction.Load), ("Kick", WheelAction.Kick),
            ("Center", WheelAction.Center), ("Open", WheelAction.Open),
            ("Pull", WheelAction.Raise), ("Compress", WheelAction.Compress),
            ("Narrow", WheelAction.Narrow), ("Widen", WheelAction.Widen),
            ("Lift", WheelAction.Lift), ("Start drying", WheelAction.Dry),
            ("Turn over", WheelAction.Turn), ("Skim outside", WheelAction.Skim),
            ("Hollow foot", WheelAction.Hollow), ("Skip wait", WheelAction.Advance),
            ("Fit bat / pot", WheelAction.Mount), ("Smooth", WheelAction.Rib)
        };
        ElementBounds Cell(int i) => ElementBounds.Fixed(15 + i%2*162, 128 + i/2*46, 155, 38);
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            gui.AddSmallButton(button.label, () => Send(button.action), Cell(i));
        }
        gui.AddSmallButton("Auto spin", () => {
            automatic = !automatic;
            nextKick = 0;
            Refresh(0);
            return true;
        }, Cell(16));
        gui.AddSmallButton("Stamp", () => Send(WheelAction.Stamp), Cell(17));
        SingleComposer = gui.EndChildElements().Compose();
    }

    bool Send(WheelAction action)
    {
        if (action is WheelAction.Lift or WheelAction.Dry or WheelAction.Hollow) automatic = false;
        capi.Network.SendBlockEntityPacket(wheel.Pos, WheelEntity.PanelPacket, new byte[] { (byte)action });
        return true;
    }

    void Refresh(float dt)
    {
        var player = capi.World.Player;
        if (player.WorldData.CurrentGameMode != EnumGameMode.Creative ||
            !WheelCommands.Nearby(player, wheel.Pos) ||
            capi.World.BlockAccessor.GetBlockEntity(wheel.Pos) != wheel)
        {
            TryClose();
            return;
        }
        long now = capi.World.ElapsedMilliseconds;
        bool empty = wheel.Color == "";
        bool holding = !player.InventoryManager.ActiveHotbarSlot.Empty;
        // Repeat ordinary kicks only while this dialog is open. No permanent spin
        // state is stored on the server and the last kick coasts down normally.
        if (empty || holding || wheel.Finish is FinishStage.Resting or FinishStage.FinalDry) automatic = false;
        if (automatic && now >= nextKick)
        {
            nextKick = now + 8000;
            Send(WheelAction.Kick);
        }
        long seconds = Math.Max(0, wheel.DisplayStop - now + 999) / 1000;
        string state = empty ? "Empty · Hold two clay" : $"{wheel.Color} clay · {wheel.Progress}";
        string profile = empty ? "Select Load clay" : holding ? "Select an empty slot" :
            $"Height {wheel.Height}/5 · Rim {wheel.Rim}/6 · {(wheel.Shaped ? wheel.Form : "reclaim")}";
        if (wheel.Finish != FinishStage.Wet) state = wheel.FinishHint;
        if (wheel.Bat) state += wheel.Shaped ? " · Start drying to carry" : " · Bat fitted";
        if (wheel.Remounted) profile = "Hold loop tool and kick";
        if (wheel.Inverted && player.InventoryManager.ActiveHotbarSlot.Itemstack?.Collectible.Code.ToString() == "potterscraft:stamp")
            profile = wheel.Mark != "" ? "Signed · Switch back to trimming" :
                seconds > 0 ? "Wait for the wheel to stop" : "Press Stamp to sign the foot";
        if (wheel.Smooth) profile += " · Smooth";
        string status = $"{state}\n{profile}\nSpin {seconds}s · Auto {(automatic ? "on" : "off")}";
        if (last == status) return;
        SingleComposer.GetDynamicText("status").SetNewText(status);
        last = status;
    }

    public override void OnGuiOpened()
    {
        base.OnGuiOpened();
        tick = capi.Event.RegisterGameTickListener(Refresh, 200);
    }

    public override void OnGuiClosed()
    {
        automatic = false;
        capi.Event.UnregisterGameTickListener(tick);
        base.OnGuiClosed();
    }
}
