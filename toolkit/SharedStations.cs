using System.Reflection;
using Vintagestory.API.Common;

namespace PotteryToolkit;

internal sealed partial class Checks
{
    static ItemStack Take(Actor actor, string code)
    {
        Require(actor.Slots.Output.TryDequeue(out var stack) && stack.StackSize == 1 &&
            stack.Collectible.Code.ToString() == code, $"{actor.Name} expected one {code}, received {stack}");
        return stack;
    }

    static void NoExtras(params Actor[] actors)
    {
        foreach (var actor in actors)
            Require(actor.Slots.Output.Count == 0, actor.Name + " received an extra item");
    }

    static void Shelf(BlockEntity rack, int index, Actor actor, bool reject = false, bool advance = false)
    {
        var use = rack.GetType().GetMethod("Use", BindingFlags.NonPublic | BindingFlags.Instance);
        string error = (string)use.Invoke(rack, [index, actor.Inventory, advance]);
        Require((error != null) == reject, $"{actor.Name} shelf {index} {error ?? "unexpected success"}");
    }

    BlockEntity ThrowJug(Actor actor, bool bat)
    {
        var wheel = Station("wheel", "WheelEntity");
        if (bat)
        {
            actor.Slots.Hand.Itemstack = Item("potterscraft:bat");
            WheelStep(wheel, actor, "Mount");
            Require(actor.Slots.Hand.Empty, "Bat remained in hand");
        }
        actor.Slots.Hand.Itemstack = Item("game:clay-blue", 2);
        foreach (string action in new[] { "Load", "Kick", "Center", "Open", "Raise", "Raise", "Raise", "Narrow", "Dry" })
            WheelStep(wheel, actor, action);
        Require(actor.Slots.Hand.Empty, "Clay remained in hand");
        return wheel;
    }

    internal string SharedWire(bool reverse)
    {
        Actor a = new(!reverse), b = new(reverse);
        var wheel = Reload(ThrowJug(b, false));
        var wireA = a.Slots.Hand.Itemstack = Item("potterscraft:cutwire");
        var wireB = b.Slots.Hand.Itemstack = Item("potterscraft:cutwire");
        WheelStep(wheel, a, "Cut", true);
        NoExtras(a, b);
        wheel = Reload(wheel, "readyHour");
        WheelStep(wheel, a, "Cut");
        WheelStep(wheel, b, "Cut", true);
        wheel = Reload(wheel);
        WheelStep(wheel, a, "Cut", true);
        var pot = Take(a, "potterscraft:leatherware");
        Require(a.Slots.Hand.Itemstack == wireA && b.Slots.Hand.Itemstack == wireB &&
            wireA.StackSize == 1 && wireB.StackSize == 1, "Lost cutting wire");
        NoExtras(a, b);
        b.Slots.Hand.Itemstack = pot;
        WheelStep(wheel, b, "Load");
        wheel = Reload(wheel);
        var data = Snapshot(wheel);
        Require(b.Slots.Hand.Empty && data.GetBool("remounted") && data.GetString("clay") == "blue" &&
            data.GetInt("height") == 4 && data.GetInt("rim") == 2, "Lost remounted profile");
        return "28 simulated · wet cut rejected, two wires retained, one jug remounted without bat or scraps";
    }

