using Vintagestory.API.Datastructures;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.GameContent;
using PottersCraft;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.MathTools;

// Keep real wheel, item stacks and slot behavior. Supply only the engine services
// needed to run a server action without launching the graphical client.
long now = 100;
double hours = 100;
var calendar = Stub.Make<IGameCalendar>((name, _) => name == "get_TotalHours" ? hours : throw new Exception(name));
bool access = true;
var wheel = new WheelEntity { Pos = new BlockPos(0) };
var selection = new BlockSelection { Position = wheel.Pos };
var slot = new DummySlot();
var offhand = new DummySlot();
var output = new List<ItemStack>();
var drops = new List<ItemStack>();
object Drop(ItemStack stack) { drops.Add(stack); return null; }
var inventory = Stub.Make<IPlayerInventoryManager>((name, args) => name switch
{
    "get_ActiveHotbarSlot" => slot,
    "get_OffhandHotbarSlot" => offhand,
    "TryGiveItemstack" => Receive((ItemStack)args[0]),
    _ => throw new Exception(name)
});
bool Receive(ItemStack stack) { output.Add(stack); return true; }
var player = new WheelCaller("tester", EnumGameMode.Creative, selection, inventory, _ => access);
var blocks = Stub.Make<IBlockAccessor>((name, _) => name switch
{
    "GetBlockEntity" => wheel,
    "MarkBlockEntityDirty" or "MarkBlockDirty" => null,
    _ => throw new Exception(name)
});
var world = Stub.Make<IServerWorldAccessor>((name, args) => name switch
{
    "get_Side" => EnumAppSide.Server,
    "get_ElapsedMilliseconds" => now,
    "get_Calendar" => calendar,
    "get_BlockAccessor" => blocks,
    "SpawnItemEntity" => Drop((ItemStack)args[0]),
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
Check("panel", "Creative mode");
player = original with { Selection = null };
Check("kick", "Aim at");
Check("panel", "Aim at");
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
var edge = new Vec3d(.75, .69, .5);
var middle = new Vec3d(.5, .69, .5);
void Aim(Vec3d point, WheelAction action, bool sneak = false, bool sprint = false)
{
    if (wheel.ActionAt(point, sneak, sprint) != action) throw new Exception($"Targeting {action}");
}
Aim(edge, WheelAction.Center);
Aim(middle, WheelAction.Open);
Check("kick", "Lump");
Check("open", "Center the clay");
Check("raise", "Center the clay");
Check("center", "Centered");
Check("center", "Open the center");
now += 12000;
Check("open", "Kick the wheel");
Check("kick", "Centered");
Check("open", "Opened");
Check("narrow", "Pull the walls");
Aim(middle, WheelAction.Raise);
Aim(edge, WheelAction.Narrow, true);
Aim(edge, WheelAction.Widen, false, true);
Aim(edge, WheelAction.Compress, true, true);
Check("raise", "bowl");
Check("raise", "crock");
Check("raise", "height 4");
Check("raise", "height 5");
Check("raise", "height 5");
Check("compress", "height 4");
Check("narrow", "jug");
Check("widen", "crock");
Check("narrow", "jug");
now += 12000;
Check("raise", "Kick the wheel");
void Finish(bool skip)
{
    var low = new Vec3d(.5, .25, .5);
    Aim(low, WheelAction.Dry, true);
    Check("lift", "Start drying");
    Check("dry", "Resting");
    Check("raise", "Still wet");
    hours += 3.99;
    Check("turn", "Still wet");
    if (skip) Check("advance", "Resting");
    else hours += .02;
    Aim(edge, WheelAction.Turn);
    Check("turn", "Inverted");
    Aim(edge, WheelAction.Skim);
    Aim(middle, WheelAction.Hollow);
    Check("skim", "Kick");
    Check("kick", "Inverted");
    Check("hollow", "Skim");
    Check("skim", "Skimmed");
    Check("skim", "Hollow");
    Reload();
    Check("hollow", "Kick");
    Check("kick", "Skimmed");
    Check("hollow", "FinalDry");
    hours += 7.99;
    Reload();
    Check("lift", "Wait until");
    if (skip) Check("advance", "FinalDry");
    else hours += .02;
    Aim(low, WheelAction.Lift, true);
    Check("lift", "cleared");
    if (wheel.Finish != FinishStage.Wet) throw new Exception("Stale drying stage");
}
void Reload()
{
    AttachBlock();
    var data = new TreeAttribute();
    wheel.ToTreeAttributes(data);
    wheel = new WheelEntity { Api = api, Pos = selection.Position };
    AttachBlock();
    wheel.FromTreeAttributes(data, world);
}
Finish(true);
Check("lift", "Load two");
if (output.Single().Collectible.Code.Path != "jug-blue-raw") throw new Exception("Wrong jug");
Load("red");
Check("lift", "cleared");
if (output[1].Collectible.Code.Path != "clay-red" || output[1].StackSize != 2) throw new Exception("Bad refund");
foreach (bool open in new[] { false, true })
{
    Load("red");
    Check("kick", "Lump");
    Check("center", "Centered");
    if (open) Check("open", "Opened");
    Check("lift", "cleared");
    if (output[^1].Collectible.Code.Path != "clay-red" || output[^1].StackSize != 2)
        throw new Exception("Preparation refund");
}
foreach (var color in new[] { "blue", "red", "fire" })
foreach (var form in new[] { "bowl", "crock", "jug" })
{
    Load(color);
    Check("kick", "height 1");
    Check("center", "Centered");
    Check("open", "Opened");
    Check("raise", "bowl");
    if (form != "bowl") Check("raise", "crock");
    if (form == "jug")
    {
        Check("raise", "height 4");
        Check("narrow", "jug");
    }
    int before = output.Count;
    Finish(false);
    if (output.Count != before + 1 || output[^1].StackSize != 1 ||
        output[^1].Collectible.Code.ToString() != $"game:{form}-{color}-raw")
        throw new Exception($"Wrong output for {color} {form}");
}
// Exercise the same transactions used by physical clicks, including stale clicks.
void AttachBlock()
{
    // The engine normally supplies this before deserializing the block entity.
    var code = wheel is FrameEntity ? "frame" : "wheel";
    typeof(BlockEntity).GetProperty("Block").SetValue(wheel, world.GetBlock(new AssetLocation("potterscraft", code)));
    wheel.Behaviors = new();
}
AttachBlock();
var legacy = new TreeAttribute();
legacy.SetString("clay", "blue");
wheel.FromTreeAttributes(legacy, world);
if (!wheel.Ready || wheel.Color != "blue" || wheel.RecoverParts().Any()) throw new Exception("Legacy save");
legacy.SetBool("shaped", true);
legacy.SetInt("height", 4);
legacy.SetInt("rim", 2);
wheel.FromTreeAttributes(legacy, world);
Finish(false);
if (output[^1].Collectible.Code.Path != "jug-blue-raw") throw new Exception("Legacy payout");
wheel = new FrameEntity { Api = api, Pos = selection.Position };
AttachBlock();
Check("kick", "Finish assembling");
Check("panel", "Finish assembling");
var top = new Vec3d(.5, .69, .15);
slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation("game:fat")));
if (wheel.Assemble(slot, top) || slot.Empty) throw new Exception("Accepted grease too soon");
string[] parts = { "potterscraft:flywheel", "game:woodenaxle-ud", "game:fat", "potterscraft:wheelhead" };
for (int i = 0; i < parts.Length; i++)
{
    var code = new AssetLocation(parts[i]);
    slot.Itemstack = i == 1 ? new ItemStack(world.GetBlock(code), 2) : new ItemStack(world.GetItem(code), 2);
    if (!wheel.Assemble(slot, top) || slot.StackSize != 1 || wheel.Assemble(slot, top))
        throw new Exception("Incorrect part consumption");
    if (!wheel.RecoverParts().Select(s => s.Collectible.Code.ToString()).SequenceEqual(parts.Take(i+1).Where(c => c != "game:fat")))
        throw new Exception("Incorrect disassembly");
}
slot.Itemstack = null;
var kick = new Vec3d(.5, .25, .05);
if (wheel.Assemble(slot, top) || !wheel.Assemble(slot, kick) || !wheel.Assemble(slot, top) || wheel.Assemble(slot, top))
    throw new Exception("First balance mark");
