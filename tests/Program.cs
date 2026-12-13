using System.Reflection;
using PottersCraft;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.MathTools;

// Keep real wheel, item stacks and slot behavior. Supply only the engine services
// needed to run a server action without launching the graphical client.
long now = 100;
bool access = true;
var wheel = new WheelEntity { Pos = new BlockPos(0) };
var selection = new BlockSelection { Position = wheel.Pos };
var slot = new DummySlot();
var output = new List<ItemStack>();
var inventory = Stub.Make<IPlayerInventoryManager>((name, args) => name switch
{
    "get_ActiveHotbarSlot" => slot,
    "TryGiveItemstack" => Receive((ItemStack)args[0]),
    _ => throw new Exception(name)
});
bool Receive(ItemStack stack) { output.Add(stack); return true; }
var player = new WheelCaller("tester", EnumGameMode.Creative, selection, inventory, _ => access);
var blocks = Stub.Make<IBlockAccessor>((name, _) => name switch
{
    "GetBlockEntity" => wheel,
    "MarkBlockEntityDirty" => null,
    _ => throw new Exception(name)
});
var world = Stub.Make<IServerWorldAccessor>((name, args) => name switch
{
    "get_ElapsedMilliseconds" => now,
    "get_BlockAccessor" => blocks,
    "GetBlock" => new Block { Code = (AssetLocation)args[0], BlockId = 1 },
    "GetItem" => new Item { Code = (AssetLocation)args[0], ItemId = 2 },
    _ => throw new Exception(name)
});
var api = Stub.Make<ICoreServerAPI>((name, _) => name switch
{
    "get_World" => world,
    "get_Side" => EnumAppSide.Server,
    _ => throw new Exception(name)
});
wheel.Api = api;
var commands = new WheelCommands();
void Check(string command, string expected)
{
    var result = commands.Run(api, player, command);
    if (!result.StatusMessage.Contains(expected)) throw new Exception($"{command}: {result.StatusMessage}");
    Console.WriteLine($"{command}: {result.StatusMessage}");
}
Check("kick", "on first");
Check("on", "testing on");
var original = player;
player = original with { PlayerUID = "other" };
Check("kick", "on first");
player = original with { Mode = EnumGameMode.Survival };
Check("kick", "Creative mode");
player = original with { Selection = null };
Check("kick", "Aim at");
player = original;
void Load(string color)
{
    slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation("game", "clay-" + color)), 2);
    if (wheel.Use(inventory, WheelAction.Load) != null || !slot.Empty || wheel.Color != color)
        throw new Exception("Clay loading failed");
}
Load("blue");
slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation("game", "clay-blue")), 1);
Check("lift", "empty hand");
slot.Itemstack = null;
access = false;
Check("lift", "denied");
access = true;
Check("raise", "Kick the wheel");
Check("kick", "bowl");
Check("raise", "bowl");
Check("raise", "crock");
Check("raise", "height 4");
Check("narrow", "jug");
Check("widen", "crock");
Check("narrow", "jug");
now += 12000;
Check("raise", "Kick the wheel");
Check("lift", "cleared");
Check("lift", "Load two");
if (output.Single().Collectible.Code.Path != "jug-blue-raw") throw new Exception("Wrong jug");
Load("red");
Check("lift", "cleared");
if (output[1].Collectible.Code.Path != "clay-red" || output[1].StackSize != 2) throw new Exception("Bad refund");
foreach (var color in new[] { "blue", "red", "fire" })
foreach (var form in new[] { "bowl", "crock", "jug" })
{
    Load(color);
    Check("kick", "height 1");
    Check("raise", "bowl");
    if (form != "bowl") Check("raise", "crock");
    if (form == "jug")
    {
        Check("raise", "height 4");
        Check("narrow", "jug");
    }
    int before = output.Count;
    Check("lift", "cleared");
    if (output.Count != before + 1 || output[^1].StackSize != 1 ||
        output[^1].Collectible.Code.ToString() != $"game:{form}-{color}-raw")
        throw new Exception($"Wrong output for {color} {form}");
}
Check("off", "testing off");
Check("kick", "on first");
Console.WriteLine("Wheel checks passed for all nine clay and vessel combinations.");

public class Stub : DispatchProxy
{
    System.Func<string, object[], object> handler;
    public static T Make<T>(System.Func<string, object[], object> handler) where T : class
    {
        var proxy = Create<T, Stub>();
        ((Stub)(object)proxy).handler = handler;
        return proxy;
    }
    protected override object Invoke(MethodInfo method, object[] args) => handler(method.Name, args);
}
