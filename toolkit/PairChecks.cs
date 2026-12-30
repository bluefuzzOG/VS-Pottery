using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace PotteryToolkit;

internal sealed partial class Checks
{
    // Simulate the two possible server dispatch orders, never concurrent world access.
    // These actors start after authentication, class resolution and claims checks.
    sealed class Actor(bool potter)
    {
        internal readonly IPlayerInventoryManager Inventory = DispatchProxy.Create<IPlayerInventoryManager, TestInventory>();
        internal TestInventory Slots => (TestInventory)(object)Inventory;
        internal string Name => potter ? "Ada Clay" : "Ben Reed";
        internal string Mark => potter ? "☀ AC · Ada Clay" : "☾ BR · Ben Reed";
        internal int Duration => potter ? 15000 : 12000;
        internal object User(Type type) => Activator.CreateInstance(type, Name, potter, !potter);
    }

    BlockEntity Station(string code, string name)
    {
        var block = BlockStack("potterscraft:" + code).Block;
        var type = block.GetType().Assembly.GetType("PottersCraft." + name, true);
        var station = (BlockEntity)Activator.CreateInstance(type);
        station.Api = api;
        station.Pos = player.Entity.Pos.AsBlockPos.Copy();
        station.Behaviors = new();
        typeof(BlockEntity).GetProperty("Block").SetValue(station, block);
        return station;
    }

    static TreeAttribute Snapshot(BlockEntity station)
    {
        var data = new TreeAttribute();
        station.ToTreeAttributes(data);
        return data;
    }