var saved = new TreeAttribute();
wheel.ToTreeAttributes(saved);
wheel = new FrameEntity { Api = api, Pos = selection.Position };
AttachBlock();
wheel.FromTreeAttributes(saved, world);
var east = new Vec3d(.85, .69, .5);
if (wheel.Stage != 5 || wheel.Assemble(slot, east) || !wheel.Assemble(slot, kick)) throw new Exception("Frame reload");
now += 12000;
if (wheel.Assemble(slot, east) || !wheel.Assemble(slot, kick) || !wheel.Assemble(slot, east)
    || !wheel.Assemble(slot, new Vec3d(.5, .69, .85)) || !wheel.Ready || wheel.Assemble(slot, kick))
    throw new Exception("Balancing failed");
Check("off", "testing off");
access = false;
Check("panel", "denied");
access = true;
BlockPos opened = null;
commands.Run(api, player, "panel", pos => opened = pos);
if (opened == null || !opened.Equals(wheel.Pos) || !commands.Enabled(player.PlayerUID))
    throw new Exception("Panel target or permission");
Load("fire");
Check("raise", "Kick the wheel");
foreach (var step in new[] { ThrowStage.Centered, ThrowStage.Opened })
{
    Check("kick", "height 1");
    Check(step == ThrowStage.Centered ? "center" : "open", step.ToString());
    saved = new TreeAttribute();
    wheel.ToTreeAttributes(saved);
    wheel = new FrameEntity { Api = api, Pos = selection.Position };
    AttachBlock();
    wheel.FromTreeAttributes(saved, world);
    if (wheel.Progress != step) throw new Exception("Preparation reload");
    Check("raise", "Kick the wheel");
}
Check("kick", "height 1");
Check("raise", "height 2");
Check("narrow", "rim 2");
saved = new TreeAttribute();
wheel.ToTreeAttributes(saved);
wheel = new FrameEntity { Api = api, Pos = selection.Position };
AttachBlock();
wheel.FromTreeAttributes(saved, world);
if (!wheel.Ready || wheel.Color != "fire" || wheel.Height != 2 || wheel.Rim != 2 || !saved.GetBool("shaped"))
    throw new Exception("Completed wheel reload");
Check("raise", "Kick the wheel");
// The engine separately drops the frame. Only count the entity's hardware and clay.
wheel.OnBlockBroken();
if (!drops.Select(s => s.Collectible.Code.ToString()).SequenceEqual(new[] { parts[0], parts[1], parts[3], "game:clay-fire" })
    || drops.Any(s => s.StackSize != (s.Collectible.Code.Path == "clay-fire" ? 2 : 1)))
    throw new Exception("Broken wheel drops");
Console.WriteLine("Assembly, recovery, save compatibility and balancing passed.");
Check("off", "testing off");
Check("kick", "on first");
Console.WriteLine("Wheel checks passed for all nine clay and vessel combinations.");

// Exercise both shelves through real item attributes. The second pot waits
// independently while the first is cut, remounted and trimmed.
var rack = new RackEntity { Api = api, Pos = wheel.Pos, Behaviors = new() };
typeof(BlockEntity).GetProperty("Block").SetValue(rack, world.GetBlock(new AssetLocation("potterscraft:rack")));
var potter = new WheelUser("Blue Fuzz", true, false);
// Check the shipped recipe against the class assets independently of the Creative panel.
var assetRoot = Path.Combine(AppContext.BaseDirectory, "assets", "potterscraft");
System.Text.Json.JsonElement Asset(string path) =>
    System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(File.ReadAllText(Path.Combine(assetRoot, path)));
// Walk the shipped guide graph by page code. The in-game handbook opens
// these codes directly, so an old title or a filename cannot substitute.
{
    var english = Asset("lang/en.json");
    var pages = new Dictionary<string, string>();
    foreach (var file in Directory.GetFiles(Path.Combine(assetRoot, "config", "handbook"), "*.json"))
    {
        var page = Asset(file);
        string Translate(string key) => english.GetProperty(page.GetProperty(key).GetString().Split(':')[1]).GetString();
        string code = page.GetProperty("pageCode").GetString();
        if (string.IsNullOrWhiteSpace(Translate("title")) || string.IsNullOrWhiteSpace(Translate("text")))
            throw new Exception("Missing handbook copy for " + code);
        pages.Add(code, Translate("text"));
    }
    const string startPage = "potterscraft-wheel";
    var seen = new HashSet<string>();
    void Walk(string code)
    {
        if (!seen.Add(code)) return;
        if (!pages.TryGetValue(code, out var body)) throw new Exception("Missing handbook target " + code);
        var links = System.Text.RegularExpressions.Regex.Matches(body, "href=\"handbook://([^\"]+)\"")
            .Select(m => m.Groups[1].Value).ToArray();
        if (code != startPage && !links.Contains(startPage)) throw new Exception("Missing Start here link on " + code);
        foreach (var target in links.Where(t => t.StartsWith("potterscraft-"))) Walk(target);
    }
    Walk(startPage);
    if (seen.Count != pages.Count) throw new Exception("Unreachable pottery handbook guide");
    Console.WriteLine($"Handbook navigation passed for {seen.Count} pottery guides.");
}
var trait = Asset("recipes/grid/stamp.json").GetProperty("requiresTrait").GetString();
var profession = Asset("config/characterclasses.json").EnumerateArray().Single(c => c.GetProperty("code").GetString() == "potter");
if (!profession.GetProperty("traits").EnumerateArray().Any(t => t.GetString() == trait) ||
    !Asset("config/traits.json").EnumerateArray().Any(t => t.GetProperty("code").GetString() == trait))
    throw new Exception("Stamp recipe requires an unavailable trait");
