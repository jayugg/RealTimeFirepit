using System;
using HarmonyLib;
using RealTimeFirepit.Behavior;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace RealTimeFirepit.Patches;

[HarmonyPatch(typeof(BlockEntityFirepit))]
public static class FirepitPatches
{
    [HarmonyPatch(nameof(BlockEntityFirepit.heatInput))]
    [HarmonyPrefix]
    public static bool HeatInput(BlockEntityFirepit __instance, ref InventorySmelting ___inventory, float dt)
    {
        if (__instance.GetBehavior<BlockEntityBehaviorRealTimeFirePit>() is null)
            return true;
        var meltingPoint = __instance.inputSlot.Itemstack.Collectible.GetMeltingPoint(__instance.Api.World, ___inventory, __instance.inputSlot);
        if (__instance.InputStackTemp < (double) __instance.furnaceTemperature)
        {
            var deltaTemperature = (1f + GameMath.Clamp(( __instance.furnaceTemperature - __instance.InputStackTemp) / 30.0f, 0.0f, 1.6f)) * dt;
            if (__instance.InputStackTemp >= (double) meltingPoint)
                deltaTemperature /= 11f;
            var newTemperature = __instance.changeTemperature(__instance.InputStackTemp, __instance.furnaceTemperature, deltaTemperature);
            var maxTemperature = Math.Max(__instance.inputStack.Collectible.CombustibleProps?.MaxTemperature ?? 0,
                __instance.inputStack.ItemAttributes?["maxTemperature"]?.AsInt() ?? 0);
            if (maxTemperature > 0)
                newTemperature = Math.Min(maxTemperature, newTemperature);
            if (Math.Abs(__instance.InputStackTemp - (double) newTemperature) > 1e-8)
            {
                __instance.InputStackTemp = newTemperature;
            }
        }
        if (__instance.InputStackTemp >= (double) meltingPoint)
        {
            __instance.inputStackCookingTime += GameMath.Clamp((int) (__instance.InputStackTemp / meltingPoint), 1, 30) * dt;
        }
        else
        {
            if (__instance.inputStackCookingTime <= 0.0)
                return false;
            __instance.inputStackCookingTime -= dt;
        }
        return false;
    }
    
    [HarmonyPatch("OnBurnTick")]
    [HarmonyPrefix]
    private static bool OnBurnTick(
        BlockEntityFirepit __instance,
        FirepitContentsRenderer ___renderer,
        float dt)
    {
        if (__instance.GetBehavior<BlockEntityBehaviorRealTimeFirePit>() is not { } behavior)
            return true;
        if (__instance.Block.Code.Path.Contains("construct"))
            return false;
        if (__instance.Api is ICoreClientAPI)
        {
            ___renderer?.contentStackRenderer?.OnUpdate(__instance.InputStackTemp);
        }
        else
        {
            var elapsedInGameSeconds = __instance.Api.World.Calendar.ElapsedSeconds;
            var deltaTime = Math.Max(elapsedInGameSeconds - behavior.LastUpdateElapsedSeconds, 0);
            var properDeltaTime = deltaTime / 30f; // scale by 10 to adjust rate
            behavior.LastUpdateElapsedSeconds = elapsedInGameSeconds;
            if (__instance.fuelBurnTime > 0.0)
            {
                var flag = Math.Abs(__instance.furnaceTemperature - __instance.maxTemperature) < 50.0 &&
                           __instance.inputSlot.Empty;
                __instance.fuelBurnTime -= properDeltaTime / (flag ? __instance.emptyFirepitBurnTimeMulBonus : 1f);
                if (__instance.fuelBurnTime <= 0.0)
                {
                    __instance.fuelBurnTime = 0.0f;
                    __instance.maxFuelBurnTime = 0.0f;
                    if (!__instance.CanSmelt())
                    {
                        __instance.setBlockState("extinct");
                        __instance.extinguishedTotalHours = __instance.Api.World.Calendar.TotalHours;
                    }
                }
            }

            if (!__instance.IsBurning && __instance.Block.Variant["burnstate"] == "extinct" &&
                __instance.Api.World.Calendar.TotalHours - __instance.extinguishedTotalHours > 2.0)
            {
                __instance.canIgniteFuel = false;
                __instance.setBlockState("cold");
            }

            if (__instance.IsBurning)
                __instance.furnaceTemperature =
                    __instance.changeTemperature(__instance.furnaceTemperature, __instance.maxTemperature, properDeltaTime);
            if (__instance.canHeatInput())
                __instance.heatInput(properDeltaTime);
            else
                __instance.inputStackCookingTime = 0.0f;
            if (__instance.canHeatOutput())
                __instance.heatOutput(properDeltaTime);
            if (__instance.canSmeltInput() && __instance.inputStackCookingTime > (double)__instance.maxCookingTime())
                __instance.smeltItems();
            if (__instance is { IsBurning: false, canIgniteFuel: true } && __instance.CanSmelt())
                __instance.igniteFuel();
            if (__instance.IsBurning)
                return false;
            __instance.furnaceTemperature = __instance.changeTemperature(__instance.furnaceTemperature,
                __instance.enviromentTemperature(), properDeltaTime);
        }
        return false;
    }
    
    private static bool CanSmelt(this BlockEntityFirepit firepit)
    {
        var fuelCombustibleOpts = firepit.fuelCombustibleOpts;
        return fuelCombustibleOpts != null && firepit.BurnsAllFuell | firepit.canHeatInput() && fuelCombustibleOpts.BurnTemperature * (double) firepit.HeatModifier > 0.0;
    }
}