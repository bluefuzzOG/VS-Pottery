using System.Diagnostics;
using System.Text.Json;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.Config;

namespace PotteryToolkit;

public sealed class Toolkit : ModSystem
{
    // Commands and tests only run on the integrated server. Ordinary launches
    // do nothing on join unless the launcher explicitly requests a smoke test.
    public override void StartServerSide(ICoreServerAPI api)
    {
        if (api.Server.IsDedicated) return;
        api.ChatCommands.Create("pctest")
            .WithDescription("Run Potter's Craft checks in local Creative")
            .RequiresPlayer().RequiresPrivilege(Privilege.controlserver)
            .WithArgs(api.ChatCommands.Parsers.WordRange("suite", "all", "recipes", "vessels", "tiles", "mixed", "raku", "wire", "food", "burnish", "firstjug", "pair", "stress"))
            .HandleWith(args => Run(api, (IServerPlayer)args.Caller.Player, (string)args[0]));

        if (Environment.GetEnvironmentVariable("POTTERY_TOOLKIT_ONCE") != "1") return;
        api.Event.PlayerNowPlaying += player =>
        {
            // The event stays subscribed across joins in the same world.
            if (!Allowed(player) || Environment.GetEnvironmentVariable("POTTERY_TOOLKIT_ONCE") != "1") return;
            Environment.SetEnvironmentVariable("POTTERY_TOOLKIT_ONCE", null);
            Run(api, player, "all");
        };
    }

    static bool Allowed(IServerPlayer player) =>
        player.WorldData.CurrentGameMode == EnumGameMode.Creative && player.HasPrivilege(Privilege.controlserver);

    record Result(string Check, bool Passed, string Detail, long Milliseconds);

    static TextCommandResult Run(ICoreServerAPI api, IServerPlayer player, string suite)
    {
        if (!Allowed(player)) return TextCommandResult.Error("Use a Creative test world with server control.");
        var started = DateTime.UtcNow;
        var results = new List<Result>();
        var tests = new Checks(api, player);

        // One bad asset should not hide failures in independent recipes.
        void Check(string group, string name, Func<string> action)
        {
            if (suite != "all" && suite != group) return;
            var timer = Stopwatch.StartNew();
            try { results.Add(new(name, true, action(), timer.ElapsedMilliseconds)); }
            catch (Exception e)
            {
                results.Add(new(name, false, e.GetBaseException().Message, timer.ElapsedMilliseconds));
                api.Logger.Error("[PotteryToolkit] " + name + " " + e);
            }
        }

        foreach (var color in Checks.Colors)
            Check("recipes", "glaze-" + color, () => tests.Glaze(color));
        Check("recipes", "wheel-frame", tests.Frame);
        Check("firstjug", "plain-jug", () => tests.Wire(firstJug: true));
        foreach (bool reverse in new[] { false, true })
        {
            string order = reverse ? "B-first" : "A-first";
            Check("pair", "sim-wheel-" + order, () => tests.SharedWheel(reverse));
            Check("pair", "sim-kiln-" + order, () => tests.SharedKiln(reverse));
            Check("pair", "sim-wire-" + order, () => tests.SharedWire(reverse));
            Check("pair", "sim-rack-" + order, () => tests.SharedRack(reverse));
            Check("pair", "sim-raku-" + order, () => tests.SharedRaku(reverse, false));
            Check("pair", "sim-late-" + order, () => tests.SharedRaku(reverse, true));
        }
        Check("stress", "sim-retries", tests.RetryStress);
        Check("recipes", "glaze-brush", tests.Brush);
        Check("recipes", "cut-tiles", tests.Cut);
        Check("recipes", "kiln-base", tests.KilnBase);
        foreach (var form in new[] { "bowl", "jug", "crock" })
            Check("vessels", form, () => tests.Fire(form));
        Check("tiles", "tile-firing", () => tests.Fire("tile"));
        Check("mixed", "mixed-firing", () => tests.Fire("mixed"));
        Check("wire", "bare-wheel", () => tests.Wire());
        Check("burnish", "burnish", () => tests.Wire(true));
        foreach (var color in Checks.Colors)
            Check("food", "preservation-" + color, () => tests.Preservation(color));
        Check("food", "capacity", tests.Capacity);
        Check("food", "serving", tests.Serving);
        Check("raku", "raku-stations", tests.RakuRecipes);
        foreach (var form in new[] { "bowl", "jug", "crock" })
            Check("raku", "raku-" + form, () => tests.Raku(form));

        int failed = results.Count(r => !r.Passed);
        string summary = $"[PotteryToolkit] {suite} · {results.Count - failed}/{results.Count} passed";
        try
        {
            var folder = api.GetOrCreateDataPath("PotteryToolkit");
            var path = Path.Combine(folder, $"{started:yyyyMMdd-HHmmss-fffffff}-{suite}.json");
            var report = new {
                startedUtc = started, suite, game = GameVersion.ShortGameVersion,
                mod = api.ModLoader.GetMod("potterscraft").Info.Version,
                toolkit = api.ModLoader.GetMod("potterytoolkit").Info.Version,
                accelerated = true, failed, results
            };
            File.WriteAllText(path, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            api.Logger.Notification(summary + " · " + path);
        }
        catch (Exception e)
        {
            api.Logger.Error(summary + " · report error " + e);
            return TextCommandResult.Error(summary + " · report could not be saved");
        }
        return failed == 0 && results.Count > 0 ? TextCommandResult.Success(summary) :
            TextCommandResult.Error(summary + " · see PotteryToolkit report");
    }
}
