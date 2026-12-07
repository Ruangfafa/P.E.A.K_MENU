using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using P.E.A.K_MENU.Features.Flight;

namespace P.E.A.K_MENU.Patches;

/// <summary>
/// 飞行时跳过地面采样和站立施力，避免穿过地面时被射线检测推回。
/// 布娃娃动画、阻尼和其他物理更新仍由游戏维护。
/// </summary>
[HarmonyPatch]
internal static class FlightGroundingPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(
            typeof(CharacterMovement), "RaycastGroundCheck");
        yield return AccessTools.Method(
            typeof(CharacterMovement), "EvaluateGroundChecks");
        yield return AccessTools.Method(
            typeof(CharacterMovement), "Stand");
    }

    [HarmonyPrefix]
    private static bool Prefix(
        CharacterMovement __instance,
        Character ___character)
    {
        if (___character == null ||
            !___character.IsLocal ||
            !FlightRuntime.IsInitialized ||
            !FlightRuntime.Service.ActivelyFlying)
        {
            return true;
        }

        ___character.data.isGrounded = true;
        __instance.groundSamples.Clear();
        __instance.groundSamples_All.Clear();
        return false;
    }
}