    // Cross the binary serialization boundary and discard the original entity.
    // Only an explicitly accelerated timer changes, never the world calendar.
    BlockEntity Reload(BlockEntity station, string timer = null)
    {
        var data = Snapshot(station);
        if (timer != null)
        {
            Require(data.GetDouble(timer) > api.World.Calendar.TotalHours, "Missing active timer " + timer);
            data.SetDouble(timer, 0);
        }
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, System.Text.Encoding.UTF8, true)) data.ToBytes(writer);
        buffer.Position = 0;
        var saved = new TreeAttribute();
        using var reader = new BinaryReader(buffer);
        saved.FromBytes(reader);
        var restored = Station(station.Block.Code.Path, station.GetType().Name);
        restored.FromTreeAttributes(saved, api.World);
        return restored;
    }

    static void WheelStep(BlockEntity wheel, Actor who, string action, bool reject = false)
    {
        var use = wheel.GetType().GetMethod("Use", BindingFlags.NonPublic | BindingFlags.Instance);
        var args = use.GetParameters();
        var step = Enum.Parse(args[1].ParameterType, action);
        string error = (string)use.Invoke(wheel, [who.Inventory, step, who.User(args[2].ParameterType)]);
        Require((error != null) == reject, $"{who.Name} {action} {error ?? "unexpected success"}");
    }

    internal string SharedWheel(bool reverse)
    {
        Actor first = new(!reverse), second = new(reverse);
        var wheel = Station("wheel", "WheelEntity");
        void Act(Actor who, string action, bool reject = false) => WheelStep(wheel, who, action, reject);
        void Kick(Actor who)
        {
            Act(who, "Kick");
            var data = new TreeAttribute();
            wheel.ToTreeAttributes(data);
            // Allow for time spent serializing, well below the three-second class difference.
            Require(Math.Abs(data.GetInt("remaining") - who.Duration) < 500, "Wrong kick for " + who.Name);
        }

        first.Slots.Hand.Itemstack = Item("game:clay-blue", 2);
        var spare = second.Slots.Hand.Itemstack = Item("game:clay-red", 2);
        Act(first, "Load");
        Act(second, "Load", true);
        Require(first.Slots.Hand.Empty && second.Slots.Hand.Itemstack == spare && spare.StackSize == 2,
            "Contested load spent the wrong clay");
        second.Slots.Hand.Itemstack = null;
        Kick(first);
        Act(second, "Center");
        Act(first, "Open");
        Act(second, "Raise");
        Act(first, "Dry");
        Act(first, "Advance");
        Act(second, "Turn");
        var stamp1 = first.Slots.Hand.Itemstack = Item("potterscraft:stamp");
        var stamp2 = second.Slots.Hand.Itemstack = Item("potterscraft:stamp");
        Act(first, "Stamp");
        wheel = Reload(wheel);
        Act(second, "Stamp", true);
        Require(first.Slots.Hand.Itemstack == stamp1 && second.Slots.Hand.Itemstack == stamp2 &&
            stamp1.StackSize == 1 && stamp2.StackSize == 1, "Stamp consumed");
        first.Slots.Hand.Itemstack = second.Slots.Hand.Itemstack = null;
        Kick(second);
        Act(first, "Skim");
        Act(second, "Hollow");
        double ready = Snapshot(wheel).GetDouble("readyHour");
        wheel = Reload(wheel);
        Require(ready > api.World.Calendar.TotalHours && Snapshot(wheel).GetDouble("readyHour") == ready,
            "Final drying time changed across reload");
        Act(second, "Lift", true);
        Act(first, "Advance");
        Act(second, "Lift");
        wheel = Reload(wheel);
        Act(first, "Lift", true);
        var bowl = second.Slots.Output.Single();
        Require(first.Slots.Output.Count == 0 && bowl.StackSize == 1 &&
            bowl.Collectible.Code.ToString() == "game:bowl-blue-raw" &&
            bowl.Attributes.GetString(Maker) == first.Mark, "Wrong wheel payout or signer");
        return $"03/04/09 simulated · 15s and 12s kicks, one load, {first.Mark} retained by {second.Name}";
    }

    internal string SharedKiln(bool reverse)
    {
        Actor first = new(!reverse), second = new(reverse);
        var kiln = Station("kiln", "KilnEntity");
        var use = kiln.GetType().GetMethod("Use", BindingFlags.NonPublic | BindingFlags.Instance);
        void Act(Actor who, ItemStack item = null, bool reject = false)
        {
            who.Slots.Hand.Itemstack = item;
            string error = (string)use.Invoke(kiln, [who.Inventory, false]);
            Require((error != null) == reject, $"{who.Name} kiln {error ?? "unexpected success"}");
        }

        Act(first, Item("game:burnedbrick-fire", 4));
        Act(second, Item("game:burnedbrick-fire", 4));
        Act(first, Item("game:clay-fire"));
        string[] marks = [first.Mark, "", second.Mark];
        var batch = marks.Select(mark =>
        {
            var raw = BlockStack("game:bowl-blue-raw");
            if (mark != "") raw.Attributes.SetString(Maker, mark);
            return raw;
        }).ToArray();

        for (int pass = 0; pass < 2; pass++)
        {
            var loader = pass == 0 ? first : second;
            var collector = pass == 0 ? second : first;
            foreach (var piece in batch)
            {
                Act(loader, piece);
                Require(loader.Slots.Hand.Empty, "Loaded bowl remained in hand");
            }
            if (pass == 1)
            {
                var cream = Item("potterscraft:glaze-cream", 2);
                var brown = Item("potterscraft:glaze-brown", 2);
                Act(first, cream);
                Act(second, brown, true);
                Require(first.Slots.Hand.Itemstack == cream && cream.StackSize == 1 &&
                    second.Slots.Hand.Itemstack == brown && brown.StackSize == 2, "Wrong glaze cost");
            }
            for (int i = 0; i < 4; i++) Act(i % 2 == 0 ? first : second, Item("game:firewood"));
            Act(loader, BlockStack("game:torch-basic-lit-up"));
            Act(collector, reject: true);
            double deadline = Snapshot(kiln).GetDouble("finish");
            kiln = Reload(kiln);
            Require(Snapshot(kiln).GetDouble("finish") == deadline, "Firing deadline changed");
            Act(loader, reject: true);
            kiln = Reload(kiln, "finish");
            for (int i = 2; i >= 0; i--)
            {
                Act(collector);
                var output = batch[i] = collector.Slots.Output.Dequeue();
                kiln = Reload(kiln);
                string code = pass == 0 ? "potterscraft:bisque-bowl-blue" :
                    i == 2 ? "game:bowl-cream-fired" : "game:bowl-blue-fired";
                Require(output.StackSize == 1 && output.Collectible.Code.ToString() == code &&
                    output.Attributes.GetString(Maker, "") == marks[i], $"Wrong bowl or signature at {pass}/{i}");
            }
            Act(loader, reject: true);
            Require(loader.Slots.Output.Count + collector.Slots.Output.Count == 0, "Duplicate kiln payout");
        }
        return $"06/09/35 simulated · two firings, three identities, {first.Name} spent one dose, no extra payout";
    }
}