var signature = Maker.Sign("Blue Fuzz", false);
var design = "#.#".PadRight(80, '.') + "#";
foreach (double scale in new[] { .75, 1, 1.25, 1.5, 2 })
foreach (bool preview in new[] { false, true })
{
    double width = (preview ? 108 : 252) * scale;
    for (int i = 0; i < 81; i++)
    {
        var (x, y, size) = CarvingDialog.Cell(i, width, preview);
        if (x < 0 || y < 0 || size <= 0 || x + size > width || y + size > width)
            throw new Exception("Clipped carving surface");
        if (!preview && ((int)((x + size/2)*9/width) != i%9 || (int)((y + size/2)*9/width) != i/9))
            throw new Exception("Carving click mismatch");
    }
}
var custom = Maker.Sign("Blue Fuzz", false, design);
if (custom == signature || Maker.Sign("Blue Fuzz", true, design) != custom ||
    string.Concat(Maker.Rows(custom.Split(' ')[0])) != design)
    throw new Exception("Custom stamp orientation or sneak override");
Hold("stamp");
foreach (string bad in new[] { "", new string('.', 81), design[1..], design + ".", design[..80] + "<" })
    if (PotterySystem.Carve(slot.Itemstack, bad)) throw new Exception("Invalid stamp accepted");
if (!PotterySystem.Carve(slot.Itemstack, design) || PotterySystem.Carve(slot.Itemstack, new string('#', 81)) ||
    slot.Itemstack.Clone().Attributes.GetString(Maker.Pattern) != design)
    throw new Exception("Permanent stamp changed");
Hold("bat");
if (PotterySystem.Carve(slot.Itemstack, design)) throw new Exception("Carved wrong item");
Hold(null);
if (signature != "☀ BF · Blue Fuzz" || Maker.Sign("Blue Fuzz", true) == signature)
    throw new Exception("Stamp symbol or initials");
void Act(WheelAction action, bool ok = true)
{
    var error = wheel.Use(inventory, action, potter);
    if ((error == null) != ok) throw new Exception($"{action}: {error}");
}
void Hold(string code) => slot.Itemstack = code == null ? null :
    new ItemStack(world.GetItem(new AssetLocation("potterscraft", code)));
void Shelf(int index, bool ok = true)
{
    if ((rack.Use(index, inventory, false) == null) != ok) throw new Exception("Shelf " + index);
}
wheel = new WheelEntity { Api = api, Pos = selection.Position };
AttachBlock();
foreach (var color in new[] { "blue", "red", "fire" })
{
    for (int i = 0; i < 2; i++)
    {
        Hold("bat");
        Act(WheelAction.Load);
        Load(color);
        Act(WheelAction.Kick);
        var spin = new TreeAttribute();
        wheel.ToTreeAttributes(spin);
        if (spin.GetInt("remaining") != 15000) throw new Exception("Potter spin");
        Act(WheelAction.Center);
        Act(WheelAction.Open);
        Act(WheelAction.Raise);
        if (i == 0)
        {
            Act(WheelAction.Raise);
            Act(WheelAction.Raise);
            Act(WheelAction.Narrow);
        }
        Hold("stamp");
        Act(WheelAction.Stamp, false);
        Hold("rib");
        Act(WheelAction.Rib);
        Hold(null);
        Reload();
        Act(WheelAction.Dry);
        if (wheel.Bat || wheel.Color != "" || Piece.Unpack(output[^1]) is not { Smooth: true, Kind: "loadedbat" })
            throw new Exception("Bat transfer");
        slot.Itemstack = output[^1];
        if (i == 1) Shelf(0, false);
        Shelf(i);
        if (!slot.Empty) throw new Exception("Shelf failed to consume pot");
        hours++;
    }
    var stored = new TreeAttribute();
    rack.ToTreeAttributes(stored);
    rack.Shelves[0] = rack.Shelves[1] = null;
    rack.FromTreeAttributes(stored, world);
    var quartz = new ItemStack(world.GetItem(new AssetLocation(Burnishing.Tool)));
    slot.Itemstack = quartz;
    Shelf(0, false);
    Hold("cutwire");
    Shelf(0, false);
    hours += 2;
    Shelf(1, false);
    slot.Itemstack = quartz;
    Shelf(0);
    rack.ToTreeAttributes(stored);
    rack.FromTreeAttributes(stored, world);
    if (slot.Itemstack != quartz || rack.Shelves[0].Pot.Passes != 1 || rack.Shelves[1].Pot.Passes != 0)
        throw new Exception("Shelf burnishing leaked or consumed quartz");
    Hold("cutwire");
    Shelf(0);
    if (output[^1].Collectible.Code.Path != "bat") throw new Exception("Missing bat");
    Shelf(0, false);
    Hold(null);
    Shelf(0);
    slot.Itemstack = output[^1];
    Act(WheelAction.Mount);
    Reload();
    if (!wheel.Remounted || !wheel.Smooth || wheel.Form != "jug") throw new Exception("Lost profile");
    slot.Itemstack = quartz;
    Act(WheelAction.Burnish);
    Act(WheelAction.Burnish, false);
    Reload();
    if (!wheel.Burnished || wheel.Passes != 2 || slot.Itemstack != quartz) throw new Exception("Rib bonus or remount");
    Hold("stamp");
    // A traded stamp works for a sneaking non-Potter. Refuse a second user's overwrite.
    var signer = color == "red" ? new WheelUser("Red Clay", false, true) : potter;
    if (color == "fire" && !PotterySystem.Carve(slot.Itemstack, design)) throw new Exception("Carving");
    var expectedMark = color == "red" ? "☾ RC · Red Clay" : color == "fire" ? custom : signature;
    if (wheel.Use(inventory, WheelAction.Stamp, signer) != null) throw new Exception("Stamp refused");
    Act(WheelAction.Stamp, false);
    Reload();
    if (wheel.Mark != expectedMark || slot.Empty) throw new Exception("Stamp reload or tool loss");
    Hold(null);
    Act(WheelAction.Kick);
    Act(WheelAction.Skim, false);
    Hold("looptool");
    Act(WheelAction.Skim);
    Act(WheelAction.Hollow);
    Act(WheelAction.Hollow, false);
    if (output[^1].Collectible.Code.Path != "scraps-" + color) throw new Exception("Scrap mismatch");
    slot.Itemstack = output[^2];
    Shelf(0);
    Shelf(0, false);
    rack.ToTreeAttributes(stored);
    rack.FromTreeAttributes(stored, world);
    hours += 8;
    slot.Itemstack = quartz;
    Shelf(0, false);
    Hold(null);
    Shelf(0);
    if (!VesselProfile.Read(output[^1].Attributes).Smooth) throw new Exception("Rack lost rib work");
    if (!Burnishing.Visible(output[^1]) || wheel.Passes != 0) throw new Exception("Rack finish or wheel reset");
    if (output[^1].Attributes.GetString(Maker.Key) != expectedMark || wheel.Mark != "")
        throw new Exception("Lost or leaked maker at rack");
    if (output[^1].Collectible.Code.Path != $"jug-{color}-raw") throw new Exception("Rack payout");
    Shelf(0, false);
    drops.Clear();
    rack.OnBlockBroken();
    if (Piece.Unpack(drops.Single())?.Form != "bowl") throw new Exception("Rack recovery");
}
Console.WriteLine("Bat, rack, wire, rib, loop, recovery and transfer checks passed.");

