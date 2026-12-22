using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.MathTools;

namespace PottersCraft;

// Capture only the caller information needed for this action. Check the claim at execution time.
internal readonly record struct WheelCaller(string PlayerUID, EnumGameMode Mode,
    BlockSelection Selection, IPlayerInventoryManager Inventory, Predicate<BlockPos> CanUse, WheelUser Actor = default);

public partial class WheelCommands : ModSystem
{
    // Intentionally transient and per player. No debug flag is written into the save.
    readonly HashSet<string> enabled = new();
    // Panel interaction stays local even if the player changes dimensions.
    internal static bool Nearby(IPlayer player, BlockPos pos) =>
        player.Entity.Pos.Dimension == pos.dimension &&
        player.Entity.Pos.XYZ.SquareDistanceTo(pos.X + .5, pos.Y + .5, pos.Z + .5) <= 25;

    internal bool Enabled(string uid) => enabled.Contains(uid);

    public override void StartServerSide(ICoreServerAPI api)
    {
        StartAdmin(api);
        api.Event.PlayerDisconnect += player => Disable(player.PlayerUID);
        api.ChatCommands.Create("pottery")
            .WithDescription("Open the Creative workshop with /pottery admin or test a targeted wheel")
            .RequiresPlayer().RequiresPrivilege(Privilege.controlserver)
            .WithArgs(api.ChatCommands.Parsers.WordRange("action",
                "on", "off", "admin", "display", "panel", "kick", "center", "open", "raise", "compress", "narrow", "widen", "lift", "dry", "turn", "skim", "hollow", "advance"))
            .HandleWith(args =>
            {
                var player = (IServerPlayer)args.Caller.Player;
                var caller = new WheelCaller(player.PlayerUID, player.WorldData.CurrentGameMode,
                    player.CurrentBlockSelection, player.InventoryManager,
                    pos => Nearby(player, pos) && api.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use), WheelUser.From(player));
                string action = (string)args[0];
                if (action == "display") return GroundPots.Display(api, player);
                if (action == "admin" && caller.Mode == EnumGameMode.Creative)
                {
                    enabled.Add(player.PlayerUID);
                    admins.Add(player.PlayerUID);
                    channel.SendPacket(new WorkshopMessage { Action = Control.Show }, player);
                    return TextCommandResult.Success("Workshop controls enabled. Use /pottery off to disable.");
                }
                if (action == "off") channel.SendPacket(new WorkshopMessage { Action = Control.Hide }, player);
                return Run(api, caller, action, pos =>
                    api.Network.SendBlockEntityPacket(player, pos, WheelEntity.PanelPacket, Array.Empty<byte>()));
            });
    }

    internal TextCommandResult Run(ICoreServerAPI api, WheelCaller player, string name, Action<BlockPos> open = null)
    {
        if (name == "off")
        {
            Disable(player.PlayerUID);
            return TextCommandResult.Success("Wheel testing off.");
        }
        if (player.Mode != EnumGameMode.Creative)
            return TextCommandResult.Error("Wheel testing requires Creative mode.");
        if (name == "on")
        {
            enabled.Add(player.PlayerUID);
            return TextCommandResult.Success("Wheel testing on. Load clay, then aim at the wheel with an empty hand.");
        }
        if (name != "panel" && !Enabled(player.PlayerUID))
            return TextCommandResult.Error("Use /pottery on first.");

        var pos = player.Selection?.Position;
        if (pos == null || api.World.BlockAccessor.GetBlockEntity(pos) is not WheelEntity wheel)
            return TextCommandResult.Error("Aim at the wheel frame.");
        if (!player.CanUse(pos))
            return TextCommandResult.Error("Wheel access denied.");
        if (name == "panel")
        {
            if (!wheel.Ready) return TextCommandResult.Error("Finish assembling and balancing the wheel first.");
            enabled.Add(player.PlayerUID);
            open(pos.Copy());
            return TextCommandResult.Success("Wheel testing on. Use /pottery off to disable commands.");
        }
        var error = wheel.Use(player.Inventory, Enum.Parse<WheelAction>(name, true), player.Actor);
        if (error != null) return TextCommandResult.Error(error);
        return TextCommandResult.Success(wheel.Color == "" ? "Wheel cleared." :
            $"{name} · {wheel.Color} {(wheel.Finish != FinishStage.Wet ? wheel.Finish.ToString() : wheel.Shaped ? wheel.Form : wheel.Progress.ToString())} · height {wheel.Height}/5 · rim {wheel.Rim}/6");
    }
}
