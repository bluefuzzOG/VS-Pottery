using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace PotteryToolkit;

internal sealed partial class Checks(ICoreServerAPI api, IServerPlayer player)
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

    void Craft(ItemSlot[] grid, string expected, int count = 4)
    {
        // Match against the complete registry to catch competing recipes.
        var matches = api.World.GridRecipes.Where(r => r.Matches(player, api.World, grid, 3)).ToArray();
        Require(matches.Length == 1, $"Expected one recipe for {expected}, got {matches.Length}");
        var output = new DummySlot();
        matches[0].GenerateOutputStack(grid, output);
        Require(output.Itemstack?.Collectible.Code.ToString() == expected && output.StackSize == count,
            $"Expected {count} {expected}, got {output.Itemstack}");
        Require(matches[0].ConsumeInput(player, grid, 3), "Recipe refused input");
        Require(grid.Skip(1).All(s => s.Empty), "Ingredients left behind");
    }

    internal string Brush()
    {
        var grid = Grid();
        grid[0].Itemstack = Item("game:flaxfibers");
        grid[3].Itemstack = Item("game:flaxtwine");
        grid[6].Itemstack = Item("game:stick");
        Craft(grid, "potterscraft:glazebrush", 1);
        Require(grid[0].Empty, "Flax was not consumed");
        return "Flax fibers, twine and stick made one brush";
    }

    internal string Frame()
    {
        var grid = Grid();
        for (int i = 0; i < 9; i++)
            grid[i].Itemstack = Item(i switch { 3 or 5 => "game:stick", 4 => "game:firewood", _ => "game:plank-oak" });
        Craft(grid, "potterscraft:frame", 1);
        Require(grid[0].Empty, "Board left behind");
        return "Six boards, two sticks and firewood made one frame";
    }

    internal string KilnBase()
    {
        var grid = Grid();
        for (int i = 0; i < 6; i++)
            grid[i].Itemstack = Item(i == 1 ? "game:clay-fire" : "game:burnedbrick-fire");
        Craft(grid, "potterscraft:kiln", 1);
        Require(grid[0].Empty, "First brick not consumed");
        return "Five fireclay bricks and one fire clay consumed for one kiln base";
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

    internal string Preservation(string color)
    {
        string code = $"game:crock-{color}-fired";
        var block = (BlockCrock)BlockStack(code).Block;
        var storage = new DummyInventory(api, 2);
        // Both crocks share a simulated cool-storage factor. Only the food
        // inside these private stacks is backdated, never the world clock.
        storage.OnAcquireTransitionSpeed += (type, stack, rate) => rate * .5f;
        ItemSlot Sample(bool glazed)
        {
            var stack = BlockStack(code);
            block.SetContents("meatystew", stack, [Item("game:redmeat-cooked")], 1);
            if (glazed) stack.Attributes.SetString(Coat, color);
            stack.Attributes.SetBool("sealed", true);
            return new DummySlot(stack, storage);
        }
        float Age(ItemSlot slot)
        {
            block.UpdateAndGetTransitionStates(api.World, slot);
            var contents = block.GetContents(api.World, slot.Itemstack);
            var state = contents[0].Attributes.GetTreeAttribute("transitionstate");
            float before = ((FloatArrayAttribute)state["transitionedHours"]).value[0];
            state.SetDouble("lastUpdatedTotalHours", api.World.Calendar.TotalHours - 8);
            block.SetContents("meatystew", slot.Itemstack, contents, 1);
            block.UpdateAndGetTransitionStates(api.World, slot);
            var after = block.GetContents(api.World, slot.Itemstack)[0].Attributes.GetTreeAttribute("transitionstate");
            return ((FloatArrayAttribute)after["transitionedHours"]).value[0] - before;
        }
        var normal = Sample(false);
        var coated = Sample(true);
        float baseline = Age(normal), protectedAge = Age(coated);
        Require(baseline > 0 && Math.Abs(protectedAge / baseline - .9f) < .001f,
            $"Expected 90% of {baseline}, got {protectedAge}");
        coated.Itemstack = coated.Itemstack.Clone();
        coated.Itemstack.Attributes.RemoveAttribute("sealed");
        normal.Itemstack.Attributes.RemoveAttribute("sealed");
        Require(Math.Abs(Age(coated) - Age(normal)) < .001f, "Bonus remained after opening");
        coated.Itemstack.Attributes.SetBool("sealed", true);
        Require(Math.Abs(Age(coated) / baseline - .9f) < .001f, "Resealing compounded the bonus");
        return $"8 hours simulated, food aged {baseline:F3} vs {protectedAge:F3} hours, open and reseal passed";
    }

    internal string Capacity()
    {
        // Use disposable stacks of the same block so a leaked global limit fails.
        foreach (var (form, profile, litres) in new[] { ("jug", 5 | 2<<3, 3f), ("bowl", 2 | 6<<3, 1f) })
        {
            var vessel = BlockStack($"game:{form}-blue-fired");
            var control = vessel.Clone();
            vessel.Attributes.SetInt("potterscraftProfile", profile);
            var block = (BlockLiquidContainerBase)vessel.Block;
            var water = Item("game:waterportion", 1000);
            block.TryPutLiquid(vessel, water, litres);
            Require(!block.IsFull(vessel), form + " prematurely full");
            block.TryPutLiquid(vessel, water, 10);
            block.TryPutLiquid(control, water, 10);
            Require(block.IsFull(vessel) && block.GetCurrentLitres(vessel) == litres * 1.5f &&
                block.GetCurrentLitres(control) == litres, form + " litres " + block.GetCurrentLitres(vessel));
        }
        var source = new DummySlot { Itemstack = BlockStack("game:crock-red-fired") };
        var target = new DummySlot { Itemstack = BlockStack("game:crock-cream-fired") };
        target.Itemstack.Attributes.SetInt("potterscraftProfile", 5 | 6<<3);
        var crock = (BlockCrock)source.Itemstack.Block;
        crock.SetContents("meatystew", source.Itemstack, [Item("game:redmeat-cooked")], 7);
        Require(crock.ServeIntoStack(target, source, api.World) &&
            target.Itemstack.Attributes.GetDecimal("quantityServings") == 6 &&
            source.Itemstack.Attributes.GetDecimal("quantityServings") == 1, "Crock did not split 6 + 1");
        return "4.5 L jug, 1.5 L bowl, vanilla controls and six servings with one left";
    }

    internal string Serving()
    {
        var source = new DummySlot { Itemstack = BlockStack("game:crock-red-fired") };
        var target = new DummySlot { Itemstack = BlockStack("game:crock-cream-fired") };
        var block = (BlockCrock)source.Itemstack.Block;
        block.SetContents("meatystew", source.Itemstack, [Item("game:redmeat-cooked")], 1);
        source.Itemstack.Attributes.SetBool("sealed", true);
        foreach (var slot in new[] { source, target })
        {
            var color = slot.Itemstack.Collectible.Code.Path.Split('-')[1];
            slot.Itemstack.Attributes.SetString(Coat, color);
            slot.Itemstack.Attributes.SetString(Maker, "QA " + color);
        }
        Require(block.ServeIntoStack(target, source, api.World), "Serving rejected");
        foreach (var slot in new[] { source, target })
        {
            string color = slot == source ? "red" : "cream";
            var attrs = slot.Itemstack.Attributes;
            Require(attrs.GetString(Coat) == color && attrs.GetString(Maker) == "QA " + color &&
                !attrs.GetBool("sealed"), "Lost identity or copied seal on " + color);
        }
        return "Served last portion between two signed crocks, both retained their own finish and mark";
    }

    internal string Wire(bool polish = false, bool firstJug = false)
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
        if (firstJug)
        {
            // Advance only this private wheel. Carry the actual payout into the kiln.
            foreach (string step in new[] { "Advance", "Turn", "Kick", "Skim", "Hollow", "Advance", "Lift" })
                Act(step);
            var raw = slots.Output.Single(s => s.Collectible.Code.ToString() == "game:jug-blue-raw");
            Require(raw.Attributes.GetInt("potterscraftProfile") == (4 | 2 << 3), "Expected height 4, rim 2");
            return Fire("jug", raw);
        }
        var wire = slots.Hand.Itemstack = Item("potterscraft:cutwire");
        Act("Cut", false);
        var quartz = Item("game:clearquartz");
        if (polish)
        {
            slots.Hand.Itemstack = quartz;
            Act("Burnish", false);
        }
        // Move only the private wheel's drying deadline past the current hour.
        var data = new TreeAttribute();
        wheel.ToTreeAttributes(data);
        data.SetDouble("readyHour", 0);
        wheel.FromTreeAttributes(data, api.World);
        if (polish)
        {
            Act("Burnish");
            Act("Burnish");
            Require(slots.Hand.Itemstack == quartz, "Quartz consumed");
            slots.Hand.Itemstack = wire;
        }
        Act("Cut");
        Act("Cut", false);
        var pot = slots.Output.Single();
        Require(slots.Hand.Itemstack == wire && pot.Collectible.Code.Path == "leatherware" &&
            pot.Attributes.GetInt("height") == 4 && pot.Attributes.GetInt("rim") == 2, "Wire or profile changed");
        slots.Hand.Itemstack = pot;
        Act("Load");
        Require(slots.Hand.Empty, "Remount left a duplicate");
        if (polish)
        {
            slots.Hand.Itemstack = quartz;
            Act("Burnish");
            Act("Burnish", false);
            wheel.ToTreeAttributes(data);
            Require(data.GetInt("burnishPasses") == 3, "Lost passes after remount");
            return "Two passes before cutting, last pass on remount, no extra passes";
        }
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

    // Mirror the player format without loading another copy of the mod.
    static int Profile(string form, int i) => form switch
    {
        "jug" => (4+i%2) | (1+i/2)<<3,
        "bowl" => (1+i%2) | (4+i/2)<<3,
        "crock" => 3 | (3+i)<<3,
        _ => 0
    };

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
            input.Attributes.SetBool("potterscraftBurnished", true);
            input.Attributes.SetInt("potterscraftProfile", Profile(form, 0));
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
                result.Attributes.GetBool("potterscraftBurnished") &&
                result.Attributes.GetInt("potterscraftProfile") == Profile(form, 0) &&
                result.Attributes.GetString(Maker) == "☀ QA · " + finish && slots.Offhand.Itemstack == tool &&
                slots.Output.Count == 0, "Bad " + finish + " result");
        }
        return "Both tong types, three finishes, late transfer and marks";
    }

    internal string Fire(string batchKind, ItemStack firstJug = null)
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
        void Use(ItemStack item = null, bool reject = false, bool sneak = false)
        {
            slots.Hand.Itemstack = item;
            string error = (string)use.Invoke(chamber, [inventory, sneak]);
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
            var batch = new ItemStack[firstJug == null ? 4 : 1];
            for (int i = batch.Length - 1; i >= 0; i--)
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
        if (firstJug != null)
        {
            Use(firstJug);
            var porous = FireBatch().Single();
            Require(porous.Collectible.Code.ToString() == "potterscraft:bisque-jug-blue", "Wrong bisque");
            Use(porous);
            var jug = FireBatch().Single();
            Require(jug.Collectible.Code.ToString() == "game:jug-blue-fired" &&
                jug.Attributes.GetInt("potterscraftProfile") == (4 | 2 << 3), "Lost plain jug or profile");
            var container = (BlockLiquidContainerBase)jug.Block;
            container.TryPutLiquid(jug, Item("game:waterportion", 1000), 10);
            Require(container.IsFull(jug) && container.GetCurrentLitres(jug) == 3.75f, "Expected 3.75 L");
            return "Two blue clay, trimmed 4/2 jug, bisque, bare firing, 3.75 L water";
        }
        for (int i = 0; i < 4; i++)
        {
            string form = forms[i];
            bool tile = form == "tile";
            var raw = tile ? Item("potterscraft:testtile-green") : BlockStack($"game:{form}-blue-raw");
            if (!tile) raw.Attributes.SetString(Maker, "☀ QA · Sample " + i);
            if (!tile && i != 0) raw.Attributes.SetInt("potterscraftProfile", Profile(form, i));
            if (!tile && i % 2 == 1) raw.Attributes.SetBool("potterscraftBurnished", true);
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
            if (i == 0 || form == "tile") Use(dose, reject: true, sneak: true);
            bool brushed = form != "tile" && i == 2;
            if (brushed) slots.Offhand.Itemstack = Item("potterscraft:glazebrush");
            Use(dose, sneak: form != "tile" && (i == 1 || brushed && form == "jug"));
            if (brushed) Require(!slots.Offhand.Empty, "Brush consumed");
            slots.Offhand.Itemstack = null;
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
            int pattern = form == "tile" || i == 0 || i == 3 ? 0 : i == 1 ? 1 : form == "jug" ? 3 : 2;
            Require(fired[i].Attributes.GetInt("potterscraftPattern") == pattern &&
                (pattern == 0 || fired[i].Attributes.GetString("potterscraftBody") == "blue"), "Glaze pattern mismatch");
            CheckMark(fired[i], i);
            // Exercise vanilla serving on an actual unglazed kiln output.
            if (form == "bowl" && color == "bare")
            {
                var source = new DummySlot { Itemstack = BlockStack("game:crock-blue-fired") };
                var target = new DummySlot { Itemstack = fired[i] };
                var crock = (BlockCrock)source.Itemstack.Block;
                crock.SetContents("meatystew", source.Itemstack, [Item("game:redmeat-cooked")], 1);
                Require(crock.ServeIntoStack(target, source, api.World) &&
                    target.Itemstack.Attributes.GetDecimal("quantityServings") == 1,
                    "Bare fired bowl did not receive a serving");
            }
        }
        return "Two accelerated firings with reloads, three finishes and bare control, " +
            forms.Count(f => f != "tile") + " signatures retained";

        void CheckMark(ItemStack stack, int index)
        {
            string expected = forms[index] == "tile" ? "" : "☀ QA · Sample " + index;
            Require(stack.Attributes.GetString(Maker, "") == expected, "Unexpected signature on " + stack);
            Require(stack.Attributes.GetInt("potterscraftProfile") == (index == 0 ? 0 : Profile(forms[index], index)), "Profile mismatch");
            Require(stack.Attributes.GetBool("potterscraftBurnished") == (forms[index] != "tile" && index % 2 == 1),
                "Lost or transferred polish on " + stack);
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