foreach (var color in new[] { "blue", "red", "fire" })
{
    wheel = new WheelEntity { Api = api, Pos = selection.Position };
    AttachBlock();
    Load(color);
    Act(WheelAction.Kick);
    Act(WheelAction.Center);
    Act(WheelAction.Open);
    Act(WheelAction.Raise);
    Act(WheelAction.Narrow);
    Hold("rib");
    Act(WheelAction.Rib);
    Hold("cutwire");
    Act(WheelAction.Cut, false);
    Hold(null);
    Act(WheelAction.Dry);
    int before = output.Count;
    Hold("cutwire");
    var wire = slot.Itemstack;
    hours += 3.5;
    Act(WheelAction.Cut, false);
    Reload();
    hours += .5;
    Act(WheelAction.Cut);
    Act(WheelAction.Cut, false);
    if (slot.Itemstack != wire || output.Count != before + 1 || wheel.Color != "" ||
        Piece.Unpack(output[^1]) != new Piece(color, 2, 2, true, "leatherware"))
        throw new Exception("Wire cut changed tool, profile or payout");
    slot.Itemstack = output[^1];
    Act(WheelAction.Load);
    Reload();
    Hold("cutwire");
    Act(WheelAction.Cut, false);
    if (!wheel.Remounted || !wheel.Inverted || !wheel.Smooth || wheel.Color != color || wheel.Rim != 2)
        throw new Exception("Remounted wire-cut pot lost profile");
}
Console.WriteLine("Bare wheel wire cut, timing, duplicate rejection and remount passed.");

wheel = new WheelEntity { Api = api, Pos = selection.Position };
AttachBlock();
Load("red");
Act(WheelAction.Kick);
Act(WheelAction.Center);
Act(WheelAction.Open);
Act(WheelAction.Raise);
slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation(Burnishing.Tool)));
Act(WheelAction.Burnish, false);
Hold(null);
Act(WheelAction.Dry);
slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation(Burnishing.Tool)));
Act(WheelAction.Burnish, false);
hours += 4;
Act(WheelAction.Burnish);
Act(WheelAction.Burnish);
if (wheel.Burnished) throw new Exception("Unsmoothed clay needs three passes");
Hold(null);
Act(WheelAction.Turn);
Act(WheelAction.Kick);
slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation(Burnishing.Tool)));
Act(WheelAction.Burnish, false);
now += 16000;
Act(WheelAction.Burnish);
Hold(null);
Act(WheelAction.Kick);
Act(WheelAction.Skim);
Act(WheelAction.Hollow);
hours += 8;
Act(WheelAction.Lift);
if (!Burnishing.Visible(output[^1]) || wheel.Passes != 0) throw new Exception("Bare wheel burnish");
Console.WriteLine("Burnishing on both stations, rib advantage, timing and reset passed.");

