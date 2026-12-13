using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace PottersCraft;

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
                "on", "off", "kick", "raise", "narrow", "widen", "lift"))
            .HandleWith(args => Run(api, args.Caller.Player, (string)args[0]));
    }

    TextCommandResult Run(ICoreServerAPI api, IPlayer player, string name)
    {
        if (name == "off")
        {
            enabled.Remove(player.PlayerUID);
            return TextCommandResult.Success("Wheel testing off.");
        }
        if (player.WorldData.CurrentGameMode != EnumGameMode.Creative)
            return TextCommandResult.Error("Wheel testing requires Creative mode.");
        if (name == "on")
        {
            enabled.Add(player.PlayerUID);
            return TextCommandResult.Success("Wheel testing on. Load clay, then aim at the wheel with an empty hand.");
        }
        if (!enabled.Contains(player.PlayerUID))
            return TextCommandResult.Error("Use /pottery on first.");

        var pos = player.CurrentBlockSelection?.Position;
        if (pos == null || api.World.BlockAccessor.GetBlockEntity(pos) is not WheelEntity wheel)
            return TextCommandResult.Error("Aim at the wheel frame.");
        if (!api.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use))
            return TextCommandResult.Error("Wheel access denied.");
        var error = wheel.Use(player, Enum.Parse<WheelAction>(name, true));
        if (error != null) return TextCommandResult.Error(error);
        return TextCommandResult.Success(wheel.Color == "" ? "Wheel cleared." :
            $"{name} · {wheel.Color} {wheel.Form} · height {wheel.Height}/5 · rim {wheel.Rim}/6");
    }
}
