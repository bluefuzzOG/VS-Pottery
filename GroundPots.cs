using System.Runtime.CompilerServices;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace PottersCraft;

// Orientation belongs to a placement, never to an inventory stack. A replacement
// in the same quadrant must not inherit the old pot's orientation.
internal sealed class PotPositions
{
    readonly ItemStack[] inverted = new ItemStack[4];

    internal bool Flipped(int index, ItemStack stack) =>
        index is >= 0 and < 4 && stack != null && inverted[index] == stack;

    internal void Set(int index, ItemStack stack) => inverted[index] = stack;
}

internal static class GroundPots
{
    const string Field = "potterscraftFlipped";
    static readonly ConditionalWeakTable<BlockEntityGroundStorage, PotPositions> states = new();
    static readonly Harmony hooks = new("potterscraft.groundpots");
    static int users;

    // Keyboard-only Creative check. Vanilla places one copy in Creative
    // and keeps the selected stack intact. Never replace an occupied block.
    internal static TextCommandResult Display(ICoreServerAPI api, IServerPlayer player)
    {
        if (player.WorldData.CurrentGameMode != EnumGameMode.Creative || !player.HasPrivilege(Privilege.controlserver))
            return TextCommandResult.Error("Creative workshop access required.");
        var stack = player.InventoryManager.ActiveHotbarSlot.Itemstack;
        if (stack?.Block == null || !FootDialog.IsVessel(stack) || !FootDialog.Empty(stack))
            return TextCommandResult.Error("Hold an empty raw or fired vessel.");
        var world = api.World;
        var view = player.Entity.Pos.GetViewVector();
        var pos = player.Entity.Pos.AsBlockPos;
        if (Math.Abs(view.X) > Math.Abs(view.Z)) pos.X += Math.Sign(view.X);
        else pos.Z += view.Z < 0 ? -1 : 1;
        var floor = pos.DownCopy();
        if (!WheelCommands.Nearby(player, pos) || world.BlockAccessor.GetBlockId(pos) != 0 ||
            !world.Claims.TryAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak) ||
            !world.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use) ||
            !world.Claims.TryAccess(player, floor, EnumBlockAccessFlags.BuildOrBreak))
            return TextCommandResult.Error("Need a clear, permitted space ahead.");
        var hit = new BlockSelection { Position = floor, Face = BlockFacing.UP, HitPosition = new Vec3d(.5, 1, .5) };
        if (world.GetBlock(new AssetLocation("game:groundstorage")) is not BlockGroundStorage storage)
            return TextCommandResult.Error("Ground storage unavailable.");
        // Vanilla checks ShiftKey again inside putOrGetItemSingle. Limit
        // this temporary flag to the synchronous server-side placement call.
        var controls = player.Entity.Controls;
        bool previous = controls.ShiftKey;
        try
        {
            controls.ShiftKey = true;
            if (!storage.CreateStorage(world, hit, player))
                return TextCommandResult.Error("The floor cannot support a pot.");
        }
        finally { controls.ShiftKey = previous; }
        if (world.BlockAccessor.GetBlockEntity(pos) is not BlockEntityGroundStorage ground ||
            !Turn(ground, ground.Inventory[0], true))
            return TextCommandResult.Error("Could not turn the placed vessel.");
        ground.MarkDirty(true);
        return TextCommandResult.Success("Pot placed upside down. Use /pottery admin to aim.");
    }

    // Singleplayer may run both sides in one process. Install once and only
    // remove our own patches after the last world stops.
    internal static void Start()
    {
        lock (hooks)
        {
            if (users++ != 0) return;
            // Share the single client/server lifetime so preservation never
            // gets installed twice in a local world.
            CrockPreservation.Install(hooks);
            VesselCapacity.Install(hooks);
            var ground = typeof(BlockEntityGroundStorage);
            HarmonyMethod Hook(string name) => new(typeof(GroundPots), name);
            hooks.Patch(AccessTools.Method(ground, "OnPlayerInteractStart"), prefix: Hook(nameof(Interact)));
            hooks.Patch(AccessTools.Method(ground, "ToTreeAttributes"), postfix: Hook(nameof(Save)));
            hooks.Patch(AccessTools.Method(ground, "FromTreeAttributes"), postfix: Hook(nameof(Load)));
            hooks.Patch(AccessTools.Method(typeof(BlockEntityDisplay), "getMesh"), postfix: Hook(nameof(Render)));
        }
    }

    internal static void Stop()
    {
        lock (hooks) if (--users == 0) hooks.UnpatchAll(hooks.Id);
    }

    static int Index(BlockEntityGroundStorage ground, ItemSlot slot)
    {
        for (int i = 0; i < Math.Min(4, ground.Inventory.Count); i++)
            if (ground.Inventory[i] == slot) return i;
        return -1;
    }

    // The vanilla block checks claims before this call. Use its rotated hit
    // test on each side and let the server alone change the synchronized state.
    static bool Interact(BlockEntityGroundStorage __instance, IPlayer __0, BlockSelection __1, ref bool __result)
    {
        var ground = __instance;
        var player = __0;
        // Vanilla switches a quadrant vessel to SingleCenter when the very
        // first click lands in the middle quarter of the floor block.
        if (__1?.HitPosition == null || ground.StorageProps?.Layout is not
            (EnumGroundStorageLayout.Quadrants or EnumGroundStorageLayout.SingleCenter))
            return true;
        var slot = ground.GetSlotAt(__1);
        var stack = slot?.Itemstack;
        if (!FootDialog.IsVessel(stack)) return true;
        int index = Index(ground, slot);
        if (index < 0) return true;
        var positions = states.GetOrCreateValue(ground);
        bool down = positions.Flipped(index, stack);
        bool emptyHand = player.InventoryManager.ActiveHotbarSlot.Empty;
        if (!emptyHand || !player.Entity.Controls.Sneak)
        {
            // Ordinary empty-hand pickup still goes through vanilla. Prevent
            // pouring into the bottom of an inverted vessel.
            if (!down || emptyHand) return true;
            __result = true;
            if (player is IServerPlayer owner) owner.SendIngameError("potupright", Lang.Get("potterscraft:upright"));
            return false;
        }
        __result = true;
        if (player is not IServerPlayer server) return false;
        bool allowed = ground.Api.World.Claims.TryAccess(player, ground.Pos, EnumBlockAccessFlags.Use);
        if (Turn(ground, slot, allowed)) ground.MarkDirty(true);
        else if (allowed) server.SendIngameError("filledpot", Lang.Get("potterscraft:empty-first"));
        return false;
    }

    internal static bool Turn(BlockEntityGroundStorage ground, ItemSlot slot, bool allowed)
    {
        if (!allowed || !FootDialog.IsVessel(slot?.Itemstack)) return false;
        int index = Index(ground, slot);
        if (index < 0) return false;
        var positions = states.GetOrCreateValue(ground);
        bool down = positions.Flipped(index, slot.Itemstack);
        if (!down && !FootDialog.Empty(slot.Itemstack)) return false;
        positions.Set(index, down ? null : slot.Itemstack);
        return true;
    }

    static void Save(BlockEntityGroundStorage __instance, ITreeAttribute __0)
    {
        if (!states.TryGetValue(__instance, out var positions))
        {
            __0.RemoveAttribute(Field);
            return;
        }
        int mask = 0;
        for (int i = 0; i < Math.Min(4, __instance.Inventory.Count); i++)
            if (positions.Flipped(i, __instance.Inventory[i].Itemstack)) mask |= 1 << i;
        __0.SetInt(Field, mask);
    }

    static void Load(BlockEntityGroundStorage __instance, ITreeAttribute __0)
    {
        // Missing in older saves. Zero also clears the previous client snapshot.
        int mask = __0.GetInt(Field);
        states.Remove(__instance);
        if (mask == 0) return;
        var positions = states.GetOrCreateValue(__instance);
        for (int i = 0; i < Math.Min(4, __instance.Inventory.Count); i++)
            if ((mask & (1 << i)) != 0) positions.Set(i, __instance.Inventory[i].Itemstack);
    }

    static void Render(BlockEntityDisplay __instance, ItemSlot __0, ref MeshData __result)
    {
        if (__result == null || __0?.Itemstack == null) return;
        // Display meshes are cached by item type and shared with plain pots.
        // Give only this empty piece a private copy, before adding its mark.
        if (!FootDialog.IsVessel(__0.Itemstack) || !FootDialog.Empty(__0.Itemstack)) return;
        var pattern = Glazing.Read(__0.Itemstack);
        var clay = pattern == GlazePattern.Full ? null : Glazing.Clay(__instance.Api as ICoreClientAPI, __0.Itemstack);
        __result = VesselProfile.Read(__0.Itemstack.Attributes).Display(__result, pattern, clay);
        if (Burnishing.Visible(__0.Itemstack))
        {
            __result = __result.Clone();
            Burnishing.Polish(__result, __0.Itemstack.Collectible.Code.Path.EndsWith("-fired")
                ? Burnishing.Surface.Fired : Burnishing.Surface.DryOrBisque);
        }
        if (__instance is not BlockEntityGroundStorage ground ||
            !states.TryGetValue(ground, out var positions) ||
            !positions.Flipped(Index(ground, __0), __0.Itemstack)) return;
        var stack = __0.Itemstack;
        if (!FootDialog.IsVessel(stack) || !FootDialog.Empty(stack)) return;
        var mark = stack.Attributes.GetString(Maker.Key, "");
        TextureAtlasPosition shade = null;
        // Terrain lighting can wash out vertex tint. Sample an existing
        // dark mineral tile without allocating textures on the mesh worker.
        if (mark.Length > 0 && ground.Api is ICoreClientAPI client &&
            client.World.GetBlock(new AssetLocation("game:rock-basalt")) is Block basalt)
            shade = client.BlockTextureAtlas.GetPosition(basalt, "all", false);
        __result = Impression.Flip(__result, mark, shade);
    }
}
