using JetBrains.Annotations;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace RealTimeFirepit.Behavior;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class BlockEntityBehaviorRealTimeFirePit(BlockEntity blockentity) : BlockEntityBehavior(blockentity)
{
    public long LastUpdateElapsedSeconds { get; set; }
    
    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetLong($"{RealTimeFirepitCore.ModId}:LastUpdateElapsedSeconds", LastUpdateElapsedSeconds);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
    {
        base.FromTreeAttributes(tree, worldAccessForResolve);
        LastUpdateElapsedSeconds = tree.GetLong($"{RealTimeFirepitCore.ModId}:LastUpdateElapsedSeconds", 0);
    }
}