KilnEntity NewKiln()
{
    var entity = new KilnEntity { Api = api, Pos = wheel.Pos, Behaviors = new() };
    typeof(BlockEntity).GetProperty("Block").SetValue(entity, world.GetBlock(new AssetLocation("potterscraft:kiln")));
    return entity;
}
var kiln = NewKiln();
void Stoke(string code = null, int count = 1, bool ok = true)
{
    slot.Itemstack = code == null ? null : code.EndsWith("-raw") || code.Contains("torch-")
        ? new ItemStack(world.GetBlock(new AssetLocation(code)), count)
        : new ItemStack(world.GetItem(new AssetLocation(code)), count);
    var error = kiln.Use(inventory);
    if ((error == null) != ok || (!ok && code != null && slot.StackSize != count))
        throw new Exception($"Kiln {code} {kiln.Phase}: {error}");
}
void ReloadKiln()
{
    var saved = new TreeAttribute();
    kiln.ToTreeAttributes(saved);
    kiln = NewKiln();
    kiln.FromTreeAttributes(saved, world);
}
const string bricks = "game:burnedbrick-fire", log = "game:firewood", torch = "game:torch-basic-lit-up";
Stoke(bricks, 3, false);
Stoke(bricks, 8);
if (slot.StackSize != 4) throw new Exception("Firebox cost");
ReloadKiln();
Stoke(bricks, 4);
ReloadKiln();
if (kiln.Assembled) throw new Exception("Unsealed chamber counted as complete");
Stoke("game:clay-fire");
ReloadKiln();
if (!kiln.Assembled) throw new Exception("Sealed kiln lost its crown on reload");
Stoke(log, ok: false);
Stoke("game:bowl-blue-fired", ok: false);
Stoke("other:bowl-blue-raw", ok: false);
const string creamDose = "potterscraft:glaze-cream";
Stoke(creamDose, ok: false);
Stoke("game:bowl-blue-raw");
Stoke(creamDose, ok: false);
Stoke();
foreach (var style in new[] { GlazePattern.Half, GlazePattern.Rim, GlazePattern.Band })
{
    slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation("potterscraft:bisque-jug-red")));
    new VesselProfile(5,2,false).Write(slot.Itemstack.Attributes);
    if (kiln.Use(inventory) != null) throw new Exception("Pattern bisque refused");
    offhand.Itemstack = style == GlazePattern.Half ? null :
        new ItemStack(world.GetItem(new AssetLocation("potterscraft:glazebrush")));
    slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation(creamDose)), 2);
    if (kiln.Use(inventory, style != GlazePattern.Rim) != null || slot.StackSize != 1 ||
        (style != GlazePattern.Half && offhand.Empty)) throw new Exception("Pattern cost");
    offhand.Itemstack = null;
    ReloadKiln();
    Stoke();
    slot.Itemstack = output[^1];
    if (slot.Itemstack.Attributes.GetInt(Glazing.Key) != (int)style || kiln.Use(inventory) != null)
        throw new Exception("Pattern lost on cold unload");
    for (int n = 0; n < 4; n++) Stoke(log);
    Stoke(torch);
    ReloadKiln();
    hours += 12;
    Stoke();
    if (output[^1].Attributes.GetInt(Glazing.Key) != (int)style ||
        output[^1].Attributes.GetString(Glazing.Body) != "earthyorange") throw new Exception("Pattern firing");
}
var glazeRecipes = Asset("recipes/grid/glaze.json");
foreach (var finish in KilnEntity.Finishes)
{
    string dose = "potterscraft:glaze-" + finish;
    var recipe = glazeRecipes.EnumerateArray().Single(r => r.GetProperty("output").GetProperty("code").GetString() == dose);
    if (recipe.GetProperty("output").GetProperty("quantity").GetInt32() != 4 ||
        recipe.GetProperty("ingredientPattern").GetString().Count(c => c == 'I') != Array.IndexOf(KilnEntity.Finishes, finish))
        throw new Exception("Wrong glaze yield or pigment ratio");
    foreach (var form in new[] { "bowl", "jug", "crock" })
    {
        string bisqueCode = $"potterscraft:bisque-{form}-blue";
        slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation(bisqueCode)));
        Maker.Write(slot.Itemstack.Attributes, custom);
        if (kiln.Use(inventory) != null) throw new Exception("Signed bisque refused");
        Stoke(log);
        Stoke(dose, ok: false);
        Stoke();
        Stoke("potterscraft:glaze-unknown", ok: false);
        Stoke(dose, 4);
        if (slot.StackSize != 3) throw new Exception("Dose cost");
        ReloadKiln();
        Stoke(creamDose, ok: false);
        Stoke();
        if (output[^1].Attributes.GetString(KilnEntity.GlazeKey) != finish ||
            output[^1].Collectible.Code.ToString() != bisqueCode) throw new Exception("Cold glaze loss");
        slot.Itemstack = output[^1];
        if (kiln.Use(inventory) != null) throw new Exception("Coated bisque refused");
        Stoke(bisqueCode);
        for (int n = 0; n < 4; n++) Stoke(log);
        Stoke(torch);
        Stoke(dose, ok: false);
        ReloadKiln();
        hours += 12;
        Stoke();
        if (output[^1].Attributes.HasAttribute(KilnEntity.GlazeKey) ||
            output[^1].Collectible.Code.ToString() != $"game:{form}-blue-fired") throw new Exception("Glaze spread");
        Stoke();
        if (output[^1].Attributes.GetString(Maker.Key) != custom ||
            output[^1].Attributes.GetString(KilnEntity.GlazeKey) != finish ||
            output[^1].Collectible.Code.ToString() != $"game:{form}-{finish}-fired")
            throw new Exception("Glaze firing or signature lost");
    }
}
Console.WriteLine("Glaze recipes, dose limits, cold retrieval and mixed firing passed.");
var cut = Asset("recipes/grid/testtile.json").GetProperty("output");
if (cut.GetProperty("quantity").GetInt32() != 4 || cut.GetProperty("code").GetString() != KilnEntity.RawTile)
    throw new Exception("Tile yield");
void FireTiles()
{
    for (int n = 0; n < 4; n++) Stoke(log);
    Stoke(torch);
    ReloadKiln();
    hours += 12;
}
Stoke(KilnEntity.RawTile, 4);
if (slot.StackSize != 3) throw new Exception("Tile stack cost");
Stoke(creamDose, ok: false);
Stoke(KilnEntity.BisqueTile, ok: false);
Stoke("game:bowl-blue-raw");
Stoke();
Stoke();
for (int n = 0; n < 4; n++) Stoke(KilnEntity.RawTile);
FireTiles();
for (int n = 0; n < 4; n++)
{
    Stoke();
    if (output[^1].Item?.Code.ToString() != KilnEntity.BisqueTile || FootDialog.IsVessel(output[^1]))
        throw new Exception("Tile bisque or inspection");
}
Stoke(KilnEntity.BisqueTile);
Stoke(KilnEntity.RawTile, ok: false);
Stoke("potterscraft:bisque-jug-blue");
Stoke();
foreach (string finish in KilnEntity.Finishes)
{
    Stoke(KilnEntity.BisqueTile);
    Stoke("potterscraft:glaze-" + finish);
    Stoke(creamDose, ok: false);
    Stoke();
    slot.Itemstack = output[^1];
    if (slot.Itemstack.Attributes.GetString(KilnEntity.GlazeKey) != finish || kiln.Use(inventory) != null)
        throw new Exception("Cold tile recovery");
}
FireTiles();
foreach (string finish in KilnEntity.Finishes.Reverse().Append("bare"))
{
    Stoke();
    string code = "potterscraft:testtile-" + finish;
    if (output[^1].Item?.Code.ToString() != code ||
        output[^1].Attributes.GetString(KilnEntity.GlazeKey, "bare") != finish)
        throw new Exception("Tile sample mismatch");
    Stoke(code, ok: false);
}
Console.WriteLine("Test tiles, mixed loads, bare control, cold recovery and refiring checks passed.");
foreach (var color in new[] { "blue", "fire", "red" })
{
    var raw = new[] { "bowl", "crock", "jug", "bowl" }.Select(f => $"game:{f}-{color}-raw").ToArray();
    var batch = raw;
    for (int pass = 0; pass < 2; pass++)
    {
        Stoke(batch[0]);
        Stoke(pass == 0 ? "potterscraft:bisque-jug-fire" : raw[0], ok: false);
        foreach (var code in batch.Skip(1)) Stoke(code);
        Stoke(batch[0], ok: false);
        Stoke(log);
        Stoke(torch, ok: false);
        Stoke();
        if (output[^1].Collectible.Code.ToString() != log) throw new Exception("Cold fuel recovery");
        for (int n = 0; n < 4; n++) Stoke(log);
        Stoke(log, ok: false);
        Stoke("game:torch-basic-extinct-up", ok: false);
        Stoke(torch);
        if (kiln.Phase != "Preheating" || slot.Empty) throw new Exception("Ignition");
        hours += 2;
        ReloadKiln();
        if (kiln.Phase != "Firing") throw new Exception("Firing reload");
        Stoke(ok: false);
        hours += 6;
        if (kiln.Phase != "Cooling") throw new Exception("Cooling");
        Stoke(ok: false);
        hours += 4;
        if (kiln.Phase != "Ready") throw new Exception("Ready");
        Stoke(log, ok: false);
        foreach (var form in new[] { "bowl", "jug", "crock", "bowl" })
        {
            Stoke();
            var expected = pass == 0 ? $"potterscraft:bisque-{form}-{color}" :
                $"game:{form}-{(color == "red" ? "earthyorange" : color)}-fired";
            if (output[^1].Collectible.Code.ToString() != expected) throw new Exception(expected);
            ReloadKiln();
        }
        Stoke(ok: false);
        batch = output.TakeLast(4).Reverse().Select(s => s.Collectible.Code.ToString()).ToArray();
    }
}
// Identical inputs must stay distinct across both LIFO unloads and a mid-fire save.
ItemStack Bowl(string mark)
{
    var stack = new ItemStack(world.GetBlock(new AssetLocation("game:bowl-blue-raw")));
    Maker.Write(stack.Attributes, mark);
    return stack;
}
var other = Maker.Sign("Red Clay", true);
foreach (string form in new[] { "bowl", "crock", "jug" })
{
    var fired = new ItemStack(world.GetBlock(new AssetLocation($"game:{form}-blue-fired")));
    var bisquePiece = new ItemStack(world.GetItem(new AssetLocation($"potterscraft:bisque-{form}-blue")));
    if (!FootDialog.IsVessel(fired) || !FootDialog.Empty(fired) || !FootDialog.IsVessel(Bowl(signature)) ||
        !FootDialog.IsVessel(bisquePiece) || FootDialog.IsVessel(new ItemStack(world.GetItem(new AssetLocation("potterscraft:stamp")))))
        throw new Exception("Inspection eligibility");
    Maker.Write(fired.Attributes, signature);
    var contents = new TreeAttribute();
    fired.Attributes["contents"] = contents;
    contents.SetItemstack("0", Bowl(""));
    if (FootDialog.Empty(fired)) throw new Exception("Filled vessel flipped");
    contents.RemoveAttribute("0");
    fired.Attributes.SetFloat("quantityServings", 0.25f);
    if (FootDialog.Empty(fired)) throw new Exception("Partial meal flipped");
    fired.Attributes.SetFloat("quantityServings", 0);
    fired.Attributes.SetBool("sealed", true);
    if (FootDialog.Empty(fired)) throw new Exception("Sealed crock flipped");
    fired.Attributes.SetBool("sealed", false);
    if (!FootDialog.Empty(fired) || fired.Attributes.GetString(Maker.Key) != signature)
        throw new Exception("Emptying changed signature or blocked inspection");
}
Console.WriteLine("Empty, filled, partially served and sealed vessel checks passed.");
var bowls = new[] { Bowl(signature), Bowl(other), Bowl(""), Bowl(custom) };
if (bowls[0].Attributes.Equals(world, bowls[1].Attributes) || bowls[2].Attributes.HasAttribute(Maker.Key))
    throw new Exception("Maker identity");
