using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace SpreadingDevastation
{
    /// <summary>
    /// The core of the Great Machine. Breaking it permanently disables all devastation
    /// spread in the world. Admins can undo this with /devastate machine restore.
    /// </summary>
    public class BlockMachineCore : Block
    {
        public override void OnBlockBroken(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1f)
        {
            base.OnBlockBroken(world, pos, byPlayer, dropQuantityMultiplier);

            if (world.Side != EnumAppSide.Server) return;

            api.ModLoader.GetModSystem<SpreadingDevastationModSystem>()?.OnMachineCoreBroken(pos, byPlayer);
        }
    }
}
