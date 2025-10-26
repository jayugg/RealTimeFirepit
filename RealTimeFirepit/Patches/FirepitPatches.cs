using System;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.GameContent;

namespace RealTimeFirepit.Patches;

[HarmonyPatch(typeof(BlockEntityFirepit))]
public static class FirepitPatches
{
    [HarmonyPatch("OnBurnTick")]
    [HarmonyPrefix]
    private static bool OnBurnTick(
        BlockEntityFirepit __instance,
        FirepitContentsRenderer ___renderer,
        float dt)
    {
        if (__instance.Block.Code.Path.Contains("construct"))
            return false;
        if (__instance.Api is ICoreClientAPI)
        {
            ___renderer?.contentStackRenderer?.OnUpdate(__instance.InputStackTemp);
        }
        else
        {
            var timeScaling = __instance.Api.World.Calendar.SpeedOfTime *
                              __instance.Api.World.Calendar.CalendarSpeedMul /
                              (60f * 0.5f); // Default values
            var properDeltaTime = dt * timeScaling;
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