foreach (var pass in new[] { "potterscraft:bisque-bowl-blue", "game:bowl-blue-fired" })
{
    foreach (var bowl in bowls)
    {
        slot.Itemstack = bowl;
        if (kiln.Use(inventory) != null) throw new Exception("Marked load");
    }
    for (int n = 0; n < 4; n++) Stoke(log);
    Stoke(torch);
    ReloadKiln();
    hours += 12;
    for (int i = bowls.Length - 1; i >= 0; i--)
    {
        Stoke();
        bowls[i] = output[^1];
        if (bowls[i].Collectible.Code.ToString() != pass ||
            bowls[i].Attributes.GetString(Maker.Key, "") != new[] { signature, other, "", custom }[i])
            throw new Exception("Kiln mixed signatures");
    }
}
Console.WriteLine("Stamp, signature isolation, rack, save and double firing passed.");
Stoke("game:jug-red-raw");
for (int n = 0; n < 4; n++) Stoke(log);
Stoke(torch);
drops.Clear();
kiln.OnBlockBroken();
if (drops.Count != 2 || drops[0].StackSize != 8 || drops[1].Collectible.Code.Path != "jug-red-raw")
    throw new Exception("Hot kiln recovery");
Console.WriteLine("Kiln construction, four-piece batches, timers, reloads, hot recovery and both firings passed for nine vessels.");

// Compare camera math against the game's actual view vector in all quadrants.
foreach (var direction in new[] { Control.North, Control.South, Control.East, Control.West, Control.Up, Control.Down })
{
    var offset = WheelCommands.Step(direction);
    if (offset.Length() != .5) throw new Exception("Wrong step size");
    offset.Add(.1, -.2, .15);
    var (yaw, pitch) = WorkshopPanel.Angles(offset);
    var view = new Vintagestory.API.Common.Entities.EntityPos { Yaw = yaw, Pitch = pitch }.GetViewVector();
    offset.Normalize();
    if (offset.Sub(view.X, view.Y, view.Z).Length() > .0001) throw new Exception("Aim mismatch");
}
if (WheelCommands.Step((Control)999) != null || WheelCommands.Step(Control.Kiln) != null)
    throw new Exception("Unexpected movement");
var request = new WorkshopMessage { Action = Control.Lower, X = -45, Y = 3, Z = 8, Dimension = 2 };
var copy = ProtoBuf.Serializer.DeepClone(request);
if (copy.Action != Control.Lower || copy.X != -45 || copy.Y != 3 || copy.Z != 8 || copy.Dimension != 2)
    throw new Exception("Admin packet mismatch");
Console.WriteLine("Workshop camera vectors, half-steps and station packet passed.");

