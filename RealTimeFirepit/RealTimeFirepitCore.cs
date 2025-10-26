using HarmonyLib;
using JetBrains.Annotations;
using Vintagestory.API.Common;

namespace RealTimeFirepit;

[UsedImplicitly(ImplicitUseKindFlags.InstantiatedNoFixedConstructorSignature)]
public class RealTimeFirepitCore : ModSystem
{
    public static ILogger? Logger { get; private set; }
    public static string? ModId { get; private set; }
    public static ICoreAPI? Api { get; private set; }
    public static Harmony? HarmonyInstance { get; private set; }

    public override void StartPre(ICoreAPI api)
    {
        base.StartPre(api);
        Api = api;
        Logger = Mod.Logger;
        ModId = Mod.Info.ModID;
        HarmonyInstance = new Harmony(ModId);
        HarmonyInstance.PatchAll();
    }
    
    public override void Dispose()
    {
        HarmonyInstance?.UnpatchAll(ModId);
        HarmonyInstance = null;
        Logger = null;
        ModId = null;
        Api = null;
        base.Dispose();
    }
}