using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace PottersCraft;

// Separate block identity keeps vanilla frame drops distinct from prebuilt wheels.
public sealed class FrameEntity : WheelEntity
{
    public FrameEntity() { Stage = 0; }
}

public partial class WheelEntity
{
    internal const int Complete = 7;
    internal int Stage { get; private protected set; } = Complete;
    internal bool Ready => Stage == Complete;
    static readonly string[] Parts = { "potterscraft:flywheel", "game:woodenaxle-ud", "game:fat", "potterscraft:wheelhead" };

    // Called only after the server checks claim access. Each click advances at most one step.
    internal bool Assemble(ItemSlot slot, Vec3d hit)
    {
        if (Ready) return false;
        if (Stage < Parts.Length)
        {
            if (slot.Empty || slot.Itemstack.Collectible.Code.ToString() != Parts[Stage]) return false;
            slot.TakeOut(1);
            slot.MarkDirty();
            Stage++;
        }
        else
        {
            if (!slot.Empty) return false;
            long now = Api.World.ElapsedMilliseconds;
            if (hit.Y < .52) stop = now + 12000;
            else
            {
                // Hit coordinates are block-local. Marks stay fixed as the head turns.
                if (now >= stop || hit.Y < .68) return false;
                bool aligned = Stage switch
                {
                    4 => hit.Z < .30 && Math.Abs(hit.X - .5) < .20,
                    5 => hit.X > .70 && Math.Abs(hit.Z - .5) < .20,
                    _ => hit.Z > .70 && Math.Abs(hit.X - .5) < .20
                };
                if (!aligned) return false;
                if (++Stage == Complete) stop = 0;
            }
        }
        MarkDirty();
        return true;
    }

    internal IEnumerable<ItemStack> RecoverParts()
    {
        // The block itself drops separately. Grease is consumed by the bearing.
        if (this is not FrameEntity) yield break;
        if (Stage >= 1) yield return new ItemStack(Api.World.GetItem(new AssetLocation(Parts[0])));
        if (Stage >= 2) yield return new ItemStack(Api.World.GetBlock(new AssetLocation(Parts[1])));
        if (Stage >= 4) yield return new ItemStack(Api.World.GetItem(new AssetLocation(Parts[3])));
    }
}
