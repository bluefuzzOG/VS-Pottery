using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.MathTools;

namespace PottersCraft;

// Capture only the caller information needed for this action. Check the claim at execution time.
internal readonly record struct WheelCaller(string PlayerUID, EnumGameMode Mode,
    BlockSelection Selection, IPlayerInventoryManager Inventory, Predicate<BlockPos> CanUse);

public class WheelCommands : ModSystem
{
    // Intentionally transient and per player. No debug flag is written into the save.
    readonly HashSet<string> enabled = new();

    public override void StartServerSide(ICoreServerAPI api)
    {
        api.Event.PlayerDisconnect += player => enabled.Remove(player.PlayerUID);
        api.ChatCommands.Create("pottery")
            .WithDescription("Test the targeted pottery wheel in Creative mode")
            .RequiresPlayer().RequiresPrivilege(Privilege.controlserver)
            .WithArgs(api.ChatCommands.Parsers.WordRange("action",
                "on", "off", "kick", "center", "open", "raise", "compress", "narrow", "widen", "lift"))
            .HandleWith(args =>
            {
                var player = args.Caller.Player;
                var caller = new WheelCaller(player.PlayerUID, player.WorldData.CurrentGameMode,
                    player.CurrentBlockSelection, player.InventoryManager,
                    pos => api.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use));
                return Run(api, caller, (string)args[0]);
            });
    }

    internal TextCommandResult Run(ICoreServerAPI api, WheelCaller player, string name)
    {
        if (name == "off")
        {
            enabled.Remove(player.PlayerUID);
            return TextCommandResult.Success("Wheel testing off.");
        }
        if (player.Mode != EnumGameMode.Creative)
            return TextCommandResult.Error("Wheel testing requires Creative mode.");
        if (name == "on")
        {
            enabled.Add(player.PlayerUID);
            return TextCommandResult.Success("Wheel testing on. Load clay, then aim at the wheel with an empty hand.");
        }
        if (!enabled.Contains(player.PlayerUID))
            return TextCommandResult.Error("Use /pottery on first.");

        var pos = player.Selection?.Position;
        if (pos == null || api.World.BlockAccessor.GetBlockEntity(pos) is not WheelEntity wheel)
            return TextCommandResult.Error("Aim at the wheel frame.");
        if (!player.CanUse(pos))
            return TextCommandResult.Error("Wheel access denied.");
        var error = wheel.Use(player.Inventory, Enum.Parse<WheelAction>(name, true));
        if (error != null) return TextCommandResult.Error(error);
        return TextCommandResult.Success(wheel.Color == "" ? "Wheel cleared." :
            $"{name} · {wheel.Color} {(wheel.Shaped ? wheel.Form : wheel.Progress.ToString())} · height {wheel.Height}/5 · rim {wheel.Rim}/6");
    }
}