// Exercise the actual game assemblies so changes to private rendering hooks
// are caught here, before joining a world with a new Vintage Story build.
GroundPots.Start();
GroundPots.Start();
// A shared client and server must still apply exactly one modifier.
foreach (string finish in KilnEntity.Finishes)
{
    var crock = new BlockCrock { Code = new AssetLocation($"game:crock-{finish}-fired"), BlockId = 5 };
    var sample = new DummySlot { Itemstack = new ItemStack(crock) };
    var attrs = sample.Itemstack.Attributes;
    void Rate(float expected, EnumTransitionType transition = EnumTransitionType.Perish)
    {
        float actual = crock.GetContainingTransitionModifierContained(world, sample, transition);
        if (Math.Abs(expected - actual) > .00001f) throw new Exception($"Crock {finish}: {actual} vs {expected}");
    }
    attrs.SetBool("sealed", true);
    Rate(.25f);
    attrs.SetString(KilnEntity.GlazeKey, "black");
    Rate(.25f);
    attrs.SetString(KilnEntity.GlazeKey, finish);
    Rate(.225f);
    attrs.SetString("recipeCode", "meatystew");
    Rate(.09f);
    Rate(1f, EnumTransitionType.Ripen);
    attrs.RemoveAttribute("sealed");
    Rate(.85f);
    attrs.SetBool("sealed", true);
    Rate(.09f);
    Maker.Write(attrs, custom);
    var old = sample.Itemstack;
    sample.Itemstack = new ItemStack(crock);
    CrockPreservation.Restore(sample, old);
    Rate(.85f);
    if (!CrockPreservation.Glazed(sample.Itemstack) || sample.Itemstack.Attributes.GetString(Maker.Key) != custom ||
        sample.Itemstack.Attributes.HasAttribute("recipeCode")) throw new Exception("Crock identity or seal leaked");
    sample.Itemstack = new ItemStack(new Block { Code = new AssetLocation("game:bowl-cream-fired"), BlockId = 6 });
    CrockPreservation.Restore(sample, old);
    if (sample.Itemstack.Attributes.HasAttribute(KilnEntity.GlazeKey)) throw new Exception("Transferred glaze to bowl");
}
Console.WriteLine("Sealed crock rates, all glazes, serving identity and non-perish controls passed.");
// Round-trip the same per-quadrant field the server sends on a chunk reload,
// using real vanilla storage slots and fresh item instances.
var ground = new Vintagestory.GameContent.BlockEntityGroundStorage();
var groundSave = new TreeAttribute();
groundSave.SetInt("potterscraftFlipped", 5);
var restore = typeof(GroundPots).GetMethod("Load", BindingFlags.NonPublic | BindingFlags.Static);
var persist = typeof(GroundPots).GetMethod("Save", BindingFlags.NonPublic | BindingFlags.Static);
for (int i = 0; i < 4; i++) ground.Inventory[i].Itemstack = Bowl(signature);
restore.Invoke(null, [ground, groundSave]);
var groundCopy = new TreeAttribute();
persist.Invoke(null, [ground, groundCopy]);
if (groundCopy.GetInt("potterscraftFlipped") != 5) throw new Exception("Lost flipped quadrant");
ground.Inventory[0].Itemstack = Bowl(other);
persist.Invoke(null, [ground, groundCopy]);
if (groundCopy.GetInt("potterscraftFlipped") != 4) throw new Exception("Replaced pot inherited orientation");
ground.Api = api;
ground.Pos = wheel.Pos;
var hit = new BlockSelection { Position = ground.Pos, HitPosition = new Vec3d(.2, .1, .2) };
foreach (var layout in new[] { EnumGroundStorageLayout.SingleCenter, EnumGroundStorageLayout.Quadrants })
{
    typeof(BlockEntityGroundStorage).GetProperty("StorageProps").SetValue(ground,
        new GroundStorageProperties { Layout = layout });
    restore.Invoke(null, [ground, new TreeAttribute()]);
    foreach (var (allowed, expected) in new[] { (false, 0), (true, 1), (true, 0) })
    {

        if (GroundPots.Turn(ground, ground.GetSlotAt(hit), allowed) != allowed)
            throw new Exception("Unexpected access result " + layout);
        persist.Invoke(null, [ground, groundCopy]);
        if (groundCopy.GetInt("potterscraftFlipped") != expected)
            throw new Exception($"Flip interaction {layout} expected {expected}, got {groundCopy.GetInt("potterscraftFlipped")}");
    }
}
GroundPots.Stop();
GroundPots.Stop();
var placements = new PotPositions();
var originalBowl = Bowl(signature);
placements.Set(2, originalBowl);
if (!placements.Flipped(2, originalBowl) || placements.Flipped(1, originalBowl) ||
    placements.Flipped(2, Bowl(signature))) throw new Exception("Orientation leaked");
var shared = CubeMeshUtil.GetCube();
for (int i=0; i<6; i++) shared.AddTextureId(7);
for (int height=1; height<=5; height++)
for (int rim=1; rim<=6; rim++)
foreach (bool rib in new[]{true,false})
{
    var shape = new VesselProfile(height,rim,rib);
    var data = new TreeAttribute();
    shape.Write(data);
    string kind = WheelEntity.Classify(height, rim);
    var vessel = new ItemStack(world.GetBlock(new AssetLocation($"game:{kind}-blue-fired")));
    bool meal = kind == "crock";
    if (VesselCapacity.Limit(vessel, meal) != 0) throw new Exception("Legacy bonus");
    shape.Write(vessel.Attributes);
    float baseline = meal ? 4 : kind == "jug" ? 3 : 1;
    float capacity = VesselCapacity.Limit(vessel, meal);
    if (capacity / baseline is not (1 or 1.25f or 1.5f) || VesselCapacity.Limit(vessel, !meal) != 0)
        throw new Exception($"Invalid capacity {kind} {shape} {capacity}");
    foreach (var smaller in new[] { shape with { Height = height-1 }, shape with { Rim = rim-1 }, shape with { Smooth = !rib } })
    {
        if (WheelEntity.Classify(smaller.Height, smaller.Rim) != kind) continue;
        smaller.Write(vessel.Attributes);
        if (VesselCapacity.Limit(vessel, meal) > capacity) throw new Exception("Capacity decreased");
    }
    var display = VesselProfile.Read(data).Display(shared);
    if (VesselProfile.Read(data) != shape || display == shared ||
        (5 + height*1.35f - 3.8f)*RackEntity.ShelfScale + .5f >= 7)
        throw new Exception("Profile roundtrip or bat clearance");
    for (int i=0;i<display.VerticesCount*3;i+=3)
        if (Math.Abs(display.xyz[i]-.5f) >= .25f || Math.Abs(display.xyz[i+2]-.5f) >= .25f)
            throw new Exception("Profile outside quadrant");
}
var creative = Bowl("");
creative.Attributes.SetLong(VesselProfile.Key, 21);
creative.Attributes.SetLong(Glazing.Key, 3);
if (VesselProfile.Read(creative.Attributes).Code != 21 || Glazing.Read(creative) != GlazePattern.Band)
    throw new Exception("Creative sample lost its profile or band");
creative.Attributes.SetLong(Glazing.Key, (1L << 32) + 3);
if (Glazing.Read(creative) != GlazePattern.Full) throw new Exception("Oversized pattern");
var claySwatch = new TextureAtlasPosition { atlasTextureId = 42, x2 = 1, y2 = 1 };
foreach (var style in Enum.GetValues<GlazePattern>())
{
    var sample = new VesselProfile(5,2,false).Display(shared, style, claySwatch);
    for (int ring = 0; ring < 25; ring++)
    {
        int expected = ring >= 13 || style.Covered(Math.Max(0,ring-2)) ? 7 : 42;
        for (int face = ring*12; face < (ring+1)*12; face++)
            if (sample.TextureIds[sample.TextureIndices[face]] != expected) throw new Exception($"Glaze {style} ring {ring}");
    }
}
var polished = shared.Clone();
Burnishing.Polish(polished, Burnishing.Surface.DryOrBisque);
// Vintage Story 1.22.8 vertexflagbits.ash assigns 1 to medium reflection.
if ((polished.Flags[0] & VertexFlags.WindDataBitsMask) != (1 << VertexFlags.WindDataBitsPos))
    throw new Exception("Dry and bisque clay should use medium shader reflection");
