using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using P.E.A.K_MENU.Features.Teleport;
namespace P.E.A.K_MENU.Patches;
[HarmonyPatch]
internal static class KickRecoveryPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (var type in Nested(typeof(CharacterGrabbing)))
            if (type.Name.Contains("KickRoutine"))
            {
                var method = AccessTools.Method(type, "MoveNext");
                if (method != null) yield return method;
            }
    }
    private static IEnumerable<System.Type> Nested(System.Type root)
    {
        foreach (var type in root.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public))
        {
            yield return type;
            foreach (var child in Nested(type)) yield return child;
        }
    }
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var fall = AccessTools.Method(typeof(Character), "Fall");
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(fall))
                yield return new CodeInstruction(instruction) { opcode = OpCodes.Call, operand = AccessTools.Method(typeof(KickRecoveryPatch), nameof(Fall)) };
            else yield return instruction;
        }
    }
    private static void Fall(Character target, float duration, float shake) { KickRecovery.Send(target); target.Fall(duration, shake); }
}