    internal string SharedRack(bool reverse)
    {
        Actor a = new(!reverse), b = new(reverse);
        int shelf = reverse ? 1 : 0, other = 1 - shelf;
        var rack = Station("rack", "RackEntity");
        var wheel = ThrowJug(a, true);
        a.Slots.Hand.Itemstack = Take(a, "potterscraft:loadedbat");
        Shelf(rack, shelf, a);
        // A distinct signed control stays on the other shelf throughout the handoff.
        var control = b.Slots.Hand.Itemstack = Item("potterscraft:trimmedware");
        control.Attributes.SetString("kind", "trimmedware");
        control.Attributes.SetString("color", "red");
        control.Attributes.SetInt("height", 2);
        control.Attributes.SetInt("rim", 4);
        control.Attributes.SetString(Maker, b.Mark);
        Shelf(rack, other, b);
        Require(a.Slots.Hand.Empty && b.Slots.Hand.Empty, "Rack did not consume inputs");
        double Due(int i) => Snapshot(rack).GetTreeAttribute("shelf" + i).GetDouble("deadline");
        double lower = Due(0), upper = Due(1);
        rack = Reload(rack);
        Require(lower == Due(0) && upper == Due(1) && Due(other) > Due(shelf), "Shelf deadlines changed");
        var wireB = b.Slots.Hand.Itemstack = Item("potterscraft:cutwire");
        Shelf(rack, shelf, b, reject: true);
        Shelf(rack, shelf, a, advance: true);
        var quartz = a.Slots.Hand.Itemstack = Item("game:clearquartz");
        Shelf(rack, shelf, a);
        Require(a.Slots.Hand.Itemstack == quartz, "Quartz consumed");
        var wireA = a.Slots.Hand.Itemstack = Item("potterscraft:cutwire");
        rack = Reload(rack);
        Shelf(rack, shelf, b);
        Shelf(rack, shelf, a, reject: true);
        Take(b, "potterscraft:bat");
        Require(a.Slots.Hand.Itemstack == wireA && b.Slots.Hand.Itemstack == wireB, "Rack consumed wire");
        rack = Reload(rack);
        a.Slots.Hand.Itemstack = b.Slots.Hand.Itemstack = null;
        Shelf(rack, shelf, a);
        Shelf(rack, shelf, b, reject: true);
        var leather = b.Slots.Hand.Itemstack = Take(a, "potterscraft:leatherware");
        Require(leather.Attributes.GetInt("burnishPasses") == 1, "Lost shelf polish");
        WheelStep(wheel, b, "Load");
        Require(b.Slots.Hand.Empty, "Duplicate remount");
        wheel = Reload(wheel);
        a.Slots.Hand.Itemstack = quartz;
        WheelStep(wheel, a, "Burnish");
        WheelStep(wheel, a, "Burnish");
        WheelStep(wheel, a, "Burnish", true);
        a.Slots.Hand.Itemstack = Item("potterscraft:stamp");
        WheelStep(wheel, a, "Stamp");
        wheel = Reload(wheel);
        var loop = b.Slots.Hand.Itemstack = Item("potterscraft:looptool");
        foreach (var step in new[] { "Kick", "Skim", "Hollow" }) WheelStep(wheel, b, step);
        WheelStep(wheel, b, "Hollow", true);
        Require(b.Slots.Hand.Itemstack == loop, "Loop tool consumed");
        a.Slots.Hand.Itemstack = Take(b, "potterscraft:trimmedware");
        Take(b, "potterscraft:scraps-blue");
        NoExtras(a, b);
        Shelf(rack, shelf, a);
        rack = Reload(rack);
        Require(Due(other) == (other == 0 ? lower : upper), "Other shelf timer changed");
        b.Slots.Hand.Itemstack = null;
        foreach (int i in new[] { shelf, other })
        {
            Shelf(rack, i, b, advance: true);
            Shelf(rack, i, a);
            rack = Reload(rack);
            Shelf(rack, i, b, reject: true);
        }
        var jug = Take(a, "game:jug-blue-raw");
        var bowl = Take(a, "game:bowl-red-raw");
        Require(jug.Attributes.GetString(Maker) == a.Mark && jug.Attributes.GetBool("potterscraftBurnished") &&
            jug.Attributes.GetInt("potterscraftProfile") == (4 | 2 << 3) &&
            bowl.Attributes.GetString(Maker) == b.Mark && !bowl.Attributes.GetBool("potterscraftBurnished") &&
            bowl.Attributes.GetInt("potterscraftProfile") == (2 | 4 << 3), "Shelf metadata crossed or lost");
        NoExtras(a, b);
        return "05/09/10/31 simulated · isolated shelves, one bat, one scrap, polished jug and plain bowl";
    }

