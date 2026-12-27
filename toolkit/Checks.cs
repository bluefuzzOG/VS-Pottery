using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace PotteryToolkit;

internal sealed class Checks(ICoreServerAPI api, IServerPlayer player)
{
    internal static readonly string[] Colors = ["cream", "red", "brown"];
    const string Maker = "potterscraftMaker", Coat = "potterscraftGlaze";

    ItemStack Item(string code, int count = 1) =>
        new(api.World.GetItem(new AssetLocation(code)) ?? throw new Exception("Missing item " + code), count);

    ItemStack BlockStack(string code) =>
        new(api.World.GetBlock(new AssetLocation(code)) ?? throw new Exception("Missing block " + code));

    static void Require(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    static ItemSlot[] Grid() => Enumerable.Range(0, 9).Select(_ => (ItemSlot)new DummySlot()).ToArray();

    void Craft(ItemSlot[] grid, string expected)
    {
        // Match against the complete registry to catch competing recipes.
        var matches = api.World.GridRecipes.Where(r => r.Matches(player, api.World, grid, 3)).ToArray();
        Require(matches.Length == 1, $"Expected one recipe for {expected}, got {matches.Length}");
        var output = new DummySlot();
        matches[0].GenerateOutputStack(grid, output);
        Require(output.Itemstack?.Collectible.Code.ToString() == expected && output.StackSize == 4,
            $"Expected four {expected}, got {output.Itemstack}");
        Require(matches[0].ConsumeInput(player, grid, 3), "Recipe refused input");
        Require(grid.Skip(1).All(s => s.Empty), "Ingredients left behind");
    }

    internal string Glaze(string color)
    {
        var grid = Grid();
        var bucket = grid[0].Itemstack = BlockStack("game:woodbucket");
        var liquid = (BlockLiquidContainerBase)bucket.Block;
        grid[1].Itemstack = Item("game:powder-flint");
        grid[2].Itemstack = Item("game:powder-borax");
        grid[3].Itemstack = Item("game:clay-fire");
        for (int j = 0; j < Array.IndexOf(Colors, color); j++)
            grid[4+j].Itemstack = Item("game:powder-iron-oxide");
        Require(!api.World.GridRecipes.Any(r => r.Output?.Code?.Domain == "potterscraft" &&
            r.Matches(player, api.World, grid, 3)), "Empty bucket accepted");
        liquid.TryPutLiquid(bucket, Item("game:waterportion", 1000), 2);
        Require(liquid.GetCurrentLitres(bucket) == 2, "Bucket setup failed");
        Craft(grid, "potterscraft:glaze-" + color);
        Require(grid[0].Itemstack?.Block == liquid && liquid.GetCurrentLitres(grid[0].Itemstack) == 1,
            "Expected bucket with one litre remaining");
        return "Empty bucket rejected, four doses, one litre consumed";
    }

    internal string Cut()
    {
        var grid = Grid();
        grid[0].Itemstack = Item("game:knife-generic-flint");
        grid[3].Itemstack = Item("game:clay-fire");
        Craft(grid, "potterscraft:testtile-green");
        Require(!grid[0].Empty, "Fresh knife consumed");
        return "Flint knife retained, four raw tiles";
    }

    internal string Wire()
    {
        var inventory = DispatchProxy.Create<IPlayerInventoryManager,TestInventory>();
        var slots = (TestInventory)(object)inventory;
        var block = BlockStack("potterscraft:wheel").Block;
        var type = block.GetType().Assembly.GetType("PottersCraft.WheelEntity", true);
        var wheel = (BlockEntity)Activator.CreateInstance(type);
        wheel.Api = api;
        wheel.Pos = player.Entity.Pos.AsBlockPos.Copy();
        wheel.Behaviors = new();
        typeof(BlockEntity).GetProperty("Block").SetValue(wheel, block);
        var use = type.GetMethod("Use", BindingFlags.NonPublic | BindingFlags.Instance);
        var parameters = use.GetParameters();
        void Act(string name, bool ok = true)
        {
            var action = Enum.Parse(parameters[1].ParameterType, name);
            string reason = (string)use.Invoke(wheel, [inventory, action, null]);
            Require((reason == null) == ok, reason ?? "Unexpected " + name);
        }
        slots.Hand.Itemstack = Item("game:clay-blue", 2);
        foreach (string action in new[] { "Load", "Kick", "Center", "Open", "Raise", "Raise", "Raise", "Narrow", "Dry" })
            Act(action);
        var wire = slots.Hand.Itemstack = Item("potterscraft:cutwire");
        Act("Cut", false);
        // Move only the private wheel's drying deadline past the current hour.
        var data = new TreeAttribute();
        wheel.ToTreeAttributes(data);
        data.SetDouble("readyHour", 0);
        wheel.FromTreeAttributes(data, api.World);
        Act("Cut");
        Act("Cut", false);
        var pot = slots.Output.Single();
        Require(slots.Hand.Itemstack == wire && pot.Collectible.Code.Path == "leatherware" &&
            pot.Attributes.GetInt("height") == 4 && pot.Attributes.GetInt("rim") == 2, "Wire or profile changed");
        slots.Hand.Itemstack = pot;
        Act("Load");
        Require(slots.Hand.Empty, "Remount left a duplicate");
        return "Wet cut refused, one jug preserved, wire retained, remount accepted";
    }

    internal string RakuRecipes()
    {
        foreach (var (name, pattern) in new[] { ("kiln", "B_BBCB"), ("chamber", "BCBB_BBBB") })
        {
            var grid = Grid();
            for (int i = 0; i < pattern.Length; i++)
                if (pattern[i] != '_') grid[i].Itemstack = Item(pattern[i] == 'B' ? "game:burnedbrick-fire" : "game:clay-fire");
            var recipe = api.World.GridRecipes.Single(r => r.Matches(player, api.World, grid, 3));
            var result = new DummySlot();
            recipe.GenerateOutputStack(grid, result);
            Require(result.Itemstack?.Block?.Code.ToString() == "potterscraft:raku" + name && result.StackSize == 1 &&
                recipe.ConsumeInput(player, grid, 3) && grid.All(s => s.Empty), "Bad station recipe " + name);
        }
        return "Both station recipes matched and consumed exact inputs";
    }

    internal string Raku(string form)
    {
        var inventory = DispatchProxy.Create<IPlayerInventoryManager,TestInventory>();
        var slots = (TestInventory)(object)inventory;
        var type = BlockStack("potterscraft:rakukiln").Block.GetType().Assembly.GetType("PottersCraft.RakuStation", true);
        var use = type.GetMethod("Use", BindingFlags.NonPublic | BindingFlags.Instance);
        BlockEntity Make(string station)
        {
            var entity = (BlockEntity)Activator.CreateInstance(type);
            entity.Api = api;
            entity.Pos = player.Entity.Pos.AsBlockPos.Copy();
            entity.Behaviors = new();
            typeof(BlockEntity).GetProperty("Block").SetValue(entity, BlockStack("potterscraft:raku" + station).Block);
            return entity;
        }
        void Apply(BlockEntity station, ItemStack held = null, bool reject = false)
        {
            slots.Hand.Itemstack = held;
            string error = (string)use.Invoke(station, [inventory]);
            Require((error != null) == reject, error ?? "Expected rejection");
        }
        // Advance a private snapshot only. Never change the world's calendar.
        void Complete(BlockEntity station)
        {
            var data = new TreeAttribute();
            station.ToTreeAttributes(data);
            Require(data.GetDouble("deadline") > api.World.Calendar.TotalHours, "No active timer");
            data.SetDouble("deadline", 0);
            station.FromTreeAttributes(data, api.World);
        }
        var kiln = Make("kiln");
        var chamber = Make("chamber");
        Apply(kiln, Item("game:burnedbrick-fire", 4));
        foreach (var finish in new[] { "crackle", "smoke", "copper", "late" })
        {
            var input = Item($"potterscraft:bisque-{form}-blue");
            input.Attributes.SetString(Maker, "☀ QA · " + finish);
            Apply(kiln, input);
            if (finish != "smoke") Apply(kiln, Item("potterscraft:glaze-cream"));
            Apply(kiln, Item("game:firewood"));
            Apply(kiln, Item("game:firewood"));
            Apply(kiln, BlockStack("game:torch-basic-lit-up"));
            Apply(chamber, Item("game:drygrass"));
            if (finish == "copper") Apply(chamber, Item("game:metalbit-copper"));
            Complete(kiln);
            slots.Offhand.Itemstack = null;
            Apply(kiln, reject:true);
            var tool = slots.Offhand.Itemstack = Item(finish == "copper" ? "game:tongsmetal-standard-copper" : "game:tongs");
            Apply(kiln);
            var hot = slots.Hand.Itemstack.Clone();
            Require(hot.Collectible.Code.Path == "rakuhot-" + form, "Wrong hot item");
            if (finish == "late") hot.Attributes.SetDouble("rakuUntil", 0);
            Apply(chamber, hot);
            Apply(chamber);
            Apply(chamber, reject:true);
            Complete(chamber);
            Apply(chamber);
            var result = slots.Output.Dequeue();
            var expected = finish == "late" ? "smoke" : finish;
            Require(result.Collectible.Code.Path == $"raku-{form}-{expected}" &&
                result.Attributes.GetString(Maker) == "☀ QA · " + finish && slots.Offhand.Itemstack == tool &&
                slots.Output.Count == 0, "Bad " + finish + " result");
        }
        return "Both tong types, three finishes, late transfer and marks";
    }

    internal string Fire(string batchKind)
    {
        // Place the unsigned tile between signed vessels to expose shifts in
        // either the glaze or signature arrays after serialization.
        string[] forms = batchKind == "mixed" ? ["bowl", "tile", "jug", "crock"] :
            Enumerable.Repeat(batchKind, 4).ToArray();
        var inventory = DispatchProxy.Create<IPlayerInventoryManager,TestInventory>();
        var slots = (TestInventory)(object)inventory;
        // Resolve the installed assembly. A project reference here could load
        // a second copy of the mod or test a different build from the player.
        var kiln = BlockStack("potterscraft:kiln").Block;
        var type = kiln.GetType().Assembly.GetType("PottersCraft.KilnEntity", true);
        var use = type.GetMethod("Use", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new MissingMethodException(type.FullName, "Use");
        BlockEntity Make()
        {
            var entity = (BlockEntity)Activator.CreateInstance(type);
            entity.Api = api;
            entity.Pos = player.Entity.Pos.AsBlockPos.Copy();
            entity.Behaviors = new();
            typeof(BlockEntity).GetProperty("Block").SetValue(entity, kiln);
            return entity;
        }

        var chamber = Make();
        void Use(ItemStack item = null, bool reject = false)
        {
            slots.Hand.Itemstack = item;
            string error = (string)use.Invoke(chamber, [inventory]);
            Require((error != null) == reject, error ?? "Unexpectedly accepted " + item);
        }

        ItemStack[] FireBatch()
        {
            for (int i = 0; i < 4; i++) Use(Item("game:firewood"));
            Use(BlockStack("game:torch-basic-lit-up"));
            Use(reject: true);
            // Change only this unplaced entity's serialized deadline. No world
            // clock, placed block, or player inventory is used for kiln IO.
            var tree = new TreeAttribute();
            chamber.ToTreeAttributes(tree);
            tree.SetDouble("finish", Math.Max(0, api.World.Calendar.TotalHours - 1));
            chamber = Make();
            chamber.FromTreeAttributes(tree, api.World);
            var batch = new ItemStack[4];
            for (int i = 3; i >= 0; i--)
            {
                Use();
                batch[i] = slots.Output.Dequeue();
            }
            Require(slots.Output.Count == 0, "Duplicate payout");
            return batch;
        }

        Use(Item("game:burnedbrick-fire", 4));
        Use(Item("game:burnedbrick-fire", 4));
        Use(Item("game:clay-fire"));
        for (int i = 0; i < 4; i++)
        {
            string form = forms[i];
            bool tile = form == "tile";
            var raw = tile ? Item("potterscraft:testtile-green") : BlockStack($"game:{form}-blue-raw");
            if (!tile) raw.Attributes.SetString(Maker, "☀ QA · Sample " + i);
            Use(raw);
            if (batchKind == "mixed" && i == 0) RejectStage(Item("potterscraft:testtile-bisque"));
        }
        var bisque = FireBatch();
        for (int i = 0; i < 4; i++)
        {
            string form = forms[i];
            string expected = form == "tile" ? "potterscraft:testtile-bisque" : $"potterscraft:bisque-{form}-blue";
            Require(bisque[i].Collectible.Code.ToString() == expected, "Bad bisque " + bisque[i]);
            CheckMark(bisque[i], i);
            Use(bisque[i]);
            if (batchKind == "mixed" && i == 1) RejectStage(BlockStack("game:jug-blue-raw"));
            if (i == 3) continue;
            var dose = Item("potterscraft:glaze-" + Colors[i], 4);
            Use(dose);
            Require(slots.Hand.StackSize == 3, "Wrong glaze cost");
            Use(dose, reject: true);
            Require(slots.Hand.StackSize == 3, "Duplicate dose spent");
        }
        var fired = FireBatch();
        for (int i = 0; i < 4; i++)
        {
            string color = i == 3 ? "bare" : Colors[i];
            string form = forms[i];
            string expected = form == "tile" ? "potterscraft:testtile-" + color :
                $"game:{form}-{(i == 3 ? "blue" : color)}-fired";
            Require(fired[i].Collectible.Code.ToString() == expected &&
                fired[i].Attributes.GetString(Coat, "bare") == color, $"Expected {expected}, got {fired[i]}");
            CheckMark(fired[i], i);
        }
        return "Two accelerated firings with reloads, three finishes and bare control, " +
            forms.Count(f => f != "tile") + " signatures retained";

        void CheckMark(ItemStack stack, int index)
        {
            string expected = forms[index] == "tile" ? "" : "☀ QA · Sample " + index;
            Require(stack.Attributes.GetString(Maker, "") == expected, "Unexpected signature on " + stack);
        }

        void RejectStage(ItemStack wrong)
        {
            Use(wrong, reject: true);
            Require(slots.Hand.Itemstack == wrong && slots.Hand.StackSize == 1, "Wrong-stage input consumed");
        }
    }
}

// DispatchProxy needs a public, non-sealed base. Unexpected inventory access
// fails immediately instead of forwarding to the real player.
public class TestInventory : DispatchProxy
{
    internal readonly DummySlot Hand = new();
    internal readonly DummySlot Offhand = new();
    internal readonly Queue<ItemStack> Output = new();
    protected override object Invoke(MethodInfo method, object[] args)
    {
        if (method.Name == "get_ActiveHotbarSlot") return Hand;
        if (method.Name == "get_OffhandHotbarSlot") return Offhand;
        if (method.Name != "TryGiveItemstack") throw new NotSupportedException(method.Name);
        Output.Enqueue((ItemStack)args[0]);
        return true;
    }
}