foreach (var surface in new[] { Burnishing.Surface.LeatherHard, Burnishing.Surface.Fired })
{
    var sample = shared.Clone();
    Array.Fill(sample.Rgba, (byte)200);
    Burnishing.Polish(sample, surface);
    if ((sample.Flags[0] & VertexFlags.WindDataBitsMask) != (2 << VertexFlags.WindDataBitsPos) ||
        sample.Rgba[3] != 200 || sample.Rgba[0] != (surface == Burnishing.Surface.Fired ? 166 : 200))
        throw new Exception("Incorrect burnish reflection or opacity for " + surface);
}
if ((polished.Flags[0] & VertexFlags.ReflectiveBitMask) == 0 ||
    (shared.Flags[0] & VertexFlags.ReflectiveBitMask) != 0) throw new Exception("Burnish mesh isolation");
var vertices = shared.xyz.ToArray();
var sun = Impression.Flip(shared, signature);
var moon = Impression.Flip(shared, other);
var carvedMesh = Impression.Flip(shared, custom);
// Three isolated pixels produce three quads before the initials.
var start = shared.VerticesCount * 3;
if (carvedMesh.VerticesCount < shared.VerticesCount + 12 ||
    carvedMesh.xyz[start] >= carvedMesh.xyz[start+12] ||
    carvedMesh.xyz[start+2] >= carvedMesh.xyz[start+26])
    throw new Exception("Mirrored or missing custom mark");
Console.WriteLine("Permanent carving, asymmetric impression and custom signature transfer passed.");
if (!vertices.SequenceEqual(shared.xyz) || sun.VerticesCount <= shared.VerticesCount ||
    moon.VerticesCount == sun.VerticesCount || Impression.Flip(shared, "").VerticesCount != shared.VerticesCount ||
    sun.Indices.Take(sun.IndicesCount).Any(i => i < 0 || i >= sun.VerticesCount))
    throw new Exception("Ground pottery mesh isolation");
Console.WriteLine("Ground hooks, quadrant isolation and physical marks passed.");

RakuStation Station(string kind)
{
    var station = new RakuStation { Api = api, Pos = wheel.Pos, Behaviors = new() };
    typeof(BlockEntity).GetProperty("Block").SetValue(station, world.GetBlock(new AssetLocation("potterscraft:raku" + kind)));
    return station;
}
RakuStation Restore(RakuStation station)
{
    var tree = new TreeAttribute();
    station.ToTreeAttributes(tree);
    var copy = Station(station.Block.Code.Path[4..]);
    copy.FromTreeAttributes(tree, world);
    return copy;
}
void RakuUse(RakuStation station, string code = null, int count = 1, bool ok = true)
{
    if (code != "held") slot.Itemstack = code == null ? null : new ItemStack(world.GetItem(new AssetLocation(code)), count);
    int before = slot.StackSize;
    var reason = station.Use(inventory);
    if ((reason == null) != ok || !ok && before != slot.StackSize)
        throw new Exception($"Raku {code} unexpected result {reason}");
}
var fire = Station("kiln");
var bed = Station("chamber");
RakuUse(fire, "game:burnedbrick-fire", 3, false);
RakuUse(fire, "game:burnedbrick-fire", 4);
RakuUse(fire, KilnEntity.BisqueTile, ok:false);
RakuUse(fire, "game:bowl-blue-raw", ok:false);
foreach (string form in new[] { "bowl", "jug", "crock" })
foreach (string target in new[] { "crackle", "copper", "smoke", "late" })
{
    RakuUse(bed, "game:drygrass");
    if (target is "copper" or "late") RakuUse(bed, "game:metalbit-copper");
    slot.Itemstack = new ItemStack(world.GetItem(new AssetLocation($"potterscraft:bisque-{form}-blue")));
    Maker.Write(slot.Itemstack.Attributes, custom);
    slot.Itemstack.Attributes.SetString(KilnEntity.GlazeKey, "red");
    RakuUse(fire, "held", ok:false);
    slot.Itemstack.Attributes.RemoveAttribute(KilnEntity.GlazeKey);
    Burnishing.Write(slot.Itemstack.Attributes, true);
    RakuUse(fire, "held");
    if (target != "smoke") RakuUse(fire, "potterscraft:glaze-cream");
    RakuUse(fire, "game:firewood");
    RakuUse(fire, "potterscraft:glaze-cream", ok:false);
    RakuUse(fire, "game:firewood");
    RakuUse(fire, "game:torch-basic-lit-up");
    fire = Restore(fire);
    RakuUse(fire, ok:false);
    hours += 4;
    offhand.Itemstack = null;
    RakuUse(fire, ok:false);
    var tongs = new ItemStack(new Item { Tool = EnumTool.Tongs, Code = new AssetLocation("game:tongs") });
    offhand.Itemstack = tongs;
    RakuUse(fire);
    slot.Itemstack = slot.Itemstack.Clone();
    offhand.Itemstack = null;
    RakuUse(bed, "held", ok:false);
    offhand.Itemstack = tongs;
    RakuUse(bed, "held");
    bed = Restore(bed);
    hours += target == "late" ? .5 : .25;
    RakuUse(bed);
    bed = Restore(bed);
    RakuUse(bed, ok:false);
    hours += 2;
    int beforeCount = output.Count;
    RakuUse(bed);
    RakuUse(bed, ok:false);
    string expected = target == "late" ? "smoke" : target;
    if (!output[^1].Attributes.GetBool(Burnishing.Key) || Burnishing.Visible(output[^1]))
        throw new Exception("Raku finish must cover burnishing");
    if (output.Count != beforeCount + 1 || output[^1].Collectible.Code.Path != $"raku-{form}-{expected}" ||
        output[^1].Attributes.GetString(Maker.Key) != custom || !FootDialog.IsVessel(output[^1]) || offhand.Itemstack != tongs)
        throw new Exception("Raku result, signature or tool lost");
}
RakuUse(fire, "potterscraft:bisque-bowl-red");
RakuUse(fire, "potterscraft:glaze-cream");
RakuUse(fire, "game:firewood");
drops.Clear();
fire.OnBlockBroken();
if (drops.Count != 3 || drops.Single(s => s.Collectible.Code.Path == "bisque-bowl-red").Attributes.GetString(KilnEntity.GlazeKey) != "cream")
    throw new Exception("Raku dismantling");
Console.WriteLine("Raku stages, tongs, transfer boundary, reloads, signatures and recovery passed.");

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