    internal string SharedRaku(bool reverse, bool late)
    {
        Actor a = new(!reverse), b = new(reverse);
        var kiln = Station("rakukiln", "RakuStation");
        var chamber = Station("rakuchamber", "RakuStation");
        var use = kiln.GetType().GetMethod("Use", BindingFlags.NonPublic | BindingFlags.Instance);
        void Act(BlockEntity station, Actor actor, bool reject = false)
        {
            string error = (string)use.Invoke(station, [actor.Inventory]);
            Require((error != null) == reject, $"{actor.Name} {station.Block.Code} {error ?? "unexpected success"}");
        }
        void Supply(BlockEntity target, Actor actor, ItemStack stack)
        {
            actor.Slots.Hand.Itemstack = stack;
            Act(target, actor);
            Require(actor.Slots.Hand.Empty, "Raku input remained in hand");
        }
        var wood = a.Slots.Offhand.Itemstack = Item("game:tongs");
        var metal = b.Slots.Offhand.Itemstack = Item("game:tongsmetal-standard-copper");
        Supply(kiln, a, Item("game:burnedbrick-fire", 4));
        var jug = Item("potterscraft:bisque-jug-blue");
        jug.Attributes.SetString(Maker, b.Mark);
        jug.Attributes.SetInt("potterscraftProfile", Profile("jug", 0));
        Supply(kiln, b, jug);
        Supply(kiln, a, Item("potterscraft:glaze-cream"));
        Supply(kiln, b, Item("game:firewood"));
        Supply(kiln, a, Item("game:firewood"));
        b.Slots.Hand.Itemstack = BlockStack("game:torch-basic-lit-up");
        Act(kiln, b);
        b.Slots.Hand.Itemstack = null;
        Supply(chamber, a, Item("game:drygrass"));
        Supply(chamber, b, Item("game:metalbit-copper"));
        kiln = Reload(kiln);
        Act(kiln, b, true);
        kiln = Reload(kiln, "deadline");
        Act(kiln, a);
        Act(kiln, b, true);
        kiln = Reload(kiln);
        Act(kiln, b, true);
        var hot = a.Slots.Hand.Itemstack;
        Require(hot?.Collectible.Code.Path == "rakuhot-jug" && hot.StackSize == 1 &&
            b.Slots.Hand.Empty && hot.Attributes.GetDouble("rakuUntil") > api.World.Calendar.TotalHours,
            "Expected one hot jug and a fresh transfer window");
        // Move, never clone, the live hot stack. Expire only its transfer window.
        a.Slots.Hand.Itemstack = null;
        if (late) hot.Attributes.SetDouble("rakuUntil", 0);
        chamber = Reload(chamber);
        Supply(chamber, b, hot);
        chamber = Reload(chamber);
        Act(chamber, a);
        chamber = Reload(chamber);
        Act(chamber, b, true);
        chamber = Reload(chamber, "deadline");
        Act(chamber, b);
        Act(chamber, a, true);
        chamber = Reload(chamber);
        Act(chamber, a, true);
        string color = late ? "smoke" : "copper";
        var result = Take(b, "potterscraft:raku-jug-" + color);
        Require(result.Attributes.GetString(Maker) == b.Mark &&
            result.Attributes.GetInt("potterscraftProfile") == Profile("jug", 0) &&
            a.Slots.Offhand.Itemstack == wood && b.Slots.Offhand.Itemstack == metal &&
            a.Slots.Hand.Empty && b.Slots.Hand.Empty, "Raku trade lost metadata or tools");
        NoExtras(a, b);
        return $"25–27 simulated · one hot transfer, one signed {color} jug, both tongs retained";
    }

    internal string RetryStress()
    {
        // Fixed seed makes failures reproducible. Calls remain serialized on the game thread.
        const int seed = 600, rounds = 64;
        var rng = new Random(seed);
        Actor a = new(true), b = new(false);
        var rack = Station("rack", "RackEntity");
        for (int round = 1; round <= rounds; round++)
        {
            int index = rng.Next(2);
            Actor owner = rng.Next(2) == 0 ? a : b;
            Actor winner = rng.Next(2) == 0 ? a : b;
            try
            {
                var pot = owner.Slots.Hand.Itemstack = Item("potterscraft:trimmedware");
                pot.Attributes.SetString("kind", "trimmedware");
                pot.Attributes.SetString("color", "blue");
                pot.Attributes.SetInt("height", 4);
                pot.Attributes.SetInt("rim", 2);
                pot.Attributes.SetString(Maker, owner.Mark);
                Shelf(rack, index, owner);
                Require(owner.Slots.Hand.Empty, "Input duplicated");
                if (rng.Next(2) == 0) rack = Reload(rack);
                Shelf(rack, index, winner, reject: true);
                Shelf(rack, index, owner, advance: true);
                Shelf(rack, index, winner);
                int reloadAt = rng.Next(4);
                for (int retry = 0; retry < 4; retry++)
                {
                    if (retry == reloadAt) rack = Reload(rack);
                    Shelf(rack, index, rng.Next(2) == 0 ? a : b, reject: true);
                }
                var raw = Take(winner, "game:jug-blue-raw");
                Require(raw.Attributes.GetString(Maker) == owner.Mark && a.Slots.Hand.Empty && b.Slots.Hand.Empty,
                    "Wrong owner or extra item in hand");
                NoExtras(a, b);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Seed {seed}, round {round}, shelf {index}: {ex.GetBaseException().Message}");
            }
        }
        return $"Seed {seed} · {rounds} jugs, {4 * rounds} rejected repeat pickups, one payout per jug";
    }
